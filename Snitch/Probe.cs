#if SNITCH
using Snitch.Api;

namespace Orderwise.Profiling
{
    /// <summary>DEBUG-only Snitch panel; the host finds Register() by itself. The Release DLL has no Snitch types.</summary>
    internal static class SnitchProbe
    {
        public static void Register()
        {
            Panel p = Profiler.RegisterPanel("Orderwise", "Orderwise");
            p.Text(() => Hud.Bundler.Bundled ? "bundled, " + Hud.Bundler.Board.Deals.Count + " deals" : "normal list");
            p.Counter("Refresh", () => Hud.Bundler.LastRefreshMs, "ms");
        }
    }
}
#endif
