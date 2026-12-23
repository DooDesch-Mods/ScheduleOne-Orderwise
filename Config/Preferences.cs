using DooDesch.Localization;
using MelonLoader;

namespace Orderwise
{
    /// <summary>MelonPreferences section "Orderwise". Every value is read live, so a change applies at once.</summary>
    internal static class Preferences
    {
        private static MelonPreferences_Entry<bool> _enabled;
        private static MelonPreferences_Entry<int> _bundleFrom;
        private static MelonPreferences_Entry<bool> _showCarried;
        private static MelonPreferences_Entry<KeyCode> _toggleKey;
        private static MelonPreferences_Entry<bool> _sounds;
        private static MelonPreferences_Entry<bool> _animations;

        internal static bool Enabled { get => _enabled?.Value ?? true; set { if (_enabled != null) _enabled.Value = value; } }
        internal static int BundleFrom { get => Math.Max(1, _bundleFrom?.Value ?? 4); set { if (_bundleFrom != null) _bundleFrom.Value = value; } }
        internal static bool ShowCarried { get => _showCarried?.Value ?? true; set { if (_showCarried != null) _showCarried.Value = value; } }
        internal static KeyCode ToggleKey => _toggleKey?.Value ?? KeyCode.O;
        internal static bool Sounds { get => _sounds?.Value ?? true; set { if (_sounds != null) _sounds.Value = value; } }

        internal static bool Animations { get => _animations?.Value ?? true; set { if (_animations != null) _animations.Value = value; } }

        internal static void Initialize()
        {
            var category = MelonPreferences.CreateCategory("Orderwise", "Orderwise");
            _enabled = category.CreateEntry("Enabled", true, L10n.T("Bundle the deal list"),
                L10n.T("Show one block on the HUD instead of an entry per deal."));
            _bundleFrom = category.CreateEntry("BundleFrom", 4, L10n.T("Bundle from this many deals"),
                L10n.T("With fewer open deals the list stays as it is."));
            _showCarried = category.CreateEntry("ShowCarried", true, L10n.T("Show carried and needed"),
                L10n.T("Per product: packaged amount you carry and amount the deals ask for."));
            _toggleKey = category.CreateEntry("ToggleKey", KeyCode.O, L10n.T("Key for the full list"),
                L10n.T("Unfolds the normal deal list and folds it again."));
            _sounds = category.CreateEntry("Sounds", true, L10n.T("Sounds"),
                L10n.T("Short sounds that follow the game's volume sliders."));
            _animations = category.CreateEntry("Animations", true, L10n.T("Animations"),
                L10n.T("Pops, sparks and counting numbers on the block."));
        }
    }
}
