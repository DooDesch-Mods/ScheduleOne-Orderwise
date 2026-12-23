using DooDesch.Localization;
using MelonLoader;

[assembly: MelonInfo(typeof(Orderwise.Core), "Orderwise", DooDesch.ModVersion.Current, "DooDesch", "https://github.com/DooDesch-Mods/ScheduleOne-Orderwise")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace Orderwise
{
    /// <summary>
    /// Replaces the HUD's long list of deal entries with one block: carried / needed per product, the deal that
    /// ends first and how many more there are. Quests, journal, compass and map stay untouched.
    /// </summary>
    public sealed class Core : MelonMod
    {
        internal static MelonLogger.Instance Log { get; private set; }

        private bool _inWorld;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            Preferences.Initialize();
            Log.Msg("Orderwise " + DooDesch.ModVersion.Current + " - deals bundled from " + Preferences.BundleFrom
                    + " open deals, key " + Preferences.ToggleKey + ".");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _inWorld = sceneName == "Main";
            Hud.Bundler.Reset();
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (sceneName != "Main") return;
            _inWorld = false;
            Hud.Bundler.Reset();
        }

        public override void OnUpdate()
        {
            if (!_inWorld) return;
            Hud.Bundler.Tick();
        }
    }
}
