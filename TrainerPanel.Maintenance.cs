using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int ServiceReportPageSize = 5;
        private bool showMaintenanceOptions;
        private bool serviceSelectedItem;
        private GameGridInventory serviceReportInventory;
        private string serviceReportScope;
        private List<ServiceReportEntry> serviceReport;
        private int serviceReportPage;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawMaintenance(PlayerStore store)
        {
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Gesundheit", "Health"), theme.Title);
            GUILayout.Space(SectionGap);
            HealthData health = store.healthData;
            if (health != null)
            {
                bool wounded = health.isWoundedFresh || health.woundState > 0;
                GUILayout.Label(wounded
                    ? Text($"Verletzungswert · {Number(health.woundState)}", $"Wound level · {Number(health.woundState)}")
                    : Text("Keine Verletzung", "No wounds"));
                if (EnabledButton(Text("Verletzungen behandeln", "Treat wounds"), wounded, 225))
                {
                    TreatWounds(health);
                    MapUIManager map = GetDumpingGroundsMap();
                    if (map != null)
                        map.UpdateScavUI();

                    Feedback = Text("Verletzungen behandelt.", "Wounds treated.");
                }
            }

            GUILayout.EndVertical();
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Eigenes Ladeninventar", "Owned shop inventory"), theme.Title);
            GUILayout.Space(SectionGap);
            GameGridInventory inventory = GetShopInventory();
            if (inventory == null)
            {
                ClearServiceReport();
                GUILayout.Label(Text("Ladeninventar nicht verfügbar.", "Shop inventory is unavailable."));
                GUILayout.EndVertical();
                return;
            }

            bool selectedOnly = GUILayout.Toggle(serviceSelectedItem, Hint(
                Text("Nur ausgewählten Gegenstand warten", "Only service the selected item"),
                "Wähle den Gegenstand im Katalog aus. Alle eigenen Exemplare dieser ID werden berücksichtigt.",
                "Select the item in the catalog. All owned copies of that item ID are included."));
            if (selectedOnly != serviceSelectedItem)
            {
                serviceSelectedItem = selectedOnly;
                Feedback = "";
                ClearServiceReport();
                GUIUtility.ExitGUI();
            }
            string itemId = serviceSelectedItem ? selectedItem?.Id : null;
            bool scopeAvailable = !serviceSelectedItem || itemId != null;
            if (!ReferenceEquals(serviceReportInventory, inventory) || serviceReportScope != itemId || !scopeAvailable)
                ClearServiceReport();
            string scope = serviceSelectedItem
                ? (selectedItem?.Name ?? Text("Wähle zuerst einen Gegenstand im Katalog.", "Select an item in the catalog first."))
                : Text("Gesamtes eigenes Ladeninventar", "All owned shop inventory");
            GUILayout.Label(scope);
            DrawWorkshop(inventory, itemId, scopeAvailable);

            if (EnabledButton(Hint(serviceReport == null ? Text("Wartungsbedarf prüfen", "Check service needs") :
                Text("Wartungsbericht aktualisieren", "Refresh service report"),
                "Zeigt reparierbare und aufladbare Inventareinträge nach Artikel.",
                "Show entries that need repair or recharging, grouped by item."), scopeAvailable, GUI.skin.button))
            {
                serviceReportPage = 0;
                RefreshServiceReport(inventory, itemId);
                GUIUtility.ExitGUI();
            }
            string serviceLabel = serviceSelectedItem ? Text("Auswahl warten", "Service selection") :
                Text("Ladeninventar warten", "Service shop inventory");
            if (EnabledButton(Hint(serviceLabel,
                "Repariert eigene Ware und lädt wiederaufladbare Energiequellen im gewählten Bestand auf.",
                "Repair owned items and recharge rechargeable power sources within the selected scope."),
                scopeAvailable, theme.Primary))
                ServiceAndRefresh(inventory, itemId, StockService.All);

            bool showOptions = GUILayout.Toggle(showMaintenanceOptions, Text("Reparatur und Aufladen einzeln wählen", "Show separate repair and recharge buttons"));
            if (showOptions != showMaintenanceOptions)
            {
                showMaintenanceOptions = showOptions;
                GUIUtility.ExitGUI();
            }
            if (showMaintenanceOptions)
            {
                if (EnabledButton(Text("Haltbarkeit wiederherstellen", "Restore durability"), scopeAvailable))
                    ServiceAndRefresh(inventory, itemId, StockService.Repair);
                if (EnabledButton(Text("Energiequellen aufladen", "Recharge power sources"), scopeAvailable))
                    ServiceAndRefresh(inventory, itemId, StockService.Recharge);
            }
            if (serviceReport != null)
                DrawServiceReport(inventory);
            GUILayout.EndVertical();
            DrawStockRiskReport(inventory);
        }

        private static void TreatWounds(HealthData health)
        {
            health.OnHealingItemUsed();
            health.woundState = 0;
            health.isWoundStable = true;
        }

        private void ClearServiceReport()
        {
            serviceReport = null;
            serviceReportInventory = null;
            serviceReportScope = null;
            serviceReportPage = 0;
        }

        private void RefreshServiceReport(GameGridInventory inventory, string itemId)
        {
            try
            {
                var needs = MaintenanceScope(ReadOwnedStock(inventory), itemId)
                    .Select(item => (Id: item.identifier, Repair: RepairTarget(item) > 0, Recharge: RechargeTarget(item) > 0));
                List<ServiceReportEntry> report = BuildServiceReport(needs);
                if (report.Count > 0)
                {
                    var names = LocalizationSettings.StringDatabase.GetTable("Item");
                    foreach (ServiceReportEntry entry in report)
                    {
                        if (!string.IsNullOrEmpty(entry.Id))
                            entry.Name = names?.GetEntry($"item_{entry.Id}_name")?.Value;
                    }
                }
                serviceReport = report;
                serviceReportInventory = inventory;
                serviceReportScope = itemId;
                serviceReportPage = Math.Min(serviceReportPage, Math.Max(0, (report.Count - 1) / ServiceReportPageSize));
            }
            catch (Exception failure)
            {
                ClearServiceReport();
                Debug.LogWarning($"Probably Stolen Trainer: service report unavailable. {failure}");
                string message = Text("Wartungsbericht nicht verfügbar. Details im Spielprotokoll.",
                    "Service report unavailable. See the game log for details.");
                Feedback = message;
            }
        }

        private static List<ServiceReportEntry> BuildServiceReport(IEnumerable<(string Id, bool Repair, bool Recharge)> needs) =>
            needs.Where(entry => entry.Repair || entry.Recharge)
                .GroupBy(entry => entry.Id ?? "", StringComparer.Ordinal)
                .Select(group => new ServiceReportEntry(group.Key, group.Count(entry => entry.Repair), group.Count(entry => entry.Recharge)))
                .OrderByDescending(entry => (long)entry.Repairs + entry.Recharges)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();

        private void DrawServiceReport(GameGridInventory inventory)
        {
            if (serviceReport.Count == 0)
            {
                GUILayout.Label(Text("Keine Wartung nötig.", "No service needed."));
                return;
            }

            GUILayout.Space(SectionGap);
            GUILayout.Label(Text("Wartungsbericht", "Service report"), theme.Title);
            string repairs = Number(serviceReport.Sum(entry => (long)entry.Repairs));
            string recharges = Number(serviceReport.Sum(entry => (long)entry.Recharges));
            GUILayout.Label(Text($"Momentaufnahme · {repairs} zur Reparatur · {recharges} zum Aufladen",
                $"Snapshot · {repairs} need repair · {recharges} need recharging"));
            int first = serviceReportPage * ServiceReportPageSize;
            int end = Math.Min(first + ServiceReportPageSize, serviceReport.Count);
            for (int index = first; index < end; index++)
            {
                ServiceReportEntry entry = serviceReport[index];
                string name = entry.Name ?? (entry.Id.Length == 0 ? Text("Unbekannte Item-ID", "Unknown item ID") : entry.Id);
                GUILayout.Label(name);
                GUILayout.Label(Text($"Reparatur · {Number(entry.Repairs)} | Aufladen · {Number(entry.Recharges)}",
                    $"Repair · {Number(entry.Repairs)} | Recharge · {Number(entry.Recharges)}"));
                if (EnabledButton(Hint(Text("Diesen Artikel warten", "Service this item"),
                    "Prüft erneut alle eigenen Exemplare dieser Item-ID und wartet nur diese.",
                    "Recheck and service only owned copies of this item ID."), entry.Id.Length > 0, GUI.skin.button))
                    ServiceAndRefresh(inventory, entry.Id, StockService.All);
            }

            if (serviceReport.Count <= ServiceReportPageSize)
                return;

            GUILayout.BeginHorizontal();
            bool previous = EnabledButton(Text("Zurück", "Previous"), serviceReportPage > 0, 88);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{Number(first + 1)}–{Number(end)} / {Number(serviceReport.Count)}");
            GUILayout.FlexibleSpace();
            bool next = EnabledButton(Text("Weiter", "Next"), end < serviceReport.Count, 82);
            GUILayout.EndHorizontal();
            if (previous || next)
            {
                serviceReportPage += next ? 1 : -1;
                GUIUtility.ExitGUI();
            }
        }

        private void ServiceAndRefresh(GameGridInventory inventory, string itemId, StockService service)
        {
            MaintainStock(inventory, itemId, service);
            if (serviceReport != null)
                RefreshServiceReport(inventory, serviceReportScope);
            GUIUtility.ExitGUI();
        }

        private void MaintainStock(GameGridInventory inventory, string itemId, StockService service)
        {
            bool repair = (service & StockService.Repair) != 0;
            bool recharge = (service & StockService.Recharge) != 0;
            int repaired = 0;
            int recharged = 0;
            string status = "";
            try
            {
                foreach (GameItem item in MaintenanceScope(ReadOwnedStock(inventory), itemId))
                {
                    int durability = repair ? RepairTarget(item) : 0;
                    if (durability > 0)
                    {
                        DurabilityHelper.SetCurrentDurability(item, durability);
                        repaired++;
                    }

                    int charge = recharge ? RechargeTarget(item) : 0;
                    if (charge > 0)
                    {
                        PowerHelper.SetPowerSourceAt(item, charge);
                        recharged++;
                    }
                }
            }
            catch (Exception failure) when (!IsGameApiError(failure))
            {
                Debug.LogException(failure);
                status = Text("\nWartung abgebrochen. Details im Spielprotokoll.", "\nMaintenance stopped. See the game log for details.");
            }

            string repairs = Text($"Repariert · {Number(repaired)}", $"Repaired · {Number(repaired)}");
            string charges = Text($"Aufgeladen · {Number(recharged)}", $"Recharged · {Number(recharged)}");
            string result = repair && recharge ? $"{repairs} · {charges}" : repair ? repairs : charges;
            Feedback = result + status;
        }

        private sealed class ServiceReportEntry
        {
            internal ServiceReportEntry(string id, int repairs, int recharges)
            {
                Id = id;
                Repairs = repairs;
                Recharges = recharges;
            }

            internal string Id { get; }
            internal int Repairs { get; }
            internal int Recharges { get; }
            internal string Name { get; set; }
        }

        private static IEnumerable<GameItem> MaintenanceScope(IEnumerable<GameItem> stock, string itemId) =>
            itemId == null ? stock : stock.Where(item => (item.identifier ?? "") == itemId);

        private static int RepairTarget(GameItem item)
        {
            if (!item.IsTag(DurabilityHelper.DURABILITY_TAG))
                return 0;

            int maximum = DurabilityHelper.GetMaxDurability(item);
            return maximum > 0 && DurabilityHelper.GetRealDurability(item) < maximum ? maximum : 0;
        }

        private static int RechargeTarget(GameItem item)
        {
            if (!item.IsTag(PowerHelper.POWER_SOURCE_ITEM_TAG) || PowerHelper.IsDisposablePowerSource(item))
                return 0;

            int maximum = item.GetTagReadonly(PowerHelper.POWER_SOURCE_ITEM_MAX_ENERGY).GetInt();
            return maximum > 0 && !PowerHelper.IsPowerSourceFull(item) ? maximum : 0;
        }

        [Flags]
        private enum StockService
        {
            Repair = 1,
            Recharge = 2,
            All = Repair | Recharge
        }
    }
}
