using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int PageSize = 5;
        private const int MaximumQuantity = 50;
        private const int RecentAdditionLimit = 5;
        private const string ItemSearchField = "ProbablyStolenTrainer.ItemSearch";
        private static readonly string[] QuantityPresets = { "1", "5", "10", "25", "50" };
        private static ConfigEntry<string> savedFavorites;
        private static HashSet<string> favorites;
        private static ConfigEntry<string> savedItemQuantities;
        private static Dictionary<string, int> itemQuantities;

        private List<ItemCatalogEntry> catalog;
        private Locale catalogLocale;
        private List<ItemCatalogEntry> matches;
        private ItemCatalogEntry selectedItem;
        private string search = "";
        private string quantity = "1";
        private int page;
        private string catalogItemToOpen;
        private bool favoritesOnly;
        private readonly List<(string Id, int Count)> recentAdditions = new List<(string Id, int Count)>(RecentAdditionLimit);
        private bool showRecentAdditions;
        private GameGridInventory stockInventory;
        private string stockItemId;
        private long stockCount;
        private float refreshStockAfter;

        internal static void ConfigureFavorites(ModConfig config)
        {
            savedFavorites = config.Define("favorite_items", "", "Items", () => Text("Gespeicherte Favoriten", "Saved favorites"));
            favorites = new HashSet<string>((savedFavorites.Value ?? "").Split(new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            savedItemQuantities = config.Define("item_quantities", "", "Items",
                () => Text("Gespeicherte Gegenstandsmengen", "Saved item quantities"));
            itemQuantities = ReadItemQuantities(savedItemQuantities.Value);
        }

        private void ResetItems()
        {
            catalog = null;
            catalogLocale = null;
            matches = null;
            selectedItem = null;
            search = "";
            quantity = "1";
            page = 0;
            catalogItemToOpen = null;
            catalogGroup = CatalogGroup.All;
            favoritesOnly = false;
            ResetCatalogStock();
            recentAdditions.Clear();
            showRecentAdditions = false;
            showFavoriteRestock = false;
            restockPlan = null;
            restockInventory = null;
            restockPage = 0;
            itemPreviews.Clear();
            stockInventory = null;
            stockItemId = null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawItems()
        {
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(IsGerman ? "de" : "en")
                ?? LocalizationSettings.SelectedLocale;
            if (catalog == null || (Event.current.type == EventType.Layout && catalogLocale != locale))
                LoadCatalog(locale);
            if (catalogItemToOpen != null && Event.current.type == EventType.Layout)
            {
                string id = catalogItemToOpen;
                catalogItemToOpen = null;
                if (!TryOpenCatalogItem(id))
                {
                    selectedItem = null;
                    Feedback = Text("Dieser Gegenstand ist im Spawner nicht verfügbar.", "This item is unavailable in the spawner.");
                }
            }

            if (stockOnly && Event.current.type == EventType.Layout)
                UpdateCatalogStock();
            DrawFavoriteRestock();
            float width = GetContentBounds(window.width, window.height).width;
            bool split = width >= 600;
            if (split)
                GUILayout.BeginHorizontal();

            float paneWidth = (width - PanelGap - 20) / 2;
            DrawItemCatalog(split ? GUILayout.Width(paneWidth) : GUILayout.ExpandWidth(true));
            if (split)
                GUILayout.Space(PanelGap);
            DrawItemActions(split ? GUILayout.Width(paneWidth) : GUILayout.ExpandWidth(true));

            if (split)
                GUILayout.EndHorizontal();
        }

        private void DrawItemCatalog(GUILayoutOption width)
        {
            GUILayout.BeginVertical(theme.Section, width);
            GUILayout.Label(Text("Katalog", "Catalog"), theme.Title);
            GUILayout.Space(SectionGap);
            DrawCatalogGroup();
            GUILayout.Label(Text("Nach Name oder ID suchen", "Search by name or ID"));
            GUILayout.BeginHorizontal();
            Event current = Event.current;
            bool submit = current.type == EventType.KeyDown &&
                (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter) &&
                GUI.GetNameOfFocusedControl() == ItemSearchField;
            if (submit)
                current.Use();
            GUI.SetNextControlName(ItemSearchField);
            string nextSearch = GUILayout.TextField(search);
            bool clear = EnabledButton(Hint("×", "Suchtext löschen.", "Clear the search."), search.Length > 0,
                GUI.skin.button, GUILayout.Width(40));
            GUILayout.EndHorizontal();
            bool nextFavoritesOnly = GUILayout.Toggle(favoritesOnly, Hint(Text("Nur Favoriten", "Favorites only"),
                "Zeigt nur deine gespeicherten Favoriten an.", "Show only your saved favorites."));
            if (clear)
                nextSearch = "";
            if (nextSearch != search || nextFavoritesOnly != favoritesOnly)
            {
                search = nextSearch;
                favoritesOnly = nextFavoritesOnly;
                FilterItems();
                GUIUtility.ExitGUI();
            }

            DrawCatalogStockOptions();
            if (recentAdditions.Count > 0)
                DrawRecentAdditions();

            int first = page * PageSize;
            int last = Math.Min(first + PageSize, matches.Count);
            if (submit && first < last)
                SelectItem(matches[first]);

            GUILayout.Space(SectionGap);
            for (int index = first; index < last; index++)
            {
                ItemCatalogEntry entry = matches[index];
                string label = stockOnly ? $"{Number(catalogStock[entry.Id])} × {entry.Name}" : entry.Name;
                string tooltip = stockOnly ? $"{entry.Name}\n{entry.Id}" : entry.Id;
                if (GUILayout.Button(new GUIContent(label, tooltip),
                    entry == selectedItem ? theme.SelectedNavigation : theme.Navigation))
                    SelectItem(entry);
            }

            if (matches.Count == 0)
                GUILayout.Label(Text("Keine Treffer", "No results"));

            GUILayout.Space(SectionGap);
            GUILayout.BeginHorizontal();
            bool previousPage = EnabledButton(Text("Zurück", "Previous"), page > 0, 88);
            GUILayout.FlexibleSpace();
            if (matches.Count > 0)
                GUILayout.Label($"{Number(first + 1)}–{Number(last)} / {Number(matches.Count)}");
            GUILayout.FlexibleSpace();
            bool nextPage = EnabledButton(Text("Weiter", "Next"), last < matches.Count, 82);
            GUILayout.EndHorizontal();
            if (previousPage || nextPage)
            {
                page += nextPage ? 1 : -1;
                GUIUtility.ExitGUI();
            }
            GUILayout.EndVertical();
        }

        private void SelectItem(ItemCatalogEntry item)
        {
            if (selectedItem?.Id != item.Id)
                SetItemSelection(item);
            Feedback = "";
            GUI.FocusControl("");
            GUIUtility.ExitGUI();
        }

        private void SetItemSelection(ItemCatalogEntry item, int? amount = null)
        {
            selectedItem = item;
            fullPacks = false;
            int requested = amount ?? (itemQuantities.TryGetValue(item.Id, out int savedQuantity) ? savedQuantity : 1);
            quantity = requested.ToString(CultureInfo.InvariantCulture);
        }

        private void DrawItemActions(GUILayoutOption width)
        {
            GUILayout.BeginVertical(theme.Section, width);
            if (selectedItem == null)
            {
                GUILayout.Label(Text("Gegenstand auswählen", "Select an item"), theme.ItemTitle);
                GUILayout.Label(Text("Wähle einen Treffer aus dem Katalog.", "Pick a result from the catalog."));
                GUILayout.EndVertical();
                return;
            }

            GUILayout.Label(selectedItem.Name, theme.ItemTitle);
            GUILayout.Label(selectedItem.Id);
            DrawItemPreview(selectedItem.Id);
            if (GUILayout.Button(Hint(Text("Item-ID kopieren", "Copy item ID"),
                "Kopiert die interne Gegenstands-ID in die Zwischenablage.", "Copy the internal item ID to the clipboard.")))
            {
                GUIUtility.systemCopyBuffer = selectedItem.Id;
                Feedback = Text("Item-ID kopiert.", "Item ID copied.");
            }
            GUILayout.Space(SectionGap);
            bool saved = favorites.Contains(selectedItem.Id);
            string favoriteLabel = saved ? Text("Favorit entfernen", "Remove favorite") : Text("Als Favorit speichern", "Save favorite");
            if (GUILayout.Button(Hint(favoriteLabel, "Favoriten werden in der Mod-Konfiguration gespeichert.",
                "Favorites are saved in the mod configuration.")))
                ToggleFavorite(selectedItem.Id);

            GUILayout.Space(SectionGap);
            GUILayout.Label(Hint(Text("Menge (1–50)", "Quantity (1–50)"),
                "Die Menge ist beim Hinzufügen eine Stückzahl und beim Auffüllen der Zielbestand.",
                "Quantity is a number to add or the target stock when topping up."));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", GUILayout.Width(40)))
                AdjustQuantity(-1);
            quantity = GUILayout.TextField(quantity);
            if (GUILayout.Button("+", GUILayout.Width(40)))
                AdjustQuantity(1);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            foreach (string preset in QuantityPresets)
            {
                if (GUILayout.Button(preset))
                    quantity = preset;
            }
            GUILayout.EndHorizontal();

            bool valid = TryGetSpawnQuantity(quantity, out int requested);
            bool quantitySaved = itemQuantities.TryGetValue(selectedItem.Id, out int savedQuantity) && savedQuantity == requested;
            string saveQuantityLabel = quantitySaved ? Text("Gespeicherte Menge entfernen", "Forget saved quantity")
                : Text("Menge speichern", "Save quantity for this item");
            if (EnabledButton(Hint(saveQuantityLabel, "Der Spawner übernimmt die gespeicherte Menge bei der nächsten Auswahl.",
                "The next time you select this item, the spawner uses the saved quantity."), valid, GUI.skin.button))
                SaveItemQuantity(selectedItem.Id, quantitySaved ? (int?)null : requested);

            GameGridInventory inventory = GetShopInventory();
            if (inventory != null)
            {
                UpdateStockCount(inventory, selectedItem.Id);
                GUILayout.Space(SectionGap);
                GUILayout.Label(Text($"Im Ladenbestand · {Number(stockCount)}", $"In shop stock · {Number(stockCount)}"));
            }

            GUILayout.Space(SectionGap);
            if (IsMaterialPack(selectedItem.Id))
                fullPacks = GUILayout.Toggle(fullPacks, Text($"Volle Pakete (je {MaterialCompactorHelper.MAX_STACK})",
                    $"Full packs ({MaterialCompactorHelper.MAX_STACK} each)"));
            string addLabel = valid ? Text($"{Number(requested)} ins Inventar", $"Add {Number(requested)} to inventory")
                : Text("Ins Inventar", "Add to inventory");
            if (EnabledButton(Hint(addLabel, "Fügt bis zur gewählten Stückzahl hinzu, soweit Platz ist.",
                "Add up to the chosen quantity, space permitting."), valid && inventory != null, theme.Primary, GUILayout.Height(38)))
                SpawnItem(inventory, selectedItem, requested);

            string topUpLabel = valid ? Text($"Auf {Number(requested)} auffüllen", $"Top up to {Number(requested)}")
                : Text("Bestand auffüllen", "Top up stock");
            if (EnabledButton(Hint(topUpLabel, "Prüft den aktuellen Bestand und fügt nur fehlende Exemplare hinzu.",
                "Check the current stock and add only the missing units."),
                valid && inventory != null && stockCount < requested, GUI.skin.button))
                TopUpStock(inventory, selectedItem, requested);

            if (EnabledButton(Hint(Text("Bestand auf Risiken prüfen", "Inspect stock risks"),
                "Zählt auffällige Exemplare des ausgewählten Gegenstands im eigenen Ladenbestand.",
                "Count risky units of the selected item in your own shop stock."), inventory != null && stockCount > 0, GUI.skin.button))
                InspectStockRisks(inventory, selectedItem.Id);

            if (EnabledButton(Hint(Text("Wartung für diese Ware öffnen", "Open maintenance for this item"),
                "Öffnet die Wartung mit einem Filter für diese Item-ID.",
                "Open maintenance scoped to this item ID."), inventory != null && stockCount > 0, GUI.skin.button))
            {
                serviceSelectedItem = true;
                NavigateTo(PanelTab.Maintenance);
            }

            string availability = inventory == null ? Text("Ladeninventar nicht verfügbar.", "Shop inventory is unavailable.")
                : !valid ? Text("Gib eine ganze Zahl von 1 bis 50 ein.", "Enter a whole number from 1 to 50.") : "";
            GUILayout.Label(availability);
            GUILayout.EndVertical();
        }

        private void AdjustQuantity(int step)
        {
            int amount = TryGetSpawnQuantity(quantity, out int current) ? Math.Clamp(current + step, 1, MaximumQuantity) : 1;
            quantity = amount.ToString(CultureInfo.InvariantCulture);
        }

        private static bool TryGetSpawnQuantity(string input, out int amount) =>
            BalanceControl.TryParse(input, out amount) && amount >= 1 && amount <= MaximumQuantity;

        private static Dictionary<string, int> ReadItemQuantities(string saved)
        {
            var quantities = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string row in (saved ?? "").Split('\n'))
            {
                int separator = row.IndexOf('=');
                if (separator <= 0 || !TryGetSpawnQuantity(row.Substring(separator + 1), out int amount))
                    continue;

                quantities[Uri.UnescapeDataString(row.Substring(0, separator))] = amount;
            }
            return quantities;
        }

        private static string WriteItemQuantities(Dictionary<string, int> quantities) =>
            string.Join("\n", quantities.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => $"{Uri.EscapeDataString(entry.Key)}={entry.Value.ToString(CultureInfo.InvariantCulture)}"));

        private void SaveItemQuantity(string id, int? amount)
        {
            if (amount.HasValue)
                itemQuantities[id] = amount.Value;
            else
                itemQuantities.Remove(id);

            if (favorites.Contains(id))
                restockPlan = null;
            savedItemQuantities.Set(WriteItemQuantities(itemQuantities));
            Feedback = amount.HasValue
                ? Text($"Menge gespeichert · {Number(amount.Value)}", $"Quantity saved · {Number(amount.Value)}")
                : Text("Gespeicherte Menge entfernt.", "Saved quantity removed.");
        }

        private void LoadCatalog(Locale locale)
        {
            StringTable names = LocalizationSettings.StringDatabase.GetTable("Item", locale);
            StringComparer nameOrder = StringComparer.Create(locale?.Identifier.CultureInfo ?? CultureInfo.CurrentCulture, true);
            catalog = DirectoryMaster.GetIdentifierList<GameItem>(null)
                .Where(id => !string.IsNullOrEmpty(id) && !ItemSpawnerHiddenList.IsHidden(id))
                .Distinct(StringComparer.Ordinal)
                .Select(id =>
                {
                    string name = names?.GetEntry($"item_{id}_name")?.Value;
                    if (id == "poster_nutrifruit_new" && string.IsNullOrWhiteSpace(name))
                        name = Text("Nutrifrucht-Plakat (neu)", "Nutrifruit Poster (New)");
                    return new ItemCatalogEntry(id, name);
                })
                .OrderBy(entry => entry.Name, nameOrder)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();
            catalogLocale = locale;
            restockPlan = null;
            FilterItems();
        }

        private void FilterItems(bool clearFeedback = true)
        {
            string selectedId = selectedItem?.Id;
            string query = search.Trim();
            matches = ItemCatalogEntry.Search(catalog, query);
            if (catalogGroup != CatalogGroup.All)
                matches = matches.Where(entry => WorkshopGroup(entry.Id) == catalogGroup).ToList();
            if (favoritesOnly)
                matches = matches.Where(entry => favorites.Contains(entry.Id)).ToList();
            if (stockOnly)
                matches = FilterCatalogStock(matches, catalogStock, sortByStock);
            selectedItem = selectedId == null ? null : matches.FirstOrDefault(entry => entry.Id == selectedId);
            page = selectedItem == null ? 0 : matches.IndexOf(selectedItem) / PageSize;
            if (clearFeedback)
                Feedback = "";
        }

        private void DrawRecentAdditions()
        {
            GUILayout.BeginHorizontal();
            bool recallLatest = GUILayout.Button(Hint(Text("Letzten Eintrag öffnen", "Open last addition"),
                "Wählt den letzten Gegenstand und die tatsächlich hinzugefügte Menge aus.",
                "Select the last item and the quantity that was actually added."));
            if (recentAdditions.Count > 1 && GUILayout.Button(Hint(
                showRecentAdditions ? Text("Ausblenden", "Hide") : Text("Verlauf", "History"),
                "Zeigt bis zu fünf zuletzt hinzugefügte Gegenstände aus dieser Sitzung.",
                "Show up to five recently added items from this session."), GUILayout.Width(90)))
            {
                showRecentAdditions = !showRecentAdditions;
                GUIUtility.ExitGUI();
            }
            GUILayout.EndHorizontal();
            if (recallLatest)
                RecallAddition(recentAdditions[0]);
            if (!showRecentAdditions)
                return;

            foreach (var addition in recentAdditions)
            {
                string name = catalog.Find(entry => entry.Id == addition.Id)?.Name ?? addition.Id;
                if (GUILayout.Button(Hint($"{Number(addition.Count)} × {name}",
                    "Übernimmt Gegenstand und hinzugefügte Menge in den Spawner.",
                    "Load this item and the quantity added into the spawner."), theme.ToolResult))
                    RecallAddition(addition);
            }
        }

        private void RecallAddition((string Id, int Count) addition)
        {
            if (!TryOpenCatalogItem(addition.Id, addition.Count))
                Feedback = Text("Dieser Gegenstand ist nicht mehr verfügbar.", "This item is no longer available.");
            GUI.FocusControl("");
            GUIUtility.ExitGUI();
        }

        private void RecordAddition(string id, int count)
        {
            int previous = recentAdditions.FindIndex(entry => entry.Id == id);
            if (previous >= 0)
                recentAdditions.RemoveAt(previous);

            recentAdditions.Insert(0, (id, count));
            if (recentAdditions.Count > RecentAdditionLimit)
                recentAdditions.RemoveAt(RecentAdditionLimit);
        }

        private bool TryOpenCatalogItem(string id, int? amount = null)
        {
            ItemCatalogEntry entry = catalog.Find(candidate => candidate.Id == id);
            if (entry == null)
                return false;

            favoritesOnly = false;
            stockOnly = false;
            catalogGroup = CatalogGroup.All;
            search = entry.Id;
            SetItemSelection(entry, amount);
            FilterItems();
            return true;
        }

        private void ToggleFavorite(string id)
        {
            bool added = favorites.Add(id);
            if (!added)
                favorites.Remove(id);
            restockPlan = null;
            savedFavorites.Set(string.Join("\n", favorites.OrderBy(itemId => itemId, StringComparer.Ordinal)));

            if (favoritesOnly && !added)
            {
                FilterItems();
                GUIUtility.ExitGUI();
            }
        }

        private static GameGridInventory GetShopInventory()
        {
            EmporiumEntry emporium = EmporiumEntry.Instance;
            return emporium != null ? emporium.invElement : null;
        }

        private void UpdateStockCount(GameGridInventory inventory, string id)
        {
            float now = Time.realtimeSinceStartup;
            if (stockInventory == inventory && stockItemId == id &&
                (Event.current.type != EventType.Layout || now < refreshStockAfter))
                return;

            stockCount = ReadStockCount(inventory, id);
            stockInventory = inventory;
            stockItemId = id;
            refreshStockAfter = now + 0.5f;
        }

        private static IEnumerable<GameItem> ReadMatchingStock(GameGridInventory inventory, string id) =>
            ReadOwnedStock(inventory).Where(item => item.identifier == id);

        private static long ReadStockCount(GameGridInventory inventory, string id) =>
            ReadMatchingStock(inventory, id).Sum(item => (long)item.unitCount);

        private void InspectStockRisks(GameGridInventory inventory, string id)
        {
            try
            {
                StockRiskSummary risks = CountStockRisks(ReadMatchingStock(inventory, id));
                Feedback = risks.AffectedUnits == 0
                    ? Text("Keine unterstützten Risiken im Bestand gefunden.", "No supported risks found in stock.")
                    : risks.Describe();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                Debug.LogWarning($"Probably Stolen Trainer: stock inspection unavailable. {error}");
                Feedback = Text("Bestandsanalyse nicht verfügbar. Details im Spielprotokoll.",
                    "Stock inspection is unavailable. See the game log for details.");
            }
        }

        private static int MissingStock(int target, long current) => (int)Math.Max(0, target - current);

        private void TopUpStock(GameGridInventory inventory, ItemCatalogEntry selection, int target)
        {
            // Recheck the live inventory before placing items. The displayed count is cached.
            int needed = MissingStock(target, ReadStockCount(inventory, selection.Id));
            if (needed == 0)
            {
                stockItemId = null;
                Feedback = Text("Der gewünschte Bestand ist bereits erreicht.", "The shop already has the target quantity.");
                return;
            }

            SpawnItem(inventory, selection, needed);
        }

        private void SpawnItem(GameGridInventory inventory, ItemCatalogEntry selection, int requested)
        {
            string id = selection.Id;
            if (!DirectoryMaster.Has<GameItem>(id))
            {
                Feedback = Text("Der Gegenstand ist nicht mehr verfügbar.", "This item is no longer available.");
                return;
            }

            var result = PlaceStockItems(inventory, id, requested, fullPacks && IsMaterialPack(id));
            int added = result.Added;
            if (result.Failed)
            {
                Feedback = Text($"{Number(added)}/{Number(requested)} × {selection.Name} hinzugefügt. Details im Spielprotokoll.",
                    $"Added {Number(added)}/{Number(requested)} × {selection.Name}. See the game log for details.");
                return;
            }

            Feedback = added == requested
                ? Text($"{Number(added)} × {selection.Name} hinzugefügt.", $"Added {Number(added)} × {selection.Name}.")
                : Text($"{Number(added)}/{Number(requested)} × {selection.Name} hinzugefügt. Kein passender Platz.",
                    $"Added {Number(added)}/{Number(requested)} × {selection.Name}. No suitable space for more.");
        }

        private (int Added, bool Failed) PlaceStockItems(GameGridInventory inventory, string id, int requested, bool fillPacks = false)
        {
            int added = 0;
            try
            {
                while (added < requested)
                {
                    GameItem item = fillPacks ? MaterialCompactorHelper.CreateCompactedFull(id) : DirectoryMaster.Item(id, true);
                    if (item == null)
                        throw new InvalidOperationException($"Could not create game item '{id}'.");

                    try
                    {
                        if (item.unitCount != 1)
                            item.SetUnitCount(1);

                        // TryAcceptAll liefert den Rest / TryAcceptAll returns the remainder.
                        if (GraphUtils.TryAcceptAll(inventory, item, 1) != 0)
                            break;
                        added++;
                    }
                    finally
                    {
                        GraphUtils.DestroyIfUnplaced(item, "Probably Stolen Trainer");
                    }
                }
            }
            catch (Exception failure) when (!IsGameApiError(failure))
            {
                UnityEngine.Debug.LogException(failure);
                return (added, true);
            }
            finally
            {
                stockItemId = null;
                if (added > 0)
                {
                    InvalidateStockSnapshots(id);
                    RecordAddition(id, added);
                }
            }

            return (added, false);
        }
    }

    internal sealed class ItemCatalogEntry
    {
        private static readonly CompareInfo NameComparison = CultureInfo.InvariantCulture.CompareInfo;
        private const CompareOptions NameOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

        internal ItemCatalogEntry(string id, string localizedName)
        {
            Id = id;
            Name = string.IsNullOrWhiteSpace(localizedName) ? id.Replace('_', ' ') : localizedName;
        }

        internal string Id { get; }
        internal string Name { get; }

        internal static List<ItemCatalogEntry> Search(List<ItemCatalogEntry> catalog, string query)
        {
            if (query.Length == 0)
                return catalog;

            string[] terms = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return catalog
                .Where(entry => terms.All(entry.Matches))
                .OrderBy(entry => entry.SearchRank(query))
                .ToList();
        }

        private bool Matches(string term) =>
            Id.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
            NameComparison.IndexOf(Name, term, NameOptions) >= 0;

        private int SearchRank(string query)
        {
            if (string.Equals(Id, query, StringComparison.OrdinalIgnoreCase))
                return 0;
            if (NameComparison.Compare(Name, query, NameOptions) == 0)
                return 1;
            if (Id.StartsWith(query, StringComparison.OrdinalIgnoreCase) ||
                NameComparison.IsPrefix(Name, query, NameOptions))
                return 2;
            return 3;
        }
    }
}
