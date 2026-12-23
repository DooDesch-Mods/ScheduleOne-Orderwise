using Il2CppScheduleOne.UI;
using UnityEngine.UI;

namespace Orderwise.Hud
{
    /// <summary>
    /// Takes the game's own deal entries out of sight and puts them back.
    ///
    /// The game switches these objects on and off itself (tracking, state changes, fade-in), and its HUD animations
    /// drive their alpha and spacing. So they stay active and in place in the hierarchy; they only leave the layout
    /// and move off screen, which nothing in the game writes to.
    /// </summary>
    internal static class VanillaEntries
    {
        private const float OffScreen = -20000f;

        internal static void Park(QuestHUDUI hud)
        {
            var rect = hud.GetComponent<RectTransform>();
            var element = hud.GetComponent<LayoutElement>();
            if (element == null) element = hud.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            var position = rect.anchoredPosition;
            if (position.x > OffScreen + 1f) rect.anchoredPosition = new Vector2(OffScreen, position.y);
        }

        internal static bool IsParked(QuestHUDUI hud)
        {
            var element = hud.GetComponent<LayoutElement>();
            return element != null && element.ignoreLayout;
        }

        /// <summary>Returns true when the entry had been parked.</summary>
        internal static bool Unpark(QuestHUDUI hud)
        {
            if (hud == null) return false;
            var element = hud.GetComponent<LayoutElement>();
            if (element == null || !element.ignoreLayout) return false;
            element.ignoreLayout = false;
            // Heights are not measured while an entry is out of the layout.
            hud.UpdateUI();
            return true;
        }
    }
}
