using System;
using System.Collections.Generic;

namespace Tangledeeper.Gameplay {
    /// <summary>
    /// A* over an 8-connected tile grid, returning the first step of the cheapest route. The engine
    /// supplies walkability and per-tile cost through <c>stepCost</c> (null = impassable), so the
    /// search runs on the game's own data — its collision rule, explored tiles and hazard weights —
    /// while staying BCL-only and unit-testable. Diagonal and straight steps cost the same, matching
    /// the game's king-move distance. The goal is always enterable (it may hold the very thing being
    /// walked to); the caller decides whether to step onto it or stop beside it.
    /// </summary>
    public static class GridPath {
        /// <summary>
        /// The first step from (<paramref name="sx"/>, <paramref name="sy"/>) toward
        /// (<paramref name="gx"/>, <paramref name="gy"/>), or null when no route exists or start is the
        /// goal. <paramref name="stepCost"/>(x, y) is the cost to enter that tile, or null if it cannot
        /// be entered. Ties prefer a straight step over a diagonal one, for a natural-sounding walk.
        /// </summary>
        public static (int X, int Y)? FirstStep(
            int width, int height, int sx, int sy, int gx, int gy, Func<int, int, float?> stepCost
        ) {
            if ((sx == gx && sy == gy) || !InBounds(width, height, gx, gy) || !InBounds(width, height, sx, sy)) {
                return null;
            }

            int n = width * height;
            var g = new float[n];
            var parent = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) {
                g[i] = float.PositiveInfinity;
                parent[i] = -1;
            }

            int start = sy * width + sx;
            int goal = gy * width + gx;
            g[start] = 0f;
            var open = new MinHeap();
            open.Push(start, Heuristic(sx, sy, gx, gy));

            while (open.Count > 0) {
                int cur = open.Pop();
                if (closed[cur]) {
                    continue;
                }
                if (cur == goal) {
                    return FirstStepOf(parent, start, goal, width);
                }
                closed[cur] = true;

                int cx = cur % width;
                int cy = cur / width;
                for (int d = 0; d < Dirs.Length; d++) {
                    int nx = cx + Dirs[d].Dx;
                    int ny = cy + Dirs[d].Dy;
                    if (!InBounds(width, height, nx, ny)) {
                        continue;
                    }
                    int ni = ny * width + nx;
                    if (closed[ni]) {
                        continue;
                    }

                    float? cost = ni == goal ? 1f : stepCost(nx, ny);
                    if (!cost.HasValue) {
                        continue;
                    }

                    // A hair extra for diagonals breaks ties toward straight steps without ever
                    // outweighing a real tile of cost.
                    float tentative = g[cur] + cost.Value + (Dirs[d].Dx != 0 && Dirs[d].Dy != 0 ? 0.001f : 0f);
                    if (tentative < g[ni]) {
                        g[ni] = tentative;
                        parent[ni] = cur;
                        open.Push(ni, tentative + Heuristic(nx, ny, gx, gy));
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The first step toward the cheapest-to-reach tile satisfying <paramref name="isTarget"/>
        /// (Dijkstra; the start itself never counts), and that tile. Null when none is reachable.
        /// Tiles are entered only where <paramref name="stepCost"/> allows, targets included.
        /// </summary>
        public static ((int X, int Y) Step, (int X, int Y) Target)? FirstStepToNearest(
            int width, int height, int sx, int sy, Func<int, int, bool> isTarget, Func<int, int, float?> stepCost
        ) {
            if (!InBounds(width, height, sx, sy)) {
                return null;
            }

            int n = width * height;
            var g = new float[n];
            var parent = new int[n];
            var closed = new bool[n];
            for (int i = 0; i < n; i++) {
                g[i] = float.PositiveInfinity;
                parent[i] = -1;
            }

            int start = sy * width + sx;
            g[start] = 0f;
            var open = new MinHeap();
            open.Push(start, 0f);

            while (open.Count > 0) {
                int cur = open.Pop();
                if (closed[cur]) {
                    continue;
                }
                closed[cur] = true;

                int cx = cur % width;
                int cy = cur / width;
                if (cur != start && isTarget(cx, cy)) {
                    return (FirstStepOf(parent, start, cur, width), (cx, cy));
                }

                for (int d = 0; d < Dirs.Length; d++) {
                    int nx = cx + Dirs[d].Dx;
                    int ny = cy + Dirs[d].Dy;
                    if (!InBounds(width, height, nx, ny)) {
                        continue;
                    }
                    int ni = ny * width + nx;
                    if (closed[ni]) {
                        continue;
                    }
                    float? cost = stepCost(nx, ny);
                    if (!cost.HasValue) {
                        continue;
                    }
                    float tentative = g[cur] + cost.Value + (Dirs[d].Dx != 0 && Dirs[d].Dy != 0 ? 0.001f : 0f);
                    if (tentative < g[ni]) {
                        g[ni] = tentative;
                        parent[ni] = cur;
                        open.Push(ni, tentative);
                    }
                }
            }

            return null;
        }

        private static (int X, int Y) FirstStepOf(int[] parent, int start, int goal, int width) {
            int step = goal;
            while (parent[step] != start) {
                step = parent[step];
            }
            return (step % width, step / width);
        }

        private static bool InBounds(int width, int height, int x, int y) {
            return x >= 0 && y >= 0 && x < width && y < height;
        }

        // Chebyshev distance: admissible for unit-cost king moves (every tile costs at least 1).
        private static float Heuristic(int x, int y, int gx, int gy) {
            return Math.Max(Math.Abs(x - gx), Math.Abs(y - gy));
        }

        // Straight directions first so equal-cost expansions favor them.
        private static readonly (int Dx, int Dy)[] Dirs = {
            (0, 1), (1, 0), (0, -1), (-1, 0), (1, 1), (1, -1), (-1, -1), (-1, 1),
        };

        // A small binary min-heap of (node, priority); duplicates are allowed and skipped when closed.
        private sealed class MinHeap {
            private readonly List<(int Node, float Priority)> _items = new List<(int, float)>();

            public int Count => _items.Count;

            public void Push(int node, float priority) {
                _items.Add((node, priority));
                int i = _items.Count - 1;
                while (i > 0) {
                    int p = (i - 1) / 2;
                    if (_items[p].Priority <= _items[i].Priority) {
                        break;
                    }
                    (_items[p], _items[i]) = (_items[i], _items[p]);
                    i = p;
                }
            }

            public int Pop() {
                int top = _items[0].Node;
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                int i = 0;
                while (true) {
                    int l = 2 * i + 1;
                    int r = l + 1;
                    int m = i;
                    if (l < _items.Count && _items[l].Priority < _items[m].Priority) {
                        m = l;
                    }
                    if (r < _items.Count && _items[r].Priority < _items[m].Priority) {
                        m = r;
                    }
                    if (m == i) {
                        break;
                    }
                    (_items[m], _items[i]) = (_items[i], _items[m]);
                    i = m;
                }
                return top;
            }
        }
    }
}
