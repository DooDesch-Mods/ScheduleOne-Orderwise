using DooDesch.Localization;
using Il2CppScheduleOne.Persistence;
using Il2CppScheduleOne.Quests;
using Il2CppScheduleOne.UI;
using Orderwise.Deals;

namespace Orderwise.Hud
{
    /// <summary>
    /// Decides between the game's list and the block, and keeps the block current.
    ///
    /// The deals are read a few times a second and at once when their number changes; a new contract builds its
    /// HUD entry in the same call that lists it, so it is bundled on the next frame.
    /// </summary>
    internal static class Bundler
    {
        private const float RefreshSeconds = 0.25f;
        private const float CountSeconds = 0.7f;
        private const string Grey = "#C0C0C0";
        private const string Green = "#5FD09A";
        private const string Orange = "#FFB43C";
        private const string Red = "#FF7A7A";

        private sealed class Counter
        {
            internal float FromNeeded, FromCarried, StartedAt = -10f;
            internal int Needed, Carried;

            internal (int needed, int carried) At(float now)
            {
                float t = Preferences.Animations ? Mathf.Clamp01((now - StartedAt) / CountSeconds) : 1f;
                return (Mathf.RoundToInt(Mathf.Lerp(FromNeeded, Needed, t)), Mathf.RoundToInt(Mathf.Lerp(FromCarried, Carried, t)));
            }
        }

        private static BlockView _view;
        private static DealBoard _board;
        private static readonly Dictionary<string, Counter> Counters = new();
        private static readonly HashSet<string> SeenDeals = new();
        private static float _nextRefresh;
        private static int _lastContracts = -1;
        private static bool _expanded;
        private static bool _baseline;
        private static bool _failed;

        internal static bool Expanded => _expanded;
        internal static bool Bundled => _view != null && _view.Alive && _view.Visible;
        internal static DealBoard Board => _board;
        internal static float LastRefreshMs { get; private set; }

        internal static void Reset()
        {
            _view = null;
            _board = null;
            _expanded = false;
            _baseline = false;
            _failed = false;
            _lastContracts = -1;
            _nextRefresh = 0f;
            Counters.Clear();
            SeenDeals.Clear();
            VanillaEntries.Forget();
            DealBoard.Forget();
            Assets.Reset();
        }

        internal static void Tick()
        {
            if (_failed) return;
            try
            {
                if (Input.GetKeyDown(Preferences.ToggleKey) && !Il2CppScheduleOne.GameInput.IsTyping) Toggle();

                var contracts = Contract.Contracts;
                int count = contracts?.Count ?? 0;
                if (count != _lastContracts || Time.unscaledTime >= _nextRefresh)
                {
                    _lastContracts = count;
                    _nextRefresh = Time.unscaledTime + RefreshSeconds;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
#if SNITCH
                    using (Snitch.Api.Profiler.Sample("Orderwise.Refresh"))
#endif
                        Refresh();
                    LastRefreshMs = (float)watch.Elapsed.TotalMilliseconds;
                }

                if (Bundled)
                {
#if SNITCH
                    using var frame = Snitch.Api.Profiler.Sample("Orderwise.Frame");
#endif
                    WriteCounts();
                    _view.Animate();
                }
            }
            catch (Exception e)
            {
                // A broken block must never cost the player the deal list.
                _failed = true;
                Core.Log.Error("[Hud] Orderwise stopped, the normal deal list stays: " + e);
                Unbundle();
            }
        }

        /// <summary>The key: from the block to the game's list and back.</summary>
        internal static void Toggle()
        {
            if (!Preferences.Enabled || _board == null || _board.Deals.Count < Preferences.BundleFrom) return;
            _expanded = !_expanded;
            Sounds.Play(Sounds.Fold);
            Refresh();
            if (!_expanded) return;
            foreach (var deal in _board.Deals)
                if (deal.Hud != null && deal.Hud.Animation != null && deal.Hud.gameObject.activeInHierarchy)
                    deal.Hud.Animation.Play("Quest enter");
        }

        private static void Refresh()
        {
            if (!Singleton<HUD>.InstanceExists) return;
            // A save that is still loading lists its contracts one by one; none of them is news.
            if (Singleton<LoadManager>.InstanceExists && Singleton<LoadManager>.Instance.IsLoading)
            {
                _baseline = false;
                return;
            }
            _board = DealBoard.Read();

            bool wanted = Preferences.Enabled && _board.Deals.Count >= Preferences.BundleFrom;
            if (!wanted) _expanded = false;
            if (!wanted || _expanded)
            {
                Unbundle();
                Remember();
                return;
            }

            var container = Singleton<HUD>.Instance.QuestEntryContainer;
            if (_view == null || !_view.Alive)
                _view = BlockView.Create(container, _board.Next.Contract.IconPrefab);

            int first = int.MaxValue;
            var counted = new HashSet<int>();
            foreach (var deal in _board.Deals)
            {
                VanillaEntries.Park(deal.Hud);
                counted.Add(deal.Hud.GetInstanceID());
                first = Math.Min(first, deal.Hud.transform.GetSiblingIndex());
            }
            VanillaEntries.UnparkDropped(counted);

            bool appeared = !_view.Visible;
            if (appeared)
            {
                // The block takes the place of the first deal; moving down, its own slot no longer counts.
                int own = _view.Transform.GetSiblingIndex();
                _view.Transform.SetSiblingIndex(own < first ? first - 1 : first);
                Counters.Clear();
            }
            Render(appeared);
            if (appeared)
            {
                _view.Show();
                _view.Relayout();
                Core.Log.Msg("[Hud] bundled " + _board.Deals.Count + " deals into one block.");
            }
            Remember();
        }

        private static void Unbundle()
        {
            if (_view != null && _view.Alive && _view.Visible)
            {
                _view.Hide();
                Core.Log.Msg("[Hud] normal deal list.");
            }
            VanillaEntries.UnparkAll();
        }

        // What was open at the last look, so only a deal that is new after that counts as new.
        private static void Remember()
        {
            SeenDeals.Clear();
            foreach (var deal in _board.Deals) SeenDeals.Add(deal.Id);
            _baseline = true;
        }

        private static void Render(bool appeared)
        {
            int added = 0;
            if (_baseline)
                foreach (var deal in _board.Deals)
                    if (!SeenDeals.Contains(deal.Id)) added++;
            bool newDeal = added > 0;

            _view.SetTitle(L10n.T("{0} open deals", _board.Deals.Count));

            bool changed = false, filled = false;
            float now = Time.unscaledTime;
            bool carried = Preferences.ShowCarried;

            for (int i = 0; i < _board.Lines.Count; i++)
            {
                var line = _board.Lines[i];
                var row = _view.RowAt(i);
                changed |= _view.Use(row);
                row.Pulse = false;

                bool known = Counters.TryGetValue(line.ProductId, out var counter);
                if (!known) Counters[line.ProductId] = counter = new Counter();
                bool wasEnough = known && counter.Carried >= counter.Needed;
                bool enough = line.Carried >= line.Needed;

                if (!known || counter.Needed != line.Needed || counter.Carried != line.Carried)
                {
                    var (fromNeeded, fromCarried) = known ? counter.At(now) : (0, 0);
                    // A block that just appeared counts up from zero.
                    counter.FromNeeded = fromNeeded;
                    counter.FromCarried = fromCarried;
                    counter.Needed = line.Needed;
                    counter.Carried = line.Carried;
                    counter.StartedAt = now;
                    changed = true;
                    if (known) row.Punch(0.22f);
                    // Only the line a new deal adds to lights up.
                    if (newDeal && !appeared && (!known || (int)counter.FromNeeded < line.Needed))
                    {
                        row.Flash(Fx.Gold);
                        row.Punch(0.3f);
                    }
                }

                bool justFilled = carried && enough && known && !wasEnough;
                filled |= justFilled;
                _view.SetCheck(row, carried && enough, justFilled || (appeared && enough));
                WriteProduct(row, line, counter.At(now));
                // A block that just appeared has popped first.
                if (justFilled) _view.Celebrate(row, 0f);
                else if (appeared && carried && enough) _view.Celebrate(row, 0.5f);
            }

            // The deal that ends first: who and how long, then what and where.
            int index = _board.Lines.Count;
            var next = _board.Next;
            var head = _view.RowAt(index);
            changed |= _view.Use(head);
            _view.SetCheck(head, false, false);
            head.Pulse = next.ExpiresIn < 120;
            changed |= Write(head, L10n.T("Next: {0}", next.Customer) + " " + Status(next.ExpiresIn).Replace(' ', '\u00A0'));

            var detail = _view.RowAt(index + 1);
            changed |= _view.Use(detail);
            _view.SetCheck(detail, false, false);
            detail.Pulse = false;
            string text = next.Items + ", " + next.Location;
            if (_board.Deals.Count > 1)
                text += "\n<color=" + Grey + ">" + L10n.T("+{0} more", _board.Deals.Count - 1) + "</color>";
            changed |= Write(detail, text);

            _view.TrimRows(index + 2);

            if (changed && !appeared) _view.Relayout();
            if (newDeal)
            {
                _view.NewDeal(added, appeared ? 0.4f : 0f);
                Sounds.Play(Sounds.Pop);
            }
            if (filled) Sounds.Play(Sounds.Done);
        }

        private static void WriteCounts()
        {
            if (_board == null) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < _board.Lines.Count && i < _view.RowCount; i++)
            {
                if (!Counters.TryGetValue(_board.Lines[i].ProductId, out var counter)) continue;
                // One frame past the end writes the exact final numbers.
                if (now - counter.StartedAt > CountSeconds + 0.1f) continue;
                WriteProduct(_view.RowAt(i), _board.Lines[i], counter.At(now));
            }
        }

        private static void WriteProduct(BlockView.Row row, ProductLine line, (int needed, int carried) shown)
        {
            string text = Preferences.ShowCarried
                ? "<color=" + (line.Carried >= line.Needed ? Green : Orange) + ">" + shown.carried + "</color> / "
                  + shown.needed + " " + line.Name
                : shown.needed + "x " + line.Name;
            Write(row, text);
        }

        private static bool Write(BlockView.Row row, string text)
        {
            if (row.Label.text == text) return false;
            row.Label.text = text;
            row.Label.ForceMeshUpdate();
            return true;
        }

        /// <summary>"(Begins in 4 hrs)" or "(Expires in 40 min)", coloured like the game's own deal titles.</summary>
        private static string Status(int minutes)
        {
            if (minutes == int.MaxValue) return string.Empty;
            // A deal window is six hours long; anything above that has not started.
            int untilStart = minutes - 360;
            string color = untilStart > 0 ? Grey : minutes < 120 ? Red : Green;
            return "<color=" + color + ">(" + (untilStart > 0 ? Begins(untilStart) : Expires(minutes)) + ")</color>";
        }

        private static string Begins(int minutes)
        {
            if (GameCompat.Is048 && GameString("GetStartsInString", minutes) is { } text) return text;
            return minutes >= 60 ? L10n.T("Begins in {0} hrs", minutes / 60) : L10n.T("Begins in {0} min", minutes);
        }

        private static string Expires(int minutes)
        {
            if (GameCompat.Is048 && GameString("GetExpiresInString", minutes) is { } text) return text;
            return minutes >= 60 ? L10n.T("Expires in {0} hrs", minutes / 60) : L10n.T("Expires in {0} min", minutes);
        }

        // 0.4.8 translates these itself.
        private static string GameString(string method, int minutes)
        {
            if (!NetworkSingleton<QuestManager>.InstanceExists) return null;
            return GameCompat.Call(NetworkSingleton<QuestManager>.Instance, new[] { method }, minutes) as string;
        }
    }
}
