#if DEBUG
using HarmonyLib;
using Il2CppScheduleOne;
using Il2CppScheduleOne.Economy;
using Il2CppScheduleOne.GameTime;
using Il2CppScheduleOne.Map;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.Product.Packaging;
using Il2CppScheduleOne.Quests;
using Orderwise.Hud;
using GameConsole = Il2CppScheduleOne.Console;

namespace Orderwise.Debugging
{
    /// <summary>
    /// DEBUG-only console commands, all under <c>orderwise</c>: create deals, hand the player product, press the
    /// key and print what the HUD holds.
    /// </summary>
    internal static class DevConsole
    {
        private const string Word = "orderwise";
        private static int _lastFrame = -1;
        private static string _lastSig = "";
        private static int _dealt;

        private static void Say(string line) => Core.Log.Msg("[Dev] " + line);

        private static bool Dispatch(string[] parts)
        {
            if (parts.Length == 0 || !string.Equals(parts[0], Word, StringComparison.OrdinalIgnoreCase)) return false;
            string signature = string.Join(" ", parts);
            if (Time.frameCount == _lastFrame && signature == _lastSig) return true;   // both overloads fired
            _lastFrame = Time.frameCount;
            _lastSig = signature;

            string sub = parts.Length > 1 ? parts[1].ToLowerInvariant() : "help";
            string arg = parts.Length > 2 ? parts[2] : null;
            string arg2 = parts.Length > 3 ? parts[3] : null;
            try
            {
                switch (sub)
                {
                    case "deals": Deals(int.TryParse(arg, out var n) ? n : 1); break;
                    case "give": Give(int.TryParse(arg, out var index) ? index : 0, int.TryParse(arg2, out var quantity) ? quantity : 0); break;
                    case "done": Finish(int.TryParse(arg, out var count) ? count : 1); break;
                    case "key": Bundler.Toggle(); Say("key: expanded=" + Bundler.Expanded); break;
                    case "set": Set(arg, arg2); break;
                    case "reset": Reset(); break;
                    case "dump": Dump(); break;
                    default:
                        Say("orderwise deals <n> | give <line> <units, 0 = all needed> | done <n> | key | set threshold|enabled|carried|sounds|animations|language <v> | reset | dump");
                        break;
                }
            }
            catch (Exception e) { Say(sub + " FAILED: " + e); }
            return true;
        }

        // A written offer, accepted the way the game accepts one. The game's own offer roll depends on free meeting
        // points and on the save's product list, so it cannot promise a number of deals.
        private static void Deals(int wanted)
        {
            var customers = Customer.UnlockedCustomers;
            int now = NetworkSingleton<TimeManager>.Instance.CurrentTime;
            var window = now >= 600 && now < 1200 ? EDealWindow.Morning
                : now >= 1200 && now < 1800 ? EDealWindow.Afternoon
                : now >= 1800 ? EDealWindow.Night
                : EDealWindow.LateNight;

            var products = new List<ProductDefinition>();
            foreach (var list in new[] { ProductManager.ListedProducts, ProductManager.DiscoveredProducts })
                for (int i = 0; i < list.Count && products.Count < 2; i++)
                    if (list[i] != null && !products.Exists(p => p.ID == list[i].ID)) products.Add(list[i]);
            var places = UnityEngine.Object.FindObjectsOfType<DeliveryLocation>();
            if (products.Count == 0 || places.Length == 0) { Say($"deals: products={products.Count} places={places.Length}"); return; }

            int[] units = { 2, 3, 5, 1, 4 };
            int made = 0, busy = 0;
            for (int i = 0; i < customers.Count && made < wanted; i++)
            {
                var customer = customers[i];
                if (customer == null || customer.CurrentContract != null) { busy++; continue; }
                try
                {
                    var entries = new ProductList();
                    entries.entries.Add(new ProductList.Entry
                    {
                        ProductID = products[_dealt % products.Count].ID,
                        Quantity = units[_dealt % units.Length],
                        Quality = EQuality.Standard,
                    });
                    var place = places[_dealt % places.Length];
                    var delivery = new QuestWindowConfig { IsEnabled = true };
                    customer.OfferedContractInfo = new ContractInfo(100f, entries, place.GUID.ToString(), delivery, true, 1, 0, false);
                    if (customer.ContractAccepted(window, true, null) == null) continue;
                    made++;
                    _dealt++;
                }
                catch (Exception e) { Say("customer " + i + ": " + e.Message); }
            }
            Say($"deals made={made} of {wanted} (unlocked {customers.Count}, busy {busy}, products {products.Count}, window {window})");
        }

        private static void Give(int lineIndex, int units)
        {
            var board = Bundler.Board;
            if (board == null || lineIndex >= board.Lines.Count) { Say("give: no line " + lineIndex); return; }
            var line = board.Lines[lineIndex];
            if (units <= 0) units = Math.Max(0, line.Needed - line.Carried);
            var packaging = Registry.GetItem("baggie")?.TryCast<PackagingDefinition>();
            var definition = Registry.GetItem(line.ProductId);
            var instance = definition?.GetDefaultInstance(units)?.TryCast<ProductItemInstance>();
            if (packaging == null || instance == null) { Say("give: no baggie or product " + line.ProductId); return; }
            instance.SetPackaging(packaging);
            PlayerSingleton<PlayerInventory>.Instance.AddItemToInventory(instance.TryCast<ItemInstance>());
            Say($"give: {units} x {line.Name} packaged");
        }

        private static void Finish(int count)
        {
            var board = Bundler.Board;
            if (board == null) { Say("done: nothing open"); return; }
            var open = new List<Contract>();
            foreach (var deal in board.Deals) open.Add(deal.Contract);
            int finished = 0;
            for (int i = 0; i < open.Count && finished < count; i++, finished++) open[i].Complete(true);
            Say("done: completed " + finished);
        }

        // A clean start for a check: no open deal of the player, no packaged product on the player.
        private static void Reset()
        {
            var contracts = Contract.Contracts;
            var open = new List<Contract>();
            for (int i = 0; i < contracts.Count; i++)
                if (contracts[i] != null && contracts[i].Dealer == null && contracts[i].State == EQuestState.Active)
                    open.Add(contracts[i]);
            foreach (var contract in open) contract.Complete(true);

            var slots = PlayerSingleton<PlayerInventory>.Instance.hotbarSlots;
            int cleared = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var product = slots[i]?.ItemInstance?.TryCast<ProductItemInstance>();
                if (product == null || product.AppliedPackaging == null) continue;
                slots[i].ClearStoredInstance();
                cleared++;
            }
            Say($"reset: completed {open.Count} deals, cleared {cleared} product slots");
        }

        private static void Set(string key, string value)
        {
            bool on = value == "1" || value == "true" || value == "on";
            switch (key)
            {
                case "threshold": Preferences.BundleFrom = int.Parse(value); break;
                case "enabled": Preferences.Enabled = on; break;
                case "carried": Preferences.ShowCarried = on; break;
                case "sounds": Preferences.Sounds = on; break;
                case "animations": Preferences.Animations = on; break;
                case "language": MelonLoader.MelonPreferences.GetEntry<string>("DooDesch", "Language").Value = value; break;
                default: Say("set: unknown " + key); return;
            }
            Say("set " + key + " = " + value);
        }

        private static void Dump()
        {
            var board = Bundler.Board;
            int open = board?.Deals.Count ?? 0, parked = 0, visible = 0;
            var container = Singleton<Il2CppScheduleOne.UI.HUD>.Instance.QuestEntryContainer;
            for (int i = 0; i < container.childCount; i++)
            {
                var child = container.GetChild(i);
                if (!child.gameObject.activeSelf) continue;
                var hud = child.GetComponent<Il2CppScheduleOne.UI.QuestHUDUI>();
                var label = hud != null ? hud.MainLabel : child.GetComponentInChildren<Il2CppTMPro.TextMeshProUGUI>();
                bool isParked = hud != null && VanillaEntries.IsParked(hud);
                if (isParked) parked++; else visible++;
                Say($"hud[{i}] {(isParked ? "parked " : "visible")} x={child.GetComponent<RectTransform>().anchoredPosition.x:0} "
                    + $"h={child.GetComponent<RectTransform>().rect.height:0} \"{label?.text}\"");
            }
            if (Bundler.Bundled)
            {
                var block = container.Find("Orderwise block");
                foreach (var text in block.GetComponentsInChildren<Il2CppTMPro.TextMeshProUGUI>(false))
                    Say("block \"" + text.text.Replace("\n", " / ") + "\"");
            }
            Say($"state deals={open} bundled={Bundler.Bundled} expanded={Bundler.Expanded} parked={parked} visible={visible} "
                + $"contracts={Contract.Contracts.Count} refresh={Bundler.LastRefreshMs:0.00}ms");
        }

        [HarmonyPatch(typeof(GameConsole), nameof(GameConsole.SubmitCommand), new Type[] { typeof(string) })]
        private static class SubmitString
        {
            private static bool Prefix(string args) =>
                string.IsNullOrWhiteSpace(args) || !Dispatch(args.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        }

        [HarmonyPatch(typeof(GameConsole), nameof(GameConsole.SubmitCommand), new Type[] { typeof(Il2CppSystem.Collections.Generic.List<string>) })]
        private static class SubmitList
        {
            private static bool Prefix(Il2CppSystem.Collections.Generic.List<string> args)
            {
                if (args == null || args.Count == 0) return true;
                var parts = new string[args.Count];
                for (int i = 0; i < args.Count; i++) parts[i] = args[i];
                return !Dispatch(parts);
            }
        }
    }
}
#endif
