using HarmonyLib;
using UnityEngine;

namespace Tangledeeper.Patches {
    /// <summary>
    /// Stops the cursor from chasing the physical mouse. Tangledeep treats any mouse jog as intent:
    /// during targeting it snaps the virtual cursor onto the mouse's tile
    /// (<c>TDInputHandler.CheckForTargetingInput</c> via <c>PhysicalMouseTouched</c>), which for a
    /// keyboard-only blind player silently yanks the cursor off the hero — typically onto whatever
    /// tile the idle mouse happens to sit over (often one tile off the hero) the first time targeting
    /// opens and makes the cursor visible. There is no visual to notice or correct this.
    ///
    /// <para><c>PhysicalMouseTouched</c> is the single "did the mouse move?" gate behind both that
    /// targeting snap and a minor non-targeting hover bookkeeping path; forcing it false makes the mod
    /// ignore mouse movement entirely, which is the right default here — the cursor is driven only by
    /// the keyboard. Mouse <em>buttons</em> are unaffected; this is only movement detection.</para>
    /// </summary>
    [HarmonyPatch(typeof(TDInputHandler), nameof(TDInputHandler.PhysicalMouseTouched))]
    internal static class MouseInput_Patch {
        private static bool Prefix(ref bool __result) {
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// The second mouse-follow path: <c>UIManagerScript.UpdateHoverBarState</c> (run every few
    /// frames) moves the targeting cursor to the mouse's tile whenever the mouse position differs
    /// from the last one it saw — a check not gated by <c>PhysicalMouseTouched</c>. That last position
    /// starts at the screen origin, so the first targeting of a session would jump the cursor to
    /// wherever the idle mouse sits. Recording the current position first makes the check see no
    /// movement, so only the keyboard moves the cursor.
    /// </summary>
    [HarmonyPatch(typeof(UIManagerScript), nameof(UIManagerScript.UpdateHoverBarState))]
    internal static class HoverBarMouse_Patch {
        private static readonly AccessTools.FieldRef<UIManagerScript, Vector3> LastMouse =
            AccessTools.FieldRefAccess<UIManagerScript, Vector3>("lastMouseTouchPosition");

        private static void Prefix(UIManagerScript __instance) {
            LastMouse(__instance) = Input.mousePosition;
        }
    }
}
