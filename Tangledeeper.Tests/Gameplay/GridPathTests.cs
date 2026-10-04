using Tangledeeper.Gameplay;
using Xunit;

namespace Tangledeeper.Tests.Gameplay {
    public class GridPathTests {
        // Parse a map: '#' wall, '~' costly (cost 3), anything else open. Row 0 is the TOP line, so
        // y grows upward like the game (+y north): y = rows - 1 - lineIndex.
        private static System.Func<int, int, float?> Cost(string[] rows) {
            return (x, y) => {
                char c = rows[rows.Length - 1 - y][x];
                if (c == '#') {
                    return null;
                }
                return c == '~' ? 3f : 1f;
            };
        }

        [Fact]
        public void OpenGroundStepsStraightTowardGoal() {
            string[] map = {
                ".....",
                ".....",
                ".....",
            };
            Assert.Equal((1, 1), GridPath.FirstStep(5, 3, 0, 1, 4, 1, Cost(map)));
        }

        [Fact]
        public void DiagonalWhenGoalIsDiagonal() {
            string[] map = {
                "...",
                "...",
                "...",
            };
            Assert.Equal((1, 1), GridPath.FirstStep(3, 3, 0, 0, 2, 2, Cost(map)));
        }

        [Fact]
        public void RoutesAroundAWall() {
            // Hero at (0,1), goal at (4,1); a wall at x=2 except a gap at the top row (y=2).
            string[] map = {
                ".....",
                "..#..",
                "..#..",
            };
            (int X, int Y)? step = GridPath.FirstStep(5, 3, 0, 1, 4, 1, Cost(map));
            // Two equally short routes reach the gap: straight east first (preferred tie-break), or
            // diagonally up first. Either way it is a 4-step route, never into the wall.
            Assert.Equal((1, 1), step);

            // With the straight tile walled off, the route goes diagonally up and over.
            string[] blocked = {
                ".....",
                ".##..",
                "..#..",
            };
            Assert.Equal((1, 2), GridPath.FirstStep(5, 3, 0, 1, 4, 1, Cost(blocked)));
        }

        [Fact]
        public void AvoidsCostlyTilesWhenACheapDetourExists() {
            string[] map = {
                "...",
                ".~.",
                "...",
            };
            // Straight through the middle costs 3; around it costs 1 per step.
            (int X, int Y)? step = GridPath.FirstStep(3, 3, 1, 0, 1, 2, Cost(map));
            Assert.NotEqual((1, 1), step);
        }

        [Fact]
        public void BlockedGoalIsStillReachable() {
            // The goal tile itself may hold the target (a merchant): it is always enterable.
            string[] map = {
                "..#",
            };
            Assert.Equal((1, 0), GridPath.FirstStep(3, 1, 0, 0, 2, 0, Cost(map)));
        }

        [Fact]
        public void NoRouteReturnsNull() {
            string[] map = {
                ".#.",
                ".#.",
                ".#.",
            };
            Assert.Null(GridPath.FirstStep(3, 3, 0, 1, 2, 1, Cost(map)));
        }

        [Fact]
        public void NearestTargetIsTheCheapestToReach() {
            // Targets marked 'T': one 3 steps east, one 2 steps west behind nothing. West wins.
            string[] map = {
                "T.....T",
            };
            System.Func<int, int, bool> isT = (x, y) => map[0][x] == 'T';
            var r = GridPath.FirstStepToNearest(7, 1, 2, 0, isT, Cost(map));
            Assert.NotNull(r);
            Assert.Equal((1, 0), r.Value.Step);
            Assert.Equal((0, 0), r.Value.Target);
        }

        [Fact]
        public void NearestTargetRoutesAroundWallsAndIgnoresUnreachable() {
            string[] map = {
                "#####",
                "#..#T",
                "#.T##",
            };
            System.Func<int, int, bool> isT = (x, y) => map[map.Length - 1 - y][x] == 'T';
            // From (1,1): the walled-off T at (4,1) is unreachable; the one at (2,0) is adjacent.
            var r = GridPath.FirstStepToNearest(5, 3, 1, 1, isT, Cost(map));
            Assert.NotNull(r);
            Assert.Equal((2, 0), r.Value.Target);
            Assert.Equal((2, 0), r.Value.Step);
        }

        [Fact]
        public void StartNeverCountsAsTarget() {
            var r = GridPath.FirstStepToNearest(1, 1, 0, 0, (x, y) => true, (x, y) => 1f);
            Assert.Null(r);
        }

        [Fact]
        public void AtGoalReturnsNull() {
            Assert.Null(GridPath.FirstStep(3, 3, 1, 1, 1, 1, (x, y) => 1f));
        }
    }
}
