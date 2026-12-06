using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int RestockPageSize = 5;
        private bool showFavoriteRestock;
        private List<RestockOrder> restockPlan;
        private GameGridInventory restockInventory;
        private int restockPage;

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
            if (inventory == null || !ReferenceEquals(inventory, restockInventory))
                restockPlan = null;
            GUILayout.Label(Text("Gespeicherte Mengen sind Zielbestände. Pro Vorgang werden bis zu 50 Stück eingeplant.",
                "Saved quantities are stock targets. Each batch plans up to 50 units."));
            if (EnabledButton(Text("Vorschau berechnen", "Preview restock"), inventory != null))
            {
                var stock = CountStockById(inventory);
                restockPlan = BuildRestockPlan(catalog, favorites, itemQuantities, stock);
                restockInventory = inventory;
                restockPage = 0;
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

            GUILayout.Label(Text("Wähle die Favoriten für diesen Vorgang.", "Choose which favorites to restock in this batch."));
            int first = restockPage * RestockPageSize;
            int end = Math.Min(first + RestockPageSize, restockPlan.Count);
            for (int index = first; index < end; index++)
            {
                RestockOrder order = restockPlan[index];
                string amount = Number(order.Planned);
                order.Included = GUILayout.Toggle(order.Included, Hint($"+{amount} · {order.Item.Name}",
                    "Diesen Favoriten in den Vorgang aufnehmen.", "Include this favorite in the batch."));
                string quantities = $"{Number(order.StockAtPreview)} / {Number(order.Target)}";
                GUILayout.Label(Text($"Bestand bei Vorschau / Ziel · {quantities}", $"Stock at preview / target · {quantities}"));
            }

            if (restockPlan.Count > RestockPageSize)
            {
                GUILayout.BeginHorizontal();
                bool previous = EnabledButton(Text("Zurück", "Previous"), restockPage > 0, 88);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"{Number(first + 1)}–{Number(end)} / {Number(restockPlan.Count)}");
                GUILayout.FlexibleSpace();
                bool next = EnabledButton(Text("Weiter", "Next"), end < restockPlan.Count, 82);
                GUILayout.EndHorizontal();
                if (previous || next)
                {
                    restockPage += next ? 1 : -1;
                    GUIUtility.ExitGUI();
                }
            }

            int total = restockPlan.Where(order => order.Included).Sum(order => order.Planned);
            if (EnabledButton(Hint(Text($"Auswahl auffüllen · bis zu {Number(total)}", $"Restock selection · up to {Number(total)}"),
                "Prüft Bestand und Zielmengen erneut. Fügt nie mehr hinzu als in der Vorschau gezeigt.",
                "Recheck stock and targets. Never add more than shown in the preview."), total > 0, theme.Primary))
            {
                ApplyRestockPlan(inventory, restockPlan.Where(order => order.Included), total);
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

                plan.Add(new RestockOrder(entry, target, current, planned));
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
            internal RestockOrder(ItemCatalogEntry item, int target, long stockAtPreview, int planned)
            {
                Item = item;
                Target = target;
                StockAtPreview = stockAtPreview;
                Planned = planned;
            }

            internal ItemCatalogEntry Item { get; }
            internal int Target { get; }
            internal long StockAtPreview { get; }
            internal int Planned { get; }
            internal bool Included { get; set; } = true;

            internal int Remaining(long current) => Math.Min(Planned, MissingStock(Target, current));
        }
    }
}
