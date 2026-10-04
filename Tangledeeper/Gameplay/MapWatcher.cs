using Tangledeeper.Speech;

namespace Tangledeeper.Gameplay {
    /// <summary>
    /// Announces the map the hero is on whenever it changes — taking stairs, a portal, the town
    /// escape, falling through a floor — and once when a game is loaded or started, so the player
    /// always hears where they arrived (a sighted player sees the new floor's name and layout at once).
    /// Polled per frame from the pump; edge-detects the live <c>MapMasterScript.activeMap</c> and
    /// speaks the game's own <c>Map.GetName()</c> ("Riverstone Camp", "Cedar Caverns 1F"), re-read at
    /// speak time. Waits for the load sequence to finish so it never speaks a half-built map.
    /// </summary>
    internal static class MapWatcher {
        private static Map _last;

        public static MessageBuilder Poll() {
            if (GameMasterScript.heroPCActor == null || !GameMasterScript.actualGameStarted
                || !GameMasterScript.gameLoadSequenceCompleted) {
                _last = null; // out of play (title / loading): the next map entered is announced
                return null;
            }

            Map map = MapMasterScript.activeMap;
            if (map == null || map == _last) {
                return null;
            }
            _last = map;
            return new MessageBuilder().Fragment(map.GetName());
        }
    }
}
