using Il2CppScheduleOne;
using Il2CppScheduleOne.Product;
using Il2CppScheduleOne.Quests;
using Il2CppScheduleOne.UI;

namespace Orderwise.Deals
{
    /// <summary>One open, tracked deal of the player.</summary>
    internal sealed class Deal
    {
        internal string Id;
        internal Contract Contract;
        internal QuestHUDUI Hud;
        internal int ExpiresIn;
        internal float Distance;
        internal string Customer;
        internal string Location;
        internal string Items;
        internal readonly List<(string productId, int quantity)> Orders = new();
    }

    /// <summary>One product over all open deals.</summary>
    internal sealed class ProductLine
    {
        internal string ProductId;
        internal string Name;
        internal int Needed;
        internal int Carried;
    }

    /// <summary>What the block shows, read from the game.</summary>
    internal sealed class DealBoard
    {
        internal readonly List<Deal> Deals = new();
        internal readonly List<ProductLine> Lines = new();
        internal Deal Next;

        // Names and places do not change while a deal is open; reading them once per deal keeps a refresh cheap.
        private static readonly Dictionary<string, Deal> Known = new();
        private static readonly Dictionary<string, string> ProductNames = new();

        internal static void Forget()
        {
            Known.Clear();
            ProductNames.Clear();
        }

        /// <summary>Open deals the vanilla HUD shows: active, the player's own (no dealer) and tracked in the journal.</summary>
        internal static DealBoard Read()
        {
            var board = new DealBoard();
            var contracts = Contract.Contracts;
            if (contracts == null) return board;

            var player = Player.Local;
            for (int i = 0; i < contracts.Count; i++)
            {
                var contract = contracts[i];
                if (contract == null || contract.State != EQuestState.Active) continue;
                if (contract.Dealer != null || !contract.IsTracked) continue;
                var hud = contract.hudUI;
                if (hud == null) continue;

                try
                {
                    var deal = Describe(contract);
                    deal.Hud = hud;
                    deal.ExpiresIn = contract.Expires ? contract.GetMinsUntilExpiry() : int.MaxValue;
                    var place = contract.DeliveryLocation;
                    deal.Distance = player != null && place != null
                        ? Vector3.Distance(player.transform.position, place.transform.position)
                        : float.MaxValue;
                    board.Deals.Add(deal);
                }
                catch (Exception e)
                {
                    Core.Log.Warning("[Deals] a contract could not be read and stays in the normal list: " + e.Message);
                }
            }

            board.Sum();
            return board;
        }

        private static Deal Describe(Contract contract)
        {
            string id = contract.GUID.ToString();
            if (Known.TryGetValue(id, out var deal) && deal.Contract == contract) return deal;

            deal = new Deal { Id = id, Contract = contract };
            var npc = contract.Customer != null ? contract.Customer.GetComponent<Il2CppScheduleOne.NPCs.NPC>() : null;
            deal.Customer = npc != null ? GameCompat.Get<string>(npc, "ShortDisplayName", "FirstName", "fullName") ?? "?" : "?";
            var place = contract.DeliveryLocation;
            deal.Location = place != null ? GameCompat.Get<string>(place, "Name", "LocationName") ?? "?" : "?";

            var parts = new List<string>();
            var entries = contract.ProductList.entries;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null) continue;
                deal.Orders.Add((entry.ProductID, entry.Quantity));
                parts.Add(entry.Quantity + "x " + ProductName(entry.ProductID));
            }
            deal.Items = string.Join(", ", parts);
            Known[id] = deal;
            return deal;
        }

        private static string ProductName(string productId)
        {
            if (ProductNames.TryGetValue(productId, out var name)) return name;
            var item = Registry.GetItem(productId);
            name = item != null ? GameCompat.Get<string>(item, "Name") : null;
            if (string.IsNullOrEmpty(name))
            {
                Core.Log.Warning("[Deals] no display name for product " + productId + ", showing its id.");
                name = productId;
            }
            return ProductNames[productId] = name;
        }

        private void Sum()
        {
            var byProduct = new Dictionary<string, ProductLine>();
            foreach (var deal in Deals)
            {
                foreach (var (productId, quantity) in deal.Orders)
                {
                    if (!byProduct.TryGetValue(productId, out var line))
                    {
                        line = new ProductLine { ProductId = productId, Name = ProductName(productId) };
                        byProduct[productId] = line;
                        Lines.Add(line);
                    }
                    line.Needed += quantity;
                }

                // Ends first; with the same end, the closer one.
                if (Next == null || deal.ExpiresIn < Next.ExpiresIn
                    || (deal.ExpiresIn == Next.ExpiresIn && deal.Distance < Next.Distance))
                    Next = deal;
            }

            Lines.Sort((a, b) => a.Needed != b.Needed ? b.Needed.CompareTo(a.Needed) : string.CompareOrdinal(a.Name, b.Name));
            CountCarried(byProduct);
        }

        /// <summary>Packaged product in the player's inventory, the only kind a handover takes.</summary>
        private static void CountCarried(Dictionary<string, ProductLine> byProduct)
        {
            if (byProduct.Count == 0 || !PlayerSingleton<PlayerInventory>.InstanceExists) return;
            var slots = PlayerSingleton<PlayerInventory>.Instance.hotbarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                var item = slots[i]?.ItemInstance;
                var product = item?.TryCast<ProductItemInstance>();
                if (product == null || product.AppliedPackaging == null) continue;
                if (byProduct.TryGetValue(product.ID, out var line)) line.Carried += product.Quantity * product.Amount;
            }
        }
    }
}
