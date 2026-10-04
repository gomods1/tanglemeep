using System.Collections.Generic;
using Tangledeeper.Controls;
using Tangledeeper.Focus;
using Tangledeeper.Speech;
using Tangledeeper.Ui;
using UnityEngine;

namespace Tangledeeper.Gameplay {
    /// <summary>
    /// Input for autowalk. Dormant (claims nothing) unless a walk is active. While walking it owns
    /// every frame the game offers input on: any key the player presses cancels the walk (and is
    /// swallowed, so the takeover press does not also move or act); otherwise it enqueues one walk
    /// step for the pump. Sits first in the in-game chain so a walk cannot be half-driven by another
    /// drainer. Because <c>TDInputHandler.UpdateInput</c> — where this runs — is only called while the
    /// game will accept input, the walk naturally waits out turn resolution and animations.
    /// </summary>
    public sealed class AutoWalkInputDrainer : InputDrainer {
        public static readonly AutoWalkInputDrainer Instance = new AutoWalkInputDrainer();

        public override bool Claim(bool suppressWhileHeld) {
            if (!AutoWalk.Active) {
                return false;
            }

            if (AutoWalk.TakeoverPressed()) {
                InputQueue.Enqueue(this, ModInputAction.Of(ModInputKind.AutoWalkCancel));
                return true;
            }

            InputQueue.Enqueue(this, ModInputAction.Of(ModInputKind.AutoWalkStep));
            return true;
        }

        public override void Realize(ModInputAction action, PrismSpeech speech) {
            speech.Speak(action.Kind == ModInputKind.AutoWalkCancel
                ? AutoWalk.Stop(ModStrings.WalkCancelled)
                : AutoWalk.Step());
        }
    }

    /// <summary>
    /// Walks the hero to a tile, one turn at a time, on the game's own terms. Each step plans the
    /// next tile over the game's own tile data (see <see cref="NextStep"/>) and commits it as an
    /// ordinary <c>TurnData</c> MOVE through <c>GameMasterScript.TryNextTurn</c>, exactly like a
    /// movement key. So every game rule applies per step (monsters act, traps fire, items announce),
    /// and the route is re-planned from wherever the hero actually is.
    ///
    /// <para>A walk ends — through the one <see cref="Stop"/> — on arrival, when the player presses any
    /// key, when a hostile the hero could not see at the start comes into view, when the hero takes
    /// damage, when a menu or dialog opens, when the map changes, when a creature blocks the way, when
    /// no route exists, or when the hero stops making progress. Each end is spoken. A target occupied
    /// by an actor (a merchant, a monster) is approached to an adjacent tile, never stepped into, so a
    /// walk never starts a conversation or an attack by itself.</para>
    /// </summary>
    internal static class AutoWalk {
        // Pace between steps, so a walk sounds like walking and turn results stay audible.
        private const float StepInterval = 0.14f;
        // Frames after the start during which held keys (the start chord itself) do not cancel.
        private const int TakeoverGraceFrames = 12;
        // Step attempts in a row that left the hero in place before giving up as stuck.
        private const int MaxStallSteps = 4;
        private const int MaxSteps = 400;
        private const int MaxExploreSteps = 1500;

        private static bool _active;
        private static bool _exploring;
        // Explore: things already in sight (start, or found since), so only NEW ones stop the walk.
        private static HashSet<object> _seenPois;
        // Explore: frontier tiles (index y*columns+x) the hero has stood on without uncovering their
        // unexplored neighbour (e.g. a dark nook behind a pillar) — never chosen again, so the walk
        // cannot loop on a frontier it can never clear.
        private static HashSet<int> _exhausted;
        private static Vector2 _goal;
        // The actor being walked to, when the target is one: its live position is the goal each step,
        // so a wandering monster or NPC is followed rather than its starting tile.
        private static Actor _follow;
        private static bool _stopAdjacent;
        private static Map _map;
        private static float _startHealth;
        private static HashSet<Actor> _hostilesKnown;
        private static int _startFrame;
        private static float _nextStepTime;
        private static int _steps;
        private static int _stall;
        private static Vector2 _lastPos;

        public static bool Active => _active;

        /// <summary>Begin walking to <paramref name="goal"/>. Speaks "walking to" followed by the target
        /// description <paramref name="describeTarget"/> appends (name and offset); when the walk cannot
        /// start, speaks the reason instead.</summary>
        public static MessageBuilder Start(Vector2 goal, System.Action<MessageBuilder> describeTarget, Actor follow = null) {
            HeroPC hero = GameMasterScript.heroPCActor;
            Map map = MapMasterScript.activeMap;
            if (hero == null || map == null) {
                return null;
            }

            var message = new MessageBuilder();
            Vector2 at = hero.GetPos();
            if (Distance(at, goal) == 0) {
                return message.Fragment(ModStrings.AlreadyThere);
            }

            MapTileData goalTile = MapMasterScript.GetTile(goal);
            if (goalTile == null) {
                return message.Fragment(ModStrings.NoRoute);
            }

            _goal = goal;
            _stopAdjacent = goalTile.IsCollidable(hero);
            if (_stopAdjacent && Distance(at, goal) == 1) {
                return message.Fragment(ModStrings.AlreadyThere);
            }

            if (Distance(at, goal) > 1 && NextStep(hero) == null) {
                return message.Fragment(ModStrings.NoRoute).ListItem(ModStrings.StraightLine)
                    .Fragment(GridDirection.Offset((int)(goal.x - at.x), (int)(goal.y - at.y)));
            }

            _exploring = false;
            _follow = follow;
            Begin(hero, map);
            Util.Log.Info("autowalk: start " + at + " -> " + goal + (_stopAdjacent ? " (stop adjacent)" : ""));

            message.Fragment(ModStrings.WalkingTo);
            describeTarget?.Invoke(message);
            return message;
        }

        // Arm the per-walk state shared by both modes.
        private static void Begin(HeroPC hero, Map map) {
            _active = true;
            _map = map;
            _startHealth = Health(hero);
            _hostilesKnown = VisibleHostiles(hero);
            _startFrame = Time.frameCount;
            _nextStepTime = 0f;
            _steps = 0;
            _stall = 0;
            _lastPos = new Vector2(-1, -1);
        }

        /// <summary>
        /// Begin auto-exploring (N): walk frontier to frontier — the nearest reachable known floor that
        /// borders unexplored ground — until something new shows up (a hostile, an item, a stairway, a
        /// character), the hero is hurt, the player presses a key, or nothing reachable is left unseen.
        /// </summary>
        public static MessageBuilder StartExplore() {
            HeroPC hero = GameMasterScript.heroPCActor;
            Map map = MapMasterScript.activeMap;
            if (hero == null || map == null) {
                return null;
            }

            _exploring = true;
            _follow = null;
            _exhausted = new HashSet<int>();
            if (ExploreStep(hero) == null) {
                _exploring = false;
                return new MessageBuilder().Fragment(ModStrings.ExploreDone);
            }

            Begin(hero, map);
            _seenPois = VisiblePois(hero);
            Util.Log.Info("autowalk: explore from " + hero.GetPos());
            return new MessageBuilder().Fragment(ModStrings.Exploring);
        }

        /// <summary>True when the player pressed any key (after the start grace period): a takeover.</summary>
        public static bool TakeoverPressed() {
            return Time.frameCount > _startFrame + TakeoverGraceFrames && KeyState.AnyDown();
        }

        /// <summary>
        /// Per-frame check (from the pump) for interruptions the input hook cannot see: a menu or dialog
        /// that opened (an overlay then owns input, so the walk drainer is never offered the frame), a
        /// story cutscene, or a map change. Returns speech only when it ends the walk.
        /// </summary>
        public static MessageBuilder PollInterrupts() {
            if (!_active) {
                return null;
            }
            if (GameMasterScript.heroPCActor == null || MapMasterScript.activeMap != _map) {
                return Stop(null); // a floor change speaks for itself
            }
            if (UIManagerScript.dialogBoxOpen || GameWindows.AnyInteractableOpen()
                || GameMasterScript.IsAnimationPlayingFromCutscene()) {
                return Stop(ModStrings.WalkInterrupted);
            }
            return null;
        }

        /// <summary>One walk step, from the pump. Returns speech only when the walk ends.</summary>
        public static MessageBuilder Step() {
            MessageBuilder interrupted = PollInterrupts();
            if (!_active) {
                return interrupted;
            }

            HeroPC hero = GameMasterScript.heroPCActor;
            if (Health(hero) < _startHealth) {
                return Stop(ModStrings.WalkTookDamage);
            }

            Actor newHostile = NewHostile(hero);
            if (newHostile != null) {
                MessageBuilder m = Stop(ModStrings.WalkHostileSeen);
                m.ListItem(GameLabelReader.Clean(newHostile.displayName))
                    .Fragment(GridDirection.Offset((int)(newHostile.GetPos().x - hero.GetPos().x), (int)(newHostile.GetPos().y - hero.GetPos().y)));
                Scanner.Select(newHostile); // Ctrl+Home now walks to it, Shift+Home examines it
                return m;
            }

            if (_exploring) {
                Poi found;
                if (NewPoi(hero, out found)) {
                    Scanner.Select(found.Handle as Actor);
                    return Stop(ModStrings.ExploreFound).Fragment(found.Name)
                        .Fragment(GridDirection.Offset((int)(found.Pos.x - hero.GetPos().x), (int)(found.Pos.y - hero.GetPos().y)));
                }
            }

            if (_follow != null && !ActorPresence.IsGone(_follow) && MapMasterScript.activeMap == _map) {
                _goal = _follow.GetPos();
            }

            Vector2 at = hero.GetPos();
            int distance = _exploring ? int.MaxValue : Distance(at, _goal);
            if (distance == 0 || (_stopAdjacent && distance == 1)) {
                return Stop(ModStrings.Arrived);
            }

            if (GameMasterScript.playerMovingAnimation || GameMasterScript.IsNextTurnPausedByAnimations()
                || Time.time < _nextStepTime) {
                return null; // the previous step is still resolving; try again next frame
            }

            // Progress is "the hero moved since the last step was sent", not "got closer": a route around
            // a wall legitimately moves away from the goal for a while.
            if (at != _lastPos) {
                _lastPos = at;
                _stall = 0;
            } else if (++_stall > MaxStallSteps) {
                return StopShort(ModStrings.WalkStuck, at);
            }
            if (++_steps > (_exploring ? MaxExploreSteps : MaxSteps)) {
                return _exploring ? Stop(ModStrings.WalkStuck) : StopShort(ModStrings.WalkStuck, at);
            }

            MapTileData next;
            if (_exploring) {
                next = ExploreStep(hero);
                if (next == null) {
                    return Stop(ModStrings.ExploreDone);
                }
            } else {
                next = distance == 1 ? MapMasterScript.GetTile(_goal) : NextStep(hero);
                if (next == null) {
                    return StopShort(ModStrings.NoRoute, at);
                }
            }

            // A creature or breakable in the way: allies swap places as usual, anything else would turn
            // the step into a conversation or an attack — stop, say what, and select it in the scanner.
            Actor blocker = Blocker(next, hero);
            if (blocker != null) {
                Scanner.Select(blocker);
                string name = Surroundings.SpecialActorName(blocker) ?? GameLabelReader.Clean(blocker.displayName)
                    ?? blocker.actorRefName;
                return Stop(ModStrings.WalkBlocked).Fragment(name)
                    .Fragment(GridDirection.Offset((int)(next.pos.x - at.x), (int)(next.pos.y - at.y)));
            }

            var turn = new TurnData { actorThatInitiatedTurn = hero };
            turn.SetTurnType(TurnTypes.MOVE);
            turn.newPosition = next.pos;
            _nextStepTime = Time.time + StepInterval;
            GameMasterScript.gmsSingleton.TryNextTurn(turn, newTurn: true);
            return null;
        }

        /// <summary>End the walk (the single exit) and say why. A null reason ends it silently.</summary>
        public static MessageBuilder Stop(string reason) {
            if (!_active) {
                return null;
            }
            _active = false;
            _exploring = false;
            _follow = null;
            _hostilesKnown = null;
            _seenPois = null;
            _exhausted = null;
            _map = null;
            Util.Log.Info("autowalk: stop (" + (reason ?? "silent") + ") after " + _steps + " steps");
            return reason == null ? null : new MessageBuilder().Fragment(reason);
        }

        private static MessageBuilder StopShort(string reason, Vector2 at) {
            return Stop(reason).ListItem(ModStrings.TargetIs)
                .Fragment(GridDirection.Offset((int)(_goal.x - at.x), (int)(_goal.y - at.y)));
        }

        // The next tile toward the goal: A* (GridPath) over the game's own tile data. Not the game's
        // click-to-move pathfinder — that one ignores actors and happily routes through a solid
        // counter or a sleeping monster, which a mouse player fixes by re-clicking but a blind player
        // cannot see. Walkable means what the game's movement allows: explored (or reveal-all) GROUND
        // that MapTileData.IsCollidable lets the hero enter, where only allies (who swap places) may
        // stand. Hazards are weighted like the game's own path costs, but far more heavily for the
        // damaging ones: a sighted player can see the lava a route crosses; ours cannot.
        private static MapTileData NextStep(HeroPC hero) {
            Map map = MapMasterScript.activeMap;
            Vector2 at = hero.GetPos();
            (int X, int Y)? step = GridPath.FirstStep(
                map.columns, map.rows, (int)at.x, (int)at.y, (int)_goal.x, (int)_goal.y,
                (x, y) => StepCost(hero, x, y));
            return step.HasValue ? MapMasterScript.GetTile(new Vector2(step.Value.X, step.Value.Y)) : null;
        }

        // Explore: the next tile toward the nearest reachable frontier — known, walkable floor with an
        // unexplored neighbour. Standing on a frontier that is still a frontier marks it exhausted.
        private static MapTileData ExploreStep(HeroPC hero) {
            Map map = MapMasterScript.activeMap;
            Vector2 at = hero.GetPos();
            int hx = (int)at.x;
            int hy = (int)at.y;
            if (IsFrontier(map, hx, hy)) {
                _exhausted.Add(hy * map.columns + hx);
            }

            var found = GridPath.FirstStepToNearest(
                map.columns, map.rows, hx, hy,
                (x, y) => IsFrontier(map, x, y) && !_exhausted.Contains(y * map.columns + x),
                (x, y) => StepCost(hero, x, y));
            return found.HasValue
                ? MapMasterScript.GetTile(new Vector2(found.Value.Step.X, found.Value.Step.Y))
                : null;
        }

        private static bool IsFrontier(Map map, int x, int y) {
            if (!Visibility.Explored(x, y)) {
                return false;
            }
            for (int dx = -1; dx <= 1; dx++) {
                for (int dy = -1; dy <= 1; dy++) {
                    int nx = x + dx;
                    int ny = y + dy;
                    if ((dx != 0 || dy != 0) && nx >= 0 && ny >= 0 && nx < map.columns && ny < map.rows
                        && !Visibility.Explored(nx, ny)) {
                        return true;
                    }
                }
            }
            return false;
        }

        // Explore: the identities of the non-hostile things now in sight worth stopping for — items,
        // stairs, characters, containers — excluding terrain pools (string handles) and monsters
        // (hostiles have their own stop; allies are company, not finds).
        private static HashSet<object> VisiblePois(HeroPC hero) {
            var set = new HashSet<object>();
            foreach (Poi p in Surroundings.CollectVisible(hero)) {
                if (IsFind(p)) {
                    set.Add(p.Handle);
                }
            }
            return set;
        }

        private static bool NewPoi(HeroPC hero, out Poi found) {
            foreach (Poi p in Surroundings.CollectVisible(hero)) {
                if (IsFind(p) && _seenPois.Add(p.Handle)) {
                    found = p;
                    return true;
                }
            }
            found = default(Poi);
            return false;
        }

        private static bool IsFind(Poi p) {
            if (p.Hostile || p.Handle == null || p.Handle is string) {
                return false;
            }
            Actor a = p.Handle as Actor;
            return a == null || a.GetActorType() != ActorTypes.MONSTER;
        }

        private static float? StepCost(HeroPC hero, int x, int y) {
            if (!Visibility.Explored(x, y)) {
                return null;
            }
            MapTileData t = MapMasterScript.GetTile(new Vector2(x, y));
            if (t == null || t.tileType != TileTypes.GROUND || t.CheckTag(LocationTags.SOLIDTERRAIN)) {
                return null;
            }

            float cost = 1f;
            switch (Occupancy(t, hero)) {
                case Occupant.Solid:
                    return null;
                case Occupant.Obstacle:
                    // A creature or breakable in the way is routed around when there is any other way;
                    // when it is the only way, the walk goes up to it and stops ("blocked by").
                    cost += ObstacleCost;
                    break;
            }
            if (t.CheckTag(LocationTags.WATER)) {
                cost *= 1.2f;
            }
            if (t.CheckTag(LocationTags.MUD)) {
                cost *= 1.3f;
            }
            if (t.CheckTag(LocationTags.LAVA) || t.CheckTag(LocationTags.LASER) || t.CheckTag(LocationTags.ELECTRIC)) {
                cost *= 10f;
            }
            return cost;
        }

        private enum Occupant { Clear, Ally, Obstacle, Solid }

        // Planning cost added for a tile a creature or breakable stands on.
        private const float ObstacleCost = 12f;

        // What, if anything, stops the hero entering the tile: nothing; only allies (pets and summons,
        // which the hero swaps places with); a creature or breakable object (which a step would talk
        // to or attack); or something solid (scenery such as a counter or a statue).
        private static Occupant Occupancy(MapTileData tile, HeroPC hero) {
            if (!tile.IsCollidable(hero)) {
                return Occupant.Clear;
            }
            bool ally = false;
            bool obstacle = false;
            foreach (Actor a in tile.GetAllActors()) {
                if (a == hero || ActorPresence.IsGone(a) || !a.playerCollidable) {
                    continue;
                }
                if (a.GetActorType() == ActorTypes.MONSTER && a.actorfaction == Faction.PLAYER) {
                    ally = true;
                } else if (IsObstacle(a)) {
                    obstacle = true;
                } else {
                    return Occupant.Solid;
                }
            }
            if (obstacle) {
                return Occupant.Obstacle;
            }
            return ally ? Occupant.Ally : Occupant.Solid;
        }

        // A creature or a breakable object: something a step into would interact with or attack.
        private static bool IsObstacle(Actor a) {
            if (a.GetActorType() == ActorTypes.MONSTER || a.GetActorType() == ActorTypes.NPC) {
                return true;
            }
            return a is Destructible d && d.targetable && !d.isTerrainTile;
        }

        // The creature or breakable the next step would run into (allies excepted), or null.
        private static Actor Blocker(MapTileData tile, HeroPC hero) {
            foreach (Actor a in tile.GetAllActors()) {
                if (a == hero || ActorPresence.IsGone(a) || !a.playerCollidable || a.actorfaction == Faction.PLAYER) {
                    continue;
                }
                if (IsObstacle(a)) {
                    return a;
                }
            }
            return null;
        }

        private static HashSet<Actor> VisibleHostiles(HeroPC hero) {
            var set = new HashSet<Actor>();
            foreach (Actor a in MapMasterScript.activeMap.actorsInMap) {
                if (IsVisibleHostile(a, hero)) {
                    set.Add(a);
                }
            }
            return set;
        }

        private static Actor NewHostile(HeroPC hero) {
            foreach (Actor a in MapMasterScript.activeMap.actorsInMap) {
                if (IsVisibleHostile(a, hero) && !_hostilesKnown.Contains(a)) {
                    return a;
                }
            }
            return null;
        }

        private static bool IsVisibleHostile(Actor a, HeroPC hero) {
            if (a == null || a.actorfaction != Faction.ENEMY || a.GetActorType() != ActorTypes.MONSTER || ActorPresence.IsGone(a)) {
                return false;
            }
            Vector2 p = a.GetPos();
            return hero.visibleTilesArray[(int)p.x, (int)p.y];
        }

        private static float Health(HeroPC hero) {
            return hero.myStats.GetStat(StatTypes.HEALTH, StatDataTypes.CUR);
        }

        // King-move (Chebyshev) distance: 8-way grid steps.
        private static int Distance(Vector2 a, Vector2 b) {
            return (int)Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }
    }
}
