using Il2CppScheduleOne.Quests;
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

        private static readonly List<QuestHUDUI> Parked = new();

        internal static void Park(QuestHUDUI hud)
        {
            var rect = hud.GetComponent<RectTransform>();
            var element = hud.GetComponent<LayoutElement>();
            if (element == null) element = hud.gameObject.AddComponent<LayoutElement>();
            if (!element.ignoreLayout)
            {
                element.ignoreLayout = true;
                Parked.Add(hud);
            }
            var position = rect.anchoredPosition;
            if (position.x > OffScreen + 1f) rect.anchoredPosition = new Vector2(OffScreen, position.y);
        }

        internal static bool IsParked(QuestHUDUI hud)
        {
            var element = hud.GetComponent<LayoutElement>();
            return element != null && element.ignoreLayout;
        }

        /// <summary>Scene change: the entries are destroyed with the HUD.</summary>
        internal static void Forget() => Parked.Clear();

        /// <summary>Puts every parked entry back.</summary>
        internal static void UnparkAll() => Unpark(_ => true);

        /// <summary>
        /// While bundled: an entry whose deal is still open but no longer counted (untracked in the journal, handed to
        /// a dealer) goes back to the game. A finished deal stays parked until the game destroys its entry.
        /// </summary>
        internal static void UnparkDropped(HashSet<int> counted) =>
            Unpark(hud => !counted.Contains(hud.GetInstanceID()) && hud.Quest != null && hud.Quest.State == EQuestState.Active);

        private static void Unpark(Func<QuestHUDUI, bool> which)
        {
            for (int i = Parked.Count - 1; i >= 0; i--)
            {
                var hud = Parked[i];
                if (hud == null) { Parked.RemoveAt(i); continue; }
                if (!which(hud)) continue;
                Parked.RemoveAt(i);
                var element = hud.GetComponent<LayoutElement>();
                if (element == null) continue;
                element.ignoreLayout = false;
                // Heights are not measured while an entry is out of the layout.
                hud.UpdateUI();
            }
        }
    }
}
