using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private enum CatalogGroup { All, Ammo, Guns, Printing, Recycling, Posters }
        private static readonly int CatalogGroupCount = Enum.GetValues(typeof(CatalogGroup)).Length;
        private CatalogGroup catalogGroup;
        private bool showWorkshop;
        private bool fullPacks;

        // These groups narrow the live catalog. They never register or unhide items.
        private static CatalogGroup WorkshopGroup(string id)
        {
            if (id.StartsWith("poster_", StringComparison.Ordinal))
                return CatalogGroup.Posters;
            if (id.StartsWith("printer_", StringComparison.Ordinal) || id == "programmable_printer_chip" ||
                id.Contains("_module_") || id.StartsWith("module_", StringComparison.Ordinal) ||
                id == "blank_module" || id == "printer" || id == "filament_spool")
                return CatalogGroup.Printing;
            if (id.StartsWith("projectile_", StringComparison.Ordinal) || id.StartsWith("casing_box_", StringComparison.Ordinal) ||
                id.StartsWith("used_casing_", StringComparison.Ordinal) || id.Contains("_ammo"))
                return CatalogGroup.Ammo;
            if (id.StartsWith("ruined_machine_", StringComparison.Ordinal) || id.StartsWith("rm_", StringComparison.Ordinal))
                return CatalogGroup.Recycling;

            switch (id)
            {
                case "ammo_press": case "ammo_box": case "gun_powder": case "primer": case "pipette":
                case "med_bottle_sulfur": case "med_bottle_saltpeter": case "lou_etched_round":
                    return CatalogGroup.Ammo;
                case "chem_module": case "system_uncapped_neural_core": case "system_capped_neural_core":
                    return CatalogGroup.Printing;
                case "rds": case "rds_makeshift": case "silencer": case "silencer2": case "silencer_makeshift":
                case "barrel": case "compensator": case "mag_10mm": case "mag_10mm_high": case "mag_10mm_ext":
                case "laser": case "laser2": case "laser_toy": case "bipod": case "gl": case "grip":
                case "stock": case "short_stock": case "internal_springs": case "printed_gun":
                case "handmade_pistol": case "heavy_handmade_pistol": case "glock_receiver": case "smg":
                case "shotgun": case "revolver": case "stun_gun": case "tazer":
                case "handmade_pistol_frame": case "heavy_handmade_pistol_frame":
                case "stinger_smg": case "decker_smg": case "stinger_smg_frame": case "decker_smg_frame":
                case "double_barrel_shotgun": case "double_barrel_stock": case "double_barrel_pistol_grip":
                case "scope_compact": case "scope_variable": case "sight_ar_reflex": case "grip_express":
                case "mag_10mm_smg": case "mag_10mm_smg_high": case "mag_10mm_smg_box":
                case "mag_22": case "mag_22_high": case "mag_22_ext": case "gun_part": case "storage_bay_gun":
                case "internal_springs_improved": case "trigger_group": case "match_barrel": case "ammo_display":
                case "pistol_switch": case "grip_gel": case "precision_tool": case "precision_tool_adv":
                    return CatalogGroup.Guns;
                case "recycler": case "deconstructor": case "glass_cullet": case "glass_shard_shiv":
                case "scrap_compactor": case "parts_organizer": case "wire_spooler": case "wire":
                case "repackager": case "hacked_blank_keycard": case "gutterflow_press": case "gutterflow_pellet":
                case "sign_ruined_machine": case "sign_out_of_stock": case "water_purifier":
                case "scrap_metal": case "common_electronic": case "junk":
                case "nuts_metal": case "welder": case "wire_cutter": case "screwdriver":
                    return CatalogGroup.Recycling;
                default:
                    return IsMaterialPack(id) ? CatalogGroup.Recycling : CatalogGroup.All;
            }
        }

        private static bool IsMaterialPack(string id) =>
            id == MaterialCompactorHelper.COMPACTED_SCRAP_METAL_ID || id == MaterialCompactorHelper.ELECTRONIC_TRAY_ID ||
            id == MaterialCompactorHelper.WIRE_SPOOL_ID || id == MaterialCompactorHelper.COMPACTED_JUNK_ID ||
            id == MaterialCompactorHelper.SCREW_BOX_ID || id == MaterialCompactorHelper.FILAMENT_SPOOL_ID;

        private void DrawCatalogGroup()
        {
            string label = catalogGroup switch
            {
                CatalogGroup.Ammo => Text("Munition", "Ammo crafting"),
                CatalogGroup.Guns => Text("Waffen und Mods", "Guns and mods"),
                CatalogGroup.Printing => Text("3D-Druck und Module", "3D printing and modules"),
                CatalogGroup.Recycling => Text("Recycling und Werkzeuge", "Recycling and tools"),
                CatalogGroup.Posters => Text("Ladenposter", "Shop posters"),
                _ => Text("Alle Gegenstände", "All items")
            };
            GUILayout.BeginHorizontal();
            bool previous = GUILayout.Button("<", GUILayout.Width(34));
            bool reset = GUILayout.Button(Hint(label, "Alle Kategorien anzeigen.", "Show all categories."));
            bool next = GUILayout.Button(">", GUILayout.Width(34));
            GUILayout.EndHorizontal();
            if (!previous && !next && !reset)
                return;
            int count = CatalogGroupCount;
            catalogGroup = reset ? CatalogGroup.All : (CatalogGroup)(((int)catalogGroup + (next ? 1 : -1) + count) % count);
            FilterItems();
            GUIUtility.ExitGUI();
        }

        private void DrawWorkshop(GameGridInventory inventory, string id, bool available)
        {
            bool open = GUILayout.Toggle(showWorkshop, Text("Junker-Werkstatt", "Junker workshop"));
            if (open != showWorkshop)
            {
                showWorkshop = open;
                GUIUtility.ExitGUI();
            }
            if (!open)
                return;

            if (EnabledButton(Text("Munitionskomponenten auffüllen", "Refill ammo components"), available))
                RunWorkshop(inventory, id, RefillComponent);
            if (EnabledButton(Text("Modulprogrammierer +1 Ladung", "Add one charge per module programmer"), available))
                RunWorkshop(inventory, id, ChargeProgrammer);
            if (EnabledButton(Hint(Text("Munitionspressen maximieren", "Max out ammo presses"),
                "Setzt Tempo und Effizienz aller gewählten Pressen ohne Materialverbrauch auf das Maximum.",
                "Maximize speed and efficiency on all presses in scope without consuming materials."), available, GUI.skin.button))
                RunWorkshop(inventory, id, MaximizePress);
        }

        private void RunWorkshop(GameGridInventory inventory, string id, Func<GameItem, bool> apply)
        {
            int changed = 0;
            try
            {
                foreach (GameItem item in MaintenanceScope(ReadOwnedStock(inventory), id).ToList())
                    if (apply(item))
                        changed++;
                Feedback = Text($"Werkstatt · {Number(changed)} geändert", $"Workshop · {Number(changed)} updated");
            }
            catch (Exception error) when (!IsGameApiError(error))
            {
                Debug.LogException(error);
                Feedback = Text($"Werkstatt abgebrochen nach {Number(changed)} Änderungen. Siehe Spielprotokoll.",
                    $"Workshop stopped after {Number(changed)} changes. See the game log.");
            }
            InvalidateStockSnapshots(id);
            GUIUtility.ExitGUI();
        }

        private static bool IsRefillableComponent(GameItem item) =>
            item.IsTag(AmmoPressHelper.COMPONENT_TAG) && !AmmoPressHelper.IsSingleComponent(item) &&
            item.IsTag(UseCountHelper.USE_COUNT_ITEM_TAG);

        private static bool RefillComponent(GameItem item)
        {
            if (!IsRefillableComponent(item))
                return false;
            int capacity = item.ReadTagInt(UseCountHelper.MAX_USE_COUNT_INT);
            if (capacity <= 0 || AmmoPressHelper.GetUsesLeft(item) >= capacity)
                return false;
            UseCountHelper.SetCurrentUseCount(item, capacity);
            AmmoPressHelper.RefreshComponentValue(item);
            return true;
        }

        private static bool ChargeProgrammer(GameItem item)
        {
            if (!ModuleProgrammerHelper.IsProgrammer(item))
                return false;
            int energy = ModuleProgrammerHelper.GetEnergy(item);
            int limit = ModuleProgrammerHelper.IsHypertech(item) ? int.MaxValue : ModuleProgrammerHelper.MAX_ENERGY;
            if (energy >= limit)
                return false;
            int next = energy + Math.Min(limit - energy, ModuleProgrammerHelper.REWRITE_COST);
            item.ModifyTag(ModuleProgrammerHelper.CHARGE_INT, tag => tag.SetInt(next));
            return true;
        }

        private static bool MaximizePress(GameItem item)
        {
            if (!AmmoPressHelper.IsPress(item) ||
                (!AmmoPressHelper.CanUpgradeSpeed(item) && !AmmoPressHelper.CanUpgradeEfficiency(item)))
                return false;
            item.ModifyTag(AmmoPressHelper.SPEED_UPGRADE_COUNT_INT, tag => tag.SetInt(AmmoPressHelper.MAX_SPEED_UPGRADES));
            item.ModifyTag(AmmoPressHelper.POWER_UPGRADE_COUNT_INT, tag => tag.SetInt(AmmoPressHelper.MAX_POWER_UPGRADES));
            AmmoPressHelper.ApplyUpgrades(item);
            item.Validate();
            return true;
        }

        internal static void AddWorkshopDetails(List<string> details, GameItem item)
        {
            if (AmmoPressHelper.IsPress(item))
            {
                string speed = $"{AmmoPressHelper.GetSpeedUpgrades(item)}/{AmmoPressHelper.MAX_SPEED_UPGRADES}";
                string efficiency = $"{AmmoPressHelper.GetPowerUpgrades(item)}/{AmmoPressHelper.MAX_POWER_UPGRADES}";
                details.Add(Text($"Tempo · {speed} · Effizienz · {efficiency}", $"Speed · {speed} · Efficiency · {efficiency}"));
            }
            else if (AmmoPressHelper.IsPrinterChip(item))
            {
                int units = AmmoPressHelper.GetChipUnits(item);
                details.Add(Text($"Druckmenge ohne Boni · {units}", $"Base print quantity · {units}"));
            }
            else if (item.IsTag(RuinedMachineHelper.RUINED_MACHINE_POPULATED_TAG))
            {
                string value = Number(RuinedMachineHelper.GetLeftoverValue(item));
                details.Add(Text($"Restwert · {value} Credits", $"Remaining value · {value} credits"));
            }
            else if (IsRefillableComponent(item))
            {
                string uses = $"{AmmoPressHelper.GetUsesLeft(item)}/{item.ReadTagInt(UseCountHelper.MAX_USE_COUNT_INT)}";
                details.Add(Text($"Verwendungen · {uses}", $"Uses · {uses}"));
            }
            else if (ModuleProgrammerHelper.IsProgrammer(item))
            {
                string charges = Number(ModuleProgrammerHelper.GetCharges(item));
                details.Add(Text($"Moduländerungen · {charges}", $"Module rewrites · {charges}"));
            }
            else if (RecyclerHelper.IsRecycler(item))
            {
                int rate = RecyclerHelper.GetItemsPerNight(item);
                int yieldPercent = RecyclerHelper.GetYieldPercent(item);
                details.Add(Text($"{rate} Artikel/Nacht · {yieldPercent} % Ausbeute", $"{rate} items/night · {yieldPercent}% yield"));
            }
            else if (DeconstructorHelper.IsDeconstructor(item))
            {
                int rate = DeconstructorHelper.GetPartsPerNight(item);
                int yieldPercent = DeconstructorHelper.GetYieldPercent(item);
                details.Add(Text($"{rate} Teile/Nacht · {yieldPercent} % Ausbeute", $"{rate} parts/night · {yieldPercent}% yield"));
            }
            else if (item.IsTag(MaterialCompactorHelper.COMPACTED_TAG))
            {
                int units = MaterialCompactorHelper.GetCount(item);
                details.Add(Text($"Materialeinheiten · {units}", $"Material units · {units}"));
            }
        }
    }
}
