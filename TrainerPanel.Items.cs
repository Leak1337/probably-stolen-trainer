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
        private static readonly string[] QuantityPresets = { "1", "5", "10", "25", "50" };
        private static ConfigEntry<string> savedFavorites;
        private static HashSet<string> favorites;

        private List<ItemCatalogEntry> catalog;
        private Locale catalogLocale;
        private List<ItemCatalogEntry> matches;
        private ItemCatalogEntry selectedItem;
        private string search = "";
        private string quantity = "1";
        private int page;
        private bool favoritesOnly;
        private bool showQuantityPresets;

        internal static void ConfigureFavorites(ModConfig config)
        {
            savedFavorites = config.Define("favorite_items", "", "Items", () => Text("Gespeicherte Favoriten", "Saved favorites"));
            favorites = new HashSet<string>((savedFavorites.Value ?? "").Split(new[] { '\n' },
                StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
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
            favoritesOnly = false;
            showQuantityPresets = false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawItems()
        {
            Locale locale = LocalizationSettings.SelectedLocale;
            if (catalog == null || (Event.current.type == EventType.Layout && catalogLocale != locale))
                LoadCatalog(locale);

            GUILayout.BeginVertical(cardStyle, GUILayout.MinWidth(240));
            GUILayout.Label(Text("Nach Name oder ID suchen", "Search by name or ID"));
            GUILayout.BeginHorizontal();
            string nextSearch = GUILayout.TextField(search);
            bool nextFavoritesOnly = GUILayout.Toggle(favoritesOnly, Text("Favoriten", "Favorites"));
            GUILayout.EndHorizontal();
            if (nextSearch != search || nextFavoritesOnly != favoritesOnly)
            {
                search = nextSearch;
                favoritesOnly = nextFavoritesOnly;
                FilterItems();
                GUIUtility.ExitGUI();
            }

            int first = page * PageSize;
            int last = Math.Min(first + PageSize, matches.Count);
            for (int index = first; index < last; index++)
            {
                ItemCatalogEntry entry = matches[index];
                if (GUILayout.Button(entry.Name, entry == selectedItem ? selectedNavStyle : navStyle))
                {
                    selectedItem = entry;
                    message = "";
                    GUIUtility.ExitGUI();
                }
            }

            if (matches.Count == 0)
                GUILayout.Label(Text("Keine Treffer", "No results"));

            GUILayout.BeginHorizontal();
            bool previousPage = EnabledButton(Text("Zurück", "Previous"), page > 0, 82);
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

            if (selectedItem != null)
                DrawItemActions();
        }

        private void DrawItemActions()
        {
            GUILayout.BeginVertical(cardStyle, GUILayout.MinWidth(240));
            GUILayout.BeginHorizontal();
            GUILayout.Label(selectedItem.Id);
            GUILayout.FlexibleSpace();
            bool saved = favorites.Contains(selectedItem.Id);
            string favoriteLabel = saved ? Text("Favorit entfernen", "Remove favorite") : Text("Als Favorit speichern", "Save favorite");
            if (GUILayout.Button(favoriteLabel))
                ToggleFavorite(selectedItem.Id);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("Menge", "Qty"), GUILayout.Width(44));
            quantity = GUILayout.TextField(quantity, GUILayout.Width(48));
            if (GUILayout.Button(Text("Ins Inventar", "Add to inventory"), primaryButtonStyle))
                SpawnSelectedItem();
            GUILayout.EndHorizontal();

            bool showPresets = GUILayout.Toggle(showQuantityPresets, Text("Mengenvorgaben anzeigen", "Show quantity presets"));
            if (showPresets != showQuantityPresets)
            {
                showQuantityPresets = showPresets;
                GUIUtility.ExitGUI();
            }
            if (showQuantityPresets)
            {
                GUILayout.BeginHorizontal();
                foreach (string preset in QuantityPresets)
                {
                    if (GUILayout.Button(preset))
                        quantity = preset;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        private void LoadCatalog(Locale locale)
        {
            StringTable names = LocalizationSettings.StringDatabase.GetTable("Item", locale);
            StringComparer nameOrder = StringComparer.Create(locale?.Identifier.CultureInfo ?? CultureInfo.CurrentCulture, true);
            catalog = DirectoryMaster.GetIdentifierList<GameItem>(null)
                .Where(id => !string.IsNullOrEmpty(id) && !ItemSpawnerHiddenList.IsHidden(id))
                .Distinct(StringComparer.Ordinal)
                .Select(id => new ItemCatalogEntry(id, names?.GetEntry($"item_{id}_name")?.Value))
                .OrderBy(entry => entry.Name, nameOrder)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();
            catalogLocale = locale;
            FilterItems();
        }

        private void FilterItems()
        {
            string query = search.Trim();
            matches = ItemCatalogEntry.Search(catalog, query);
            if (favoritesOnly)
                matches = matches.Where(entry => favorites.Contains(entry.Id)).ToList();
            selectedItem = null;
            page = 0;
            message = "";
        }

        private void ToggleFavorite(string id)
        {
            bool added = favorites.Add(id);
            if (!added)
                favorites.Remove(id);
            savedFavorites.Set(string.Join("\n", favorites.OrderBy(itemId => itemId, StringComparer.Ordinal)));

            if (favoritesOnly && !added)
            {
                FilterItems();
                GUIUtility.ExitGUI();
            }
        }

        private void SpawnSelectedItem()
        {
            if (!BalanceControl.TryParse(quantity, out int requested) || requested < 1 || requested > MaximumQuantity)
            {
                message = Text($"Menge zwischen 1 und {MaximumQuantity} eingeben.", $"Enter a quantity from 1 to {MaximumQuantity}.");
                return;
            }

            EmporiumEntry emporium = EmporiumEntry.Instance;
            GameGridInventory inventory = emporium != null ? emporium.invElement : null;
            if (inventory == null)
            {
                message = Text("Ladeninventar gerade nicht verfügbar.", "Shop inventory is currently unavailable.");
                return;
            }

            string id = selectedItem.Id;
            if (!DirectoryMaster.Has<GameItem>(id))
            {
                message = Text("Der Gegenstand ist nicht mehr verfügbar.", "This item is no longer available.");
                return;
            }

            int added = 0;
            try
            {
                while (added < requested)
                {
                    GameItem item = DirectoryMaster.Item(id, true);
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
                message = Text($"{added}/{requested} hinzugefügt. Fehler im Spielprotokoll.", $"Added {added}/{requested}. See the game log for the error.");
                return;
            }

            message = added == requested
                ? Text($"{added}× hinzugefügt.", $"Added {added}.")
                : Text($"{added}/{requested} hinzugefügt. Kein passender Platz.", $"Added {added}/{requested}. No suitable space.");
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
