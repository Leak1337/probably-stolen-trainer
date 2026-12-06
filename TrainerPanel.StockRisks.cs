using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int RiskReportPageSize = 6;
        private static readonly ItemAuthenticity[] StockRisks =
        {
            ItemAuthenticity.Counterfeit, ItemAuthenticity.Replica, ItemAuthenticity.Stolen,
            ItemAuthenticity.Contraband, ItemAuthenticity.MisrepresentedDurability
        };
        private List<StockRiskEntry> stockRiskReport;
        private GameGridInventory stockRiskInventory;
        private int stockRiskPage;

        private static IEnumerable<GameItem> ReadOwnedStock(GameGridInventory inventory) =>
            DistinctStock(GraphUtils.FindAllChildrenType<GameItem>(inventory, GeneralHelper.IsItemOwned));

        private static IEnumerable<GameItem> DistinctStock(IEnumerable<GameItem> stock)
        {
            var counted = new HashSet<GameItem>();
            foreach (GameItem item in stock)
            {
                if (item != null && item.unitCount > 0 && counted.Add(item))
                    yield return item;
            }
        }

        private static StockRiskSummary CountStockRisks(IEnumerable<GameItem> stock)
        {
            var summary = new StockRiskSummary();
            foreach (GameItem item in stock)
                summary.Add(InspectionOptions.ReadAuthenticity(item), item.unitCount);
            return summary;
        }

        private static List<StockRiskEntry> BuildStockRiskReport(IEnumerable<GameItem> stock) =>
            stock.Where(item => !string.IsNullOrEmpty(item.identifier))
                .GroupBy(item => item.identifier, StringComparer.Ordinal)
                .Select(group => new StockRiskEntry(group.Key, CountStockRisks(group)))
                .Where(entry => entry.Risks.AffectedUnits > 0)
                .OrderByDescending(entry => entry.Risks.AffectedUnits)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();

        private void DrawStockRiskReport(GameGridInventory inventory)
        {
            if (stockRiskInventory != inventory)
                stockRiskReport = null;

            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Risiken im Ladenbestand", "Shop stock risks"), theme.Title);
            if (GUILayout.Button(Hint(
                stockRiskReport == null ? Text("Gesamten Bestand prüfen", "Inspect all stock") : Text("Bericht aktualisieren", "Refresh report"),
                "Prüft eigene Ware im Laden und in Behältern. Der Bericht ist eine Momentaufnahme.",
                "Check owned items in the shop, including those in containers. The report is a snapshot.")))
            {
                try
                {
                    RefreshStockRiskReport(inventory);
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    stockRiskReport = null;
                    Debug.LogWarning($"Probably Stolen Trainer: stock inspection unavailable. {error}");
                    Feedback = Text("Bestandsanalyse nicht verfügbar. Details im Spielprotokoll.",
                        "Stock inspection is unavailable. See the game log for details.");
                }
                GUIUtility.ExitGUI();
            }

            if (stockRiskReport != null)
                DrawStockRiskReportPage();
            GUILayout.EndVertical();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void RefreshStockRiskReport(GameGridInventory inventory)
        {
            List<StockRiskEntry> report = BuildStockRiskReport(ReadOwnedStock(inventory));
            if (report.Count > 0)
            {
                StringTable names = LocalizationSettings.StringDatabase.GetTable("Item");
                foreach (StockRiskEntry entry in report)
                    entry.Name = names?.GetEntry($"item_{entry.Id}_name")?.Value;
            }
            stockRiskReport = report;
            stockRiskInventory = inventory;
            stockRiskPage = 0;
            Feedback = "";
        }

        private void DrawStockRiskReportPage()
        {
            if (stockRiskReport.Count == 0)
            {
                GUILayout.Label(Text("Keine unterstützten Risiken gefunden.", "No supported risks found."));
                return;
            }

            int first = stockRiskPage * RiskReportPageSize;
            int end = Math.Min(first + RiskReportPageSize, stockRiskReport.Count);
            for (int index = first; index < end; index++)
            {
                StockRiskEntry entry = stockRiskReport[index];
                string count = Number(entry.Risks.AffectedUnits);
                string heading = $"{entry.Name ?? entry.Id} · {Text($"{count} betroffen", $"{count} affected")}";
                if (GUILayout.Button(Hint(heading, "Diesen Gegenstand im Katalog öffnen.",
                    "Open this item in the catalog."), theme.ToolResult))
                {
                    catalogItemToOpen = entry.Id;
                    NavigateTo(PanelTab.Items);
                }
                GUILayout.Label(entry.Risks.Describe());
            }

            if (stockRiskReport.Count <= RiskReportPageSize)
                return;

            GUILayout.BeginHorizontal();
            bool previous = EnabledButton(Text("Zurück", "Previous"), stockRiskPage > 0, 88);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{Number(first + 1)}–{Number(end)} / {Number(stockRiskReport.Count)}");
            GUILayout.FlexibleSpace();
            bool next = EnabledButton(Text("Weiter", "Next"), end < stockRiskReport.Count, 82);
            GUILayout.EndHorizontal();
            if (previous || next)
            {
                stockRiskPage += next ? 1 : -1;
                GUIUtility.ExitGUI();
            }
        }

        private sealed class StockRiskEntry
        {
            internal StockRiskEntry(string id, StockRiskSummary risks)
            {
                Id = id;
                Risks = risks;
            }

            internal string Id { get; }
            internal string Name { get; set; }
            internal StockRiskSummary Risks { get; }
        }

        private sealed class StockRiskSummary
        {
            private readonly long[] counts = new long[StockRisks.Length];
            internal long AffectedUnits { get; private set; }

            internal void Add(ItemAuthenticity risks, int quantity)
            {
                bool affected = false;
                for (int index = 0; index < StockRisks.Length; index++)
                {
                    if ((risks & StockRisks[index]) == 0)
                        continue;

                    counts[index] += quantity;
                    affected = true;
                }
                if (affected)
                    AffectedUnits += quantity;
            }

            internal string Describe()
            {
                var details = new List<string>();
                for (int index = 0; index < StockRisks.Length; index++)
                {
                    if (counts[index] <= 0)
                        continue;

                    InspectionOptions.AddAuthenticity(details, StockRisks[index]);
                    details[details.Count - 1] = $"{details[details.Count - 1]} ×{Number(counts[index])}";
                }
                return string.Join("  |  ", details);
            }
        }
    }
}
