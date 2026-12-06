using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private bool showMaintenanceOptions;
        private bool serviceSelectedItem;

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
            }
            string itemId = serviceSelectedItem ? selectedItem?.Id : null;
            bool scopeAvailable = !serviceSelectedItem || itemId != null;
            string scope = serviceSelectedItem
                ? (selectedItem?.Name ?? Text("Wähle zuerst einen Gegenstand im Katalog.", "Select an item in the catalog first."))
                : Text("Gesamtes eigenes Ladeninventar", "All owned shop inventory");
            GUILayout.Label(scope);

            if (EnabledButton(Hint(Text("Wartungsbedarf prüfen", "Check service needs"),
                "Zählt reparierbare und aufladbare Inventareinträge, ohne sie zu verändern.",
                "Count entries that need repair or recharging."), scopeAvailable, GUI.skin.button))
                MaintainStock(inventory, itemId, StockService.All, preview: true);
            string serviceLabel = serviceSelectedItem ? Text("Auswahl warten", "Service selection") :
                Text("Ladeninventar warten", "Service shop inventory");
            if (EnabledButton(Hint(serviceLabel,
                "Repariert eigene Ware und lädt wiederaufladbare Energiequellen im gewählten Bestand auf.",
                "Repair owned items and recharge rechargeable power sources within the selected scope."),
                scopeAvailable, theme.Primary))
                MaintainStock(inventory, itemId, StockService.All, preview: false);

            bool showOptions = GUILayout.Toggle(showMaintenanceOptions, Text("Reparatur und Aufladen einzeln wählen", "Show separate repair and recharge buttons"));
            if (showOptions != showMaintenanceOptions)
            {
                showMaintenanceOptions = showOptions;
                GUIUtility.ExitGUI();
            }
            if (showMaintenanceOptions)
            {
                if (EnabledButton(Text("Haltbarkeit wiederherstellen", "Restore durability"), scopeAvailable))
                    MaintainStock(inventory, itemId, StockService.Repair, preview: false);
                if (EnabledButton(Text("Energiequellen aufladen", "Recharge power sources"), scopeAvailable))
                    MaintainStock(inventory, itemId, StockService.Recharge, preview: false);
            }
            GUILayout.EndVertical();
            DrawStockRiskReport(inventory);
        }

        private static void TreatWounds(HealthData health)
        {
            health.OnHealingItemUsed();
            health.woundState = 0;
            health.isWoundStable = true;
        }

        private void MaintainStock(GameGridInventory inventory, string itemId, StockService service, bool preview)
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
                        if (!preview)
                            DurabilityHelper.SetCurrentDurability(item, durability);
                        repaired++;
                    }

                    int charge = recharge ? RechargeTarget(item) : 0;
                    if (charge > 0)
                    {
                        if (!preview)
                            PowerHelper.SetPowerSourceAt(item, charge);
                        recharged++;
                    }
                }
            }
            catch (Exception failure) when (!IsGameApiError(failure))
            {
                Debug.LogException(failure);
                status = preview
                    ? Text("\nPrüfung abgebrochen. Details im Spielprotokoll.", "\nCheck stopped. See the game log for details.")
                    : Text("\nWartung abgebrochen. Details im Spielprotokoll.", "\nMaintenance stopped. See the game log for details.");
            }

            string repairs = preview
                ? Text($"Reparatur nötig: {Number(repaired)}", $"Need repair: {Number(repaired)}")
                : Text($"Repariert: {Number(repaired)}", $"Repaired: {Number(repaired)}");
            string charges = preview
                ? Text($"Aufladen nötig: {Number(recharged)}", $"Need recharge: {Number(recharged)}")
                : Text($"Aufgeladen: {Number(recharged)}", $"Recharged: {Number(recharged)}");
            string result = repair && recharge ? $"{repairs} · {charges}" : repair ? repairs : charges;
            Feedback = result + status;
        }

        private static IEnumerable<GameItem> MaintenanceScope(IEnumerable<GameItem> stock, string itemId) =>
            itemId == null ? stock : stock.Where(item => item.identifier == itemId);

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
