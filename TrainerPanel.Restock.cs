using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private bool showFavoriteRestock;
        private List<RestockOrder> restockPlan;
        private GameGridInventory restockInventory;

        private void DrawFavoriteRestock()
        {
            bool show = GUILayout.Toggle(showFavoriteRestock, Text("Favoriten gesammelt auffüllen", "Restock favorites"));
            if (show != showFavoriteRestock)
            {
                showFavoriteRestock = show;
                GUIUtility.ExitGUI();
            }
            if (!showFavoriteRestock)
                return;

            GUILayout.BeginVertical(theme.Section);
            GameGridInventory inventory = GetShopInventory();
            if (inventory != restockInventory)
                restockPlan = null;
            GUILayout.Label(Text("Gespeicherte Mengen sind Zielbestände. Pro Vorgang werden bis zu 50 Stück eingeplant.",
                "Saved quantities are stock targets. Each batch plans up to 50 units."));
            if (EnabledButton(Text("Vorschau berechnen", "Preview restock"), inventory != null))
            {
                var stock = ReadOwnedStock(inventory).Where(item => !string.IsNullOrEmpty(item.identifier))
                    .GroupBy(item => item.identifier, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.unitCount), StringComparer.Ordinal);
                restockPlan = BuildRestockPlan(catalog, favorites, itemQuantities, stock);
                restockInventory = inventory;
                GUIUtility.ExitGUI();
            }

            if (restockPlan != null)
                DrawRestockPlan(inventory);
            GUILayout.EndVertical();
        }

        private void DrawRestockPlan(GameGridInventory inventory)
        {
            if (restockPlan.Count == 0)
            {
                GUILayout.Label(Text("Kein Nachschub nötig. Prüfe bei Bedarf die gespeicherten Mengen deiner Favoriten.",
                    "No restock needed. Check the saved quantities on your favorites if needed."));
                return;
            }

            foreach (RestockOrder order in restockPlan)
                GUILayout.Label($"+{Number(order.Planned)} · {order.Item.Name}");
            int total = restockPlan.Sum(order => order.Planned);
            if (GUILayout.Button(Hint(Text($"Bis zu {Number(total)} Stück auffüllen", $"Restock up to {Number(total)} units"),
                "Prüft Bestand und Zielmengen erneut. Fügt nie mehr hinzu als in der Vorschau gezeigt.",
                "Recheck stock and targets. Never add more than shown in the preview."), theme.Primary))
            {
                ApplyRestockPlan(inventory, restockPlan, total);
                restockPlan = null;
                GUIUtility.ExitGUI();
            }
        }

        private static List<RestockOrder> BuildRestockPlan(IEnumerable<ItemCatalogEntry> entries, ISet<string> favorites,
            IReadOnlyDictionary<string, int> targets, IReadOnlyDictionary<string, long> stock)
        {
            var plan = new List<RestockOrder>();
            int remaining = MaximumQuantity;
            foreach (ItemCatalogEntry entry in entries)
            {
                if (!favorites.Contains(entry.Id) || !targets.TryGetValue(entry.Id, out int target))
                    continue;

                stock.TryGetValue(entry.Id, out long current);
                int planned = Math.Min(remaining, MissingStock(target, current));
                if (planned == 0)
                    continue;

                plan.Add(new RestockOrder(entry, target, planned));
                remaining -= planned;
                if (remaining == 0)
                    break;
            }
            return plan;
        }

        private void ApplyRestockPlan(GameGridInventory inventory, IEnumerable<RestockOrder> orders, int total)
        {
            int added = 0;
            bool failed = false;
            foreach (RestockOrder order in orders)
            {
                string id = order.Item.Id;
                if (!favorites.Contains(id) || !itemQuantities.TryGetValue(id, out int target) ||
                    target != order.Target || !DirectoryMaster.Has<GameItem>(id))
                    continue;

                int needed = order.Remaining(ReadStockCount(inventory, id));
                if (needed == 0)
                    continue;

                var result = PlaceStockItems(inventory, id, needed);
                added += result.Added;
                if (result.Failed)
                {
                    failed = true;
                    break;
                }
            }

            string resultMessage = Text($"Favoriten aufgefüllt · {Number(added)}/{Number(total)} hinzugefügt.",
                $"Favorite restock · Added {Number(added)}/{Number(total)}.");
            Feedback = failed ? resultMessage + Text(" Details im Spielprotokoll.", " See the game log for details.") : resultMessage;
        }

        private sealed class RestockOrder
        {
            internal RestockOrder(ItemCatalogEntry item, int target, int planned)
            {
                Item = item;
                Target = target;
                Planned = planned;
            }

            internal ItemCatalogEntry Item { get; }
            internal int Target { get; }
            internal int Planned { get; }

            internal int Remaining(long current) => Math.Min(Planned, MissingStock(Target, current));
        }
    }
}
