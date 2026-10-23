using System.Collections.Generic;
using UnityEngine;

namespace Tangledeeper.Controls {
    /// <summary>
    /// The single point the mod reads physical keys (<see cref="InputKeys"/> goes through here). A
    /// thin wrapper over <c>UnityEngine.Input</c> plus one dev-only seam: the dev server's
    /// <c>/key</c> endpoint can <see cref="Inject"/> a chord that reads as pressed (down and held) for
    /// exactly one frame, so the gameplay hotkeys — which no game handler exposes — can be exercised
    /// over HTTP on the same path a real key press takes.
    /// </summary>
    internal static class KeyState {
        private static readonly HashSet<KeyCode> Injected = new HashSet<KeyCode>();
        private static int _injectedFrame = -1;

        /// <summary>Make <paramref name="keys"/> read as pressed on the next frame only. The next frame
        /// (not this one) so the chord is seen whole whether the reader runs before or after the dev
        /// pump in the frame's update order.</summary>
        public static void Inject(IEnumerable<KeyCode> keys) {
            Injected.Clear();
            foreach (KeyCode k in keys) {
                Injected.Add(k);
            }
            _injectedFrame = Time.frameCount + 1;
        }

        /// <summary>True while an injected chord is pending or live (the dev endpoint waits on this).</summary>
        public static bool InjectionPending => Time.frameCount <= _injectedFrame;

        /// <summary>Any key pressed this frame, physical or injected.</summary>
        public static bool AnyDown() {
            return Input.anyKeyDown || (_injectedFrame == Time.frameCount && Injected.Count > 0);
        }

        public static bool Down(KeyCode key) {
            return Input.GetKeyDown(key) || IsInjected(key);
        }

        public static bool Held(KeyCode key) {
            return Input.GetKey(key) || IsInjected(key);
        }

        /// <summary>The characters the keyboard typed this frame, through the player's layout (so an
        /// ñ, an accented letter from a dead key, or a shifted symbol arrive as typed). Physical
        /// typing only; injected chords are keys, read with <see cref="InjectedDown"/>.</summary>
        public static string Typed() {
            return Input.inputString ?? "";
        }

        /// <summary>True when <paramref name="key"/> is part of the injected chord this frame.</summary>
        public static bool InjectedDown(KeyCode key) {
            return IsInjected(key);
        }

        private static bool IsInjected(KeyCode key) {
            return _injectedFrame == Time.frameCount && Injected.Contains(key);
        }
    }
}
