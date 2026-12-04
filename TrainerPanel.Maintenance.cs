using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private bool showMaintenanceOptions;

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

                    message = Text("Verletzungen behandelt.", "Wounds treated.");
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

            if (GUILayout.Button(Hint(Text("Ladeninventar warten", "Service shop inventory"),
                "Repariert eigene Ware und lädt wiederaufladbare Energiequellen im Laden auf.",
                "Repair owned items and recharge rechargeable power sources in the shop."), theme.Primary))
                MaintainStock(inventory, repair: true, recharge: true);

            bool showOptions = GUILayout.Toggle(showMaintenanceOptions, Text("Reparatur und Aufladen einzeln wählen", "Show separate repair and recharge buttons"));
            if (showOptions != showMaintenanceOptions)
            {
                showMaintenanceOptions = showOptions;
                GUIUtility.ExitGUI();
            }
            if (showMaintenanceOptions)
            {
                if (GUILayout.Button(Text("Haltbarkeit wiederherstellen", "Restore durability")))
                    MaintainStock(inventory, repair: true, recharge: false);
                if (GUILayout.Button(Text("Energiequellen aufladen", "Recharge power sources")))
                    MaintainStock(inventory, repair: false, recharge: true);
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

        private void MaintainStock(GameGridInventory inventory, bool repair, bool recharge)
        {
            int repaired = 0;
            int recharged = 0;
            string status = "";
            try
            {
                foreach (GameItem item in GraphUtils.FindAllChildrenType<GameItem>(inventory, GeneralHelper.IsItemOwned))
                {
                    if (item == null)
                        continue;
                    if (repair && RepairStockItem(item))
                        repaired++;
                    if (recharge && RechargeStockItem(item))
                        recharged++;
                }
            }
            catch (Exception failure) when (!IsGameApiError(failure))
            {
                Debug.LogException(failure);
                status = Text("\nWartung abgebrochen. Details im Spielprotokoll.", "\nMaintenance stopped. See the game log for details.");
            }

            string repairs = Text($"Repariert: {Number(repaired)}", $"Repaired: {Number(repaired)}");
            string charges = Text($"Aufgeladen: {Number(recharged)}", $"Recharged: {Number(recharged)}");
            string result = repair && recharge ? $"{repairs} · {charges}" : repair ? repairs : charges;
            message = result + status;
        }

        private static bool RepairStockItem(GameItem item)
        {
            if (!item.IsTag(DurabilityHelper.DURABILITY_TAG))
                return false;

            int maximum = DurabilityHelper.GetMaxDurability(item);
            if (maximum <= 0 || DurabilityHelper.GetRealDurability(item) >= maximum)
                return false;

            DurabilityHelper.SetCurrentDurability(item, maximum);
            return true;
        }

        private static bool RechargeStockItem(GameItem item)
        {
            if (!item.IsTag(PowerHelper.POWER_SOURCE_ITEM_TAG) || PowerHelper.IsDisposablePowerSource(item))
                return false;

            int maximum = item.GetTagReadonly(PowerHelper.POWER_SOURCE_ITEM_MAX_ENERGY).GetInt();
            if (maximum <= 0 || PowerHelper.IsPowerSourceFull(item))
                return false;

            PowerHelper.SetPowerSourceAt(item, maximum);
            return true;
        }
    }
}
