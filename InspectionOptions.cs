using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static ProbablyStolenTrainer.TrainerPanel;

namespace ProbablyStolenTrainer
{
    internal sealed class InspectionOptions
    {
        private readonly ConfigEntry<bool> wantedCustomers;
        private readonly ConfigEntry<bool> augmentedCustomers;
        private readonly ConfigEntry<bool> authenticity;
        private readonly ConfigEntry<bool> quality;
        private readonly ConfigEntry<bool> itemIdentity;
        private readonly ConfigEntry<bool> lotteryDetails;
        private bool customerUnavailable;
        private bool tooltipHooked;
        private bool tooltipUnavailable;
        private bool lotteryDetailsUnavailable;
        internal bool ShowTradeOptions { get; set; }

        internal InspectionOptions(ModConfig config)
        {
            wantedCustomers = Define(config, "show_wanted_customers", "Gesuchte Personen erkennen", "Identify wanted customers");
            augmentedCustomers = Define(config, "show_augmented_customers", "Augmentierte Kunden erkennen", "Identify augmented customers");
            authenticity = Define(config, "show_authenticity", "Fälschungen, Diebesgut und Schmuggelware erkennen", "Identify fakes, stolen goods, and contraband");
            quality = Define(config, "show_quality", "Wahre Qualität und Gutachterwert anzeigen", "Show true quality and appraisal value");
            itemIdentity = Define(config, "show_item_identity", "Item-ID und Stapelmenge anzeigen", "Show item ID and stack size");
            lotteryDetails = Define(config, "show_lottery_details", "Lotteriedetails anzeigen", "Show lottery details");
        }

        private static ConfigEntry<bool> Define(ModConfig config, string key, string de, string en) =>
            config.Define(key, false, "Inspection", () => Text(de, en));

        internal void DrawOptions(GUIStyle card, GUIStyle heading)
        {
            GUILayout.BeginVertical(card);
            GUILayout.Label(Text("Schnelleinstellungen", "Quick settings"), heading);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Text("Alle Anzeigen an", "Show all overlays")))
                SetOverlays(true);
            if (GUILayout.Button(Text("Alle Anzeigen aus", "Hide all overlays")))
                SetOverlays(false);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(card);
            GUILayout.Label(Text("Aktueller Kunde", "Current customer"), heading);
            if (customerUnavailable)
                DrawUnavailable();
            else
            {
                DrawToggle(wantedCustomers, "Meldet, ob der aktuelle Kunde gesucht wird.", "Show whether the current customer is wanted.");
                DrawToggle(augmentedCustomers, "Zeigt die Augmentierungsstufe des Kunden.", "Show the customer's augmentation tier.");
            }
            GUILayout.EndVertical();
            GUILayout.BeginVertical(card);
            GUILayout.Label(Text("Im Infofenster der Ware", "In item tooltips"), heading);
            if (tooltipUnavailable)
                DrawUnavailable();
            else
            {
                DrawToggle(authenticity, "Markiert unterstützte Fälschungen, Repliken, Diebesgut und Schmuggelware im Tooltip.",
                    "Flag supported counterfeits, replicas, stolen goods, and contraband in item tooltips.");
                DrawToggle(quality, "Zeigt je nach Gegenstand wahre Qualität, Haltbarkeit, Reinheit oder Gutachterwert.",
                    "Show true quality, durability, purity, or appraisal value where available.");
                DrawToggle(itemIdentity, "Zeigt Katalog-ID, Stapelmenge und Werkstattwerte wie Ladungen und Maschinenausbeute.",
                    "Show the catalog ID, stack size and workshop details such as charges and machine yield.");
                if (lotteryDetailsUnavailable)
                    GUILayout.Label(Text("Lotterie-Tooltips sind mit dieser Spielversion nicht kompatibel.",
                        "Lottery tooltips are incompatible with this game version."));
                else
                    DrawToggle(lotteryDetails, "Zeigt für Lose gespeichertes Glück, Treffer und einlösbare Gewinne.",
                        "Show stored luck, matching numbers, and claimable prizes for lottery tickets.");
            }
            GUILayout.EndVertical();
            GUILayout.BeginVertical(card);
            GUILayout.Label(Text("Beim Handeln", "When trading"), heading);
            if (TradeWarnings.ApiUnavailable || (!TradeWarnings.SingleAvailable && !TradeWarnings.BulkAvailable))
                DrawUnavailable();
            else
            {
                if (!TradeWarnings.SingleAvailable)
                    GUILayout.Label(Text("Warnungen sind nur für Sammelverkäufe verfügbar.",
                        "Warnings are available for bulk sales only."));
                if (!TradeWarnings.BulkAvailable)
                    GUILayout.Label(Text("Für Sammelverkäufe sind keine Warnungen verfügbar.",
                        "Warnings are unavailable for bulk sales."));
                DrawToggle(TradeWarnings.Option, "Fragt vor dem Abschluss eines riskanten Handels nach.",
                    "Ask for confirmation before completing a risky trade.");
                bool showOptions = GUILayout.Toggle(ShowTradeOptions,
                    Text("Käufe und Verkäufe getrennt einstellen", "Set purchase and sale warnings separately"));
                if (showOptions != ShowTradeOptions)
                {
                    ShowTradeOptions = showOptions;
                    GUIUtility.ExitGUI();
                }
                if (ShowTradeOptions)
                {
                    bool enabled = GUI.enabled;
                    GUI.enabled = enabled && TradeWarnings.Option.Value;
                    try
                    {
                        if (TradeWarnings.SingleAvailable)
                            DrawToggle(TradeWarnings.Purchases, "Warnt bei riskanten Einkäufen.", "Warn on risky purchases.");
                        DrawToggle(TradeWarnings.Sales, "Warnt bei unterstützten riskanten Verkäufen.", "Warn on supported risky sales.");
                    }
                    finally
                    {
                        GUI.enabled = enabled;
                    }
                }
            }
            GUILayout.EndVertical();
        }

        private void SetOverlays(bool value)
        {
            if (!customerUnavailable)
            {
                SetOption(wantedCustomers, value);
                SetOption(augmentedCustomers, value);
            }
            if (!tooltipUnavailable)
            {
                SetOption(authenticity, value);
                SetOption(quality, value);
                SetOption(itemIdentity, value);
                if (!lotteryDetailsUnavailable)
                    SetOption(lotteryDetails, value);
            }
        }

        private static void DrawUnavailable() =>
            GUILayout.Label(Text("Spiel-API nicht kompatibel. Details im Spielprotokoll.", "Incompatible game API. See the game log."));

        private static void DrawToggle(ConfigEntry<bool> option, string de, string en)
            => SetOption(option, GUILayout.Toggle(option.Value, Hint(option.Label(), de, en)));

        private static void SetOption(ConfigEntry<bool> option, bool value)
        {
            if (value != option.Value)
                option.Set(value);
        }

        internal void DrawCustomer(PlayerStore store)
        {
            if (customerUnavailable || (!wantedCustomers.Value && !augmentedCustomers.Value))
                return;

            try
            {
                DrawCustomerDetails(store);
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                customerUnavailable = true;
                Debug.LogWarning($"Probably Stolen Trainer: customer inspection disabled. {error}");
                GUIUtility.ExitGUI();
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawCustomerDetails(PlayerStore store)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            StoreClient client = store.currentClientInstance?.GetClientBlueprint();
            if (client == null)
                return;

            var lines = new List<string> { Text("Kunde", "Customer") };
            if (!string.IsNullOrWhiteSpace(client.displayName))
                lines[0] = client.displayName;

            if (wantedCustomers.Value)
                lines.Add(client.isWanted ? Text("Gesucht", "Wanted") : Text("Kein Fahndungseintrag", "No warrant"));

            if (augmentedCustomers.Value)
            {
                lines.Add(client.isAug
                    ? Text($"Augmentiert · Stufe {Number(client.augTier)}", $"Augmented · Tier {Number(client.augTier)}")
                    : Text("Keine Augmentierung", "No augmentation"));
            }

            var bounds = new Rect(Math.Max(4, Screen.width - 280), 38, 264, 14 + lines.Count * 17);
            GUI.Box(bounds, string.Join("\n", lines));
        }

        internal void SetTooltipHook(bool subscribe)
        {
            if (subscribe == tooltipHooked || (subscribe && tooltipUnavailable))
                return;

            try
            {
                UpdateTooltipHook(subscribe);
                tooltipHooked = subscribe;
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                tooltipUnavailable = true;
                Debug.LogWarning($"Probably Stolen Trainer: item tooltip hook unavailable. {error}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void UpdateTooltipHook(bool subscribe)
        {
            if (subscribe)
                ModHook.OnCreateTooltipLate += AppendItemDetails;
            else
                ModHook.OnCreateTooltipLate -= AppendItemDetails;
        }

        private void AppendItemDetails(RichTextBuilder builder, GameItem item)
        {
            if (tooltipUnavailable || builder == null || item == null ||
                (!authenticity.Value && !quality.Value && !itemIdentity.Value &&
                    (lotteryDetailsUnavailable || !lotteryDetails.Value)))
                return;

            try
            {
                AppendTooltipDetails(builder, item);
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                tooltipUnavailable = true;
                Debug.LogWarning($"Probably Stolen Trainer: tooltip inspection disabled. {error}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void AppendTooltipDetails(RichTextBuilder builder, GameItem item)
        {
            List<string> details = BuildItemDetails(item, authenticity.Value, quality.Value, itemIdentity.Value);
            if (!lotteryDetailsUnavailable && lotteryDetails.Value)
            {
                int baseCount = details.Count;
                try
                {
                    GamblingTools.AddLotteryDetails(details, item);
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    details.RemoveRange(baseCount, details.Count - baseCount);
                    lotteryDetailsUnavailable = true;
                    Debug.LogWarning($"Probably Stolen Trainer: lottery tooltip details disabled. {error}");
                }
            }
            if (details.Count == 0)
                return;

            builder.AddLine(Text("Trainer-Analyse", "Trainer inspection"), bold: true);
            foreach (string detail in details)
                builder.AddLine(detail);
        }

        internal static List<string> BuildItemDetails(GameItem item, bool showAuthenticity, bool showQuality, bool showIdentity)
        {
            var details = new List<string>();
            if (showAuthenticity)
                AddAuthenticity(details, ReadAuthenticity(item));
            if (showQuality)
                AddQuality(details, item);
            if (showIdentity)
            {
                if (!string.IsNullOrEmpty(item.identifier))
                    details.Add(Text($"Item-ID · {item.identifier}", $"Item ID · {item.identifier}"));
                if (item.unitCount > 0)
                    details.Add(Text($"Stapelmenge · {Number(item.unitCount)}", $"Stack size · {Number(item.unitCount)}"));
                AddWorkshopDetails(details, item);
            }
            return details;
        }

        internal static ItemAuthenticity ReadAuthenticity(GameItem item)
        {
            bool counterfeit = item.IsTag(WineHelper.WINE_COUNTERFEIT_TAG) || RibwichHelper.IsCounterfeit(item);
            bool genuine = false;
            bool replica = false;
            bool durabilityMisrepresented = false;
            if (item.itemFeatures != null)
            {
                foreach (ItemFeature feature in item.itemFeatures)
                {
                    if (HasMisrepresentedDurability(feature))
                        durabilityMisrepresented = true;

                    string id = feature?.realCondition?.identifier;
                    switch (id)
                    {
                        case "counterfeitCigarette":
                        case "counterfeitStamp":
                        case "counterfeitInjector":
                            counterfeit = true;
                            break;
                        case "genuineCigarette":
                        case "genuineStamp":
                        case "genuineInjector":
                        case "expiredInjector":
                            genuine = true;
                            break;
                        case "replica":
                            replica = true;
                            break;
                    }
                }
            }

            ItemAuthenticity result = ItemAuthenticity.None;
            if (counterfeit)
                result = ItemAuthenticity.Counterfeit;
            else if (replica)
                result = ItemAuthenticity.Replica;
            else if (genuine)
                result = ItemAuthenticity.Genuine;
            if (StolenHelper.IsStolenItem(item))
                result |= ItemAuthenticity.Stolen;
            if (ContrabandHelper.IsContraband(item))
                result |= ItemAuthenticity.Contraband;
            if (durabilityMisrepresented)
                result |= ItemAuthenticity.MisrepresentedDurability;
            return result;
        }

        private static bool HasMisrepresentedDurability(ItemFeature feature)
        {
            if (feature?.identifier != DurabilityHelper.DURABILITY_TAG)
                return false;

            if (feature.useCondition &&
                (feature.realCondition?.identifier == null || feature.fakeCondition?.identifier == null))
                return false;

            return !feature.IsFeatureMatch();
        }

        internal static void AddAuthenticity(List<string> details, ItemAuthenticity authenticity)
        {
            if ((authenticity & ItemAuthenticity.Counterfeit) != 0)
                details.Add(Text("Echtheit · Fälschung", "Authenticity · Counterfeit"));
            else if ((authenticity & ItemAuthenticity.Replica) != 0)
                details.Add(Text("Echtheit · Replik", "Authenticity · Replica"));
            else if ((authenticity & ItemAuthenticity.Genuine) != 0)
                details.Add(Text("Echtheit · Echt", "Authenticity · Genuine"));

            if ((authenticity & ItemAuthenticity.Stolen) != 0)
                details.Add(Text("Diebesgut", "Stolen goods"));
            if ((authenticity & ItemAuthenticity.Contraband) != 0)
                details.Add(Text("Schmuggelware", "Contraband"));

            if ((authenticity & ItemAuthenticity.MisrepresentedDurability) != 0)
                details.Add(Text("Haltbarkeitsangabe verfälscht", "Misrepresented durability"));
        }

        private static void AddQuality(List<string> details, GameItem item)
        {
            if (item.itemFeatures != null)
            {
                foreach (ItemFeature feature in item.itemFeatures)
                {
                    ItemCondition condition = feature?.realCondition;
                    if (condition == null || string.IsNullOrWhiteSpace(condition.display))
                        continue;

                    string label = QualityLabel(condition.category, condition.identifier);
                    if (label != null)
                        details.Add($"{label} · {condition.display}");
                }
            }

            if (item.IsTag(DurabilityHelper.DURABILITY_TAG))
            {
                int maximum = DurabilityHelper.GetMaxDurability(item);
                if (maximum > 0)
                {
                    string durability = $"{Number(DurabilityHelper.GetRealDurability(item))}/{Number(maximum)}";
                    details.Add(Text($"Echte Haltbarkeit · {durability}", $"True durability · {durability}"));
                }
            }

            if (item.IsTag(AppraisalHelper.APPRAISAL_ITEM) && PlayerStore.HasInstance)
            {
                int value = AppraisalHelper.GetCorrectBaseValue(item);
                if (value > 0)
                    details.Add(Text($"Gutachterwert · {Number(value)} Credits", $"Appraisal value · {Number(value)} credits"));
            }
        }

        private static string QualityLabel(string category, string id)
        {
            switch (category)
            {
                case ItemFeatureList.CATEGORY_INGOT_PURITY:
                case ItemFeatureList.CATEGORY_WATER_PURITY:
                case ItemFeatureList.CATEGORY_CHEMICAL_PURITY:
                    return Text("Echte Reinheit", "True purity");
                case ItemFeatureList.CATEGORY_WINE_QUALITY:
                    return Text("Echte Weinqualität", "True wine quality");
                case ItemFeatureList.CATEGORY_FRESHNESS:
                    return Text("Echte Frische", "True freshness");
                case ItemFeatureList.CATEGORY_EQUIPMENT_CONDITION:
                case ItemFeatureList.CATEGORY_OPEN_BOX:
                case ItemFeatureList.CATEGORY_RUSTED:
                case ItemFeatureList.CATEGORY_DENTED:
                case ItemFeatureList.CATEGORY_SHABBY:
                case ItemFeatureList.CATEGORY_SECOND_HAND:
                    return Text("Echter Zustand", "True condition");
                case ItemFeatureList.CATEGORY_EXPIRED:
                case ItemFeatureList.CATEGORY_GENUINE_INJECTOR when id == "expiredInjector":
                    return Text("Haltbarkeitsstatus", "Expiry status");
                default:
                    return null;
            }
        }
    }

    [Flags]
    internal enum ItemAuthenticity
    {
        None = 0,
        Counterfeit = 1,
        Replica = 2,
        Genuine = 4,
        Stolen = 8,
        Contraband = 16,
        MisrepresentedDurability = 32
    }
}
