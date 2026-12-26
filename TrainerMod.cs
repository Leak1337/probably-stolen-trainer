using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed class TrainerMod : IMod
    {
        private TrainerPanel panel;
        private InspectionOptions inspection;
        private bool enabled;

        public void Init(ModManifest manifest)
        {
            ModConfig config = ModHelper.GetConfig(manifest.ID);
            TrainerPanel.ConfigureLanguage(config);
            TrainerPanel.ConfigureBalancePresets(config);
            TrainerPanel.ConfigureMenuLayout(config);
            TrainerPanel.ConfigureFavorites(config);
            TrainerPanel.ConfigureToolFinder(config);
            inspection = new InspectionOptions(config);
            TradeWarnings.Initialize(config);
            GamblingTools.Initialize(config);
        }

        public void OnEnable()
        {
            if (enabled)
                return;

            enabled = true;
            ModHook.OnGameLoadedNormal += CreatePanel;
            ModHook.OnNewGameStarted += OnNewGame;
            inspection.SetTooltipHook(true);
            TradeWarnings.Start();
            GamblingTools.Start();

            if (PlayerStore.HasInstance)
                CreatePanel();
        }

        public void OnDisable()
        {
            if (!enabled)
                return;

            enabled = false;
            ModHook.OnGameLoadedNormal -= CreatePanel;
            ModHook.OnNewGameStarted -= OnNewGame;
            inspection.SetTooltipHook(false);
            TradeWarnings.Stop();
            GamblingTools.Stop();

            TrainerPanel previousPanel = panel;
            panel = null;
            if (previousPanel != null)
            {
                previousPanel.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(previousPanel.gameObject);
            }
        }

        private void OnNewGame(string scenarioId) => CreatePanel();

        private void CreatePanel()
        {
            if (!enabled)
                return;

            if (panel == null)
            {
                // Gehört zur Spielszene / Owned by the gameplay scene.
                var panelObject = new GameObject("Probably Stolen Trainer");
                panel = panelObject.AddComponent<TrainerPanel>();
                panel.Inspection = inspection;
            }

            panel.ResetSession();
        }
    }

    public sealed partial class TrainerPanel : MonoBehaviour
    {
        private const float WindowWidth = 700;
        private const float WindowHeight = 550;
        private const float HeaderHeight = 54;
        private const float PanelPadding = 16;
        private const float PanelGap = 14;
        private const float SectionGap = 9;
        private const float TabHeight = 38;
        private const float TabGap = 7;
        private const int TabCount = 5;
        private static readonly Rect DefaultWindow = new Rect(24, 40, WindowWidth, WindowHeight);
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly Color PanelBorder = new Color32(54, 65, 78, 255);
        private static readonly Color PanelBackground = new Color32(17, 22, 30, 255);
        private static readonly Color PanelHeader = new Color32(23, 30, 39, 255);
        private static readonly Color ControlBackground = new Color32(32, 43, 55, 255);
        private static readonly Color ControlHover = new Color32(47, 64, 77, 255);
        private static readonly Color SelectedBackground = new Color32(29, 66, 65, 255);
        private static readonly Color Accent = new Color32(122, 240, 197, 255);
        private static readonly string[] EnglishTabs = { "Balances", "Items", "Inspection", "Shop", "Maintenance" };
        private static readonly string[] GermanTabs = { "Guthaben", "Gegenstände", "Analyse", "Laden", "Wartung" };

        private static ConfigEntry<bool> german;
        private readonly BalanceControl credits = new BalanceControl();
        private readonly BalanceControl favor = new BalanceControl();
        private readonly HashSet<PanelTab> unavailableTabs = new HashSet<PanelTab>();
        private bool visible;
        private RectTransform pointerShield;
        private PanelTab selectedTab;
        private string visibleMessage = "";
        private Rect window = DefaultWindow;
        private Vector2 scrollPosition;

        private enum PanelTab
        {
            Balances,
            Items,
            Inspection,
            Shop,
            Maintenance
        }

        internal InspectionOptions Inspection { get; set; }

        internal static void ConfigureLanguage(ModConfig config)
        {
            german = config.Define("german_menu", false, "Trainer",
                () => Text("Deutsche Menüsprache", "German menu language"));
        }

        internal void ResetSession()
        {
            credits.Reset();
            favor.Reset();
            ResetItems();
            ResetStoreTools();
            TradeWarnings.Reset();
            selectedTab = PanelTab.Balances;
            findingTool = false;
            showingActivity = false;
            activity.Clear();
            recentTools.Clear();
            showMaintenanceOptions = false;
            showWorkshop = false;
            serviceSelectedItem = false;
            ClearServiceReport();
            stockRiskReport = null;
            stockRiskMatches = null;
            stockRiskInventory = null;
            stockRiskPage = 0;
            stockRiskCategory = -1;
            stockRiskSearch = "";
            choosingStockRisk = false;
            scrollPosition = Vector2.zero;
            visible = false;
            Feedback = "";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F7))
            {
                bool resetPosition = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (resetPosition)
                {
                    window = DefaultWindow;
                    scrollPosition = Vector2.zero;
                }
                visible = resetPosition || !visible;
                if (!visible || resetPosition)
                {
                    findingTool = false;
                    showingActivity = false;
                }
                Feedback = "";
            }
        }

        private void LateUpdate()
        {
            UpdatePointerShield();
            if ((!credits.Minimum.HasValue && !favor.Minimum.HasValue) ||
                unavailableTabs.Contains(PanelTab.Balances) || !PlayerStore.HasInstance || AutosaveHelper.IsSaveUnderWay)
                return;

            try
            {
                ApplyBalanceMinimums(PlayerStore.Instance);
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                MarkTabUnavailable(PanelTab.Balances, error);
            }
        }

        // IMGUI consumes its own events, but Unity's separate EventSystem can still click the shop underneath.
        private void UpdatePointerShield()
        {
            if (!visible || !PlayerStore.HasInstance || AutosaveHelper.IsSaveUnderWay)
            {
                if (pointerShield != null && pointerShield.gameObject.activeSelf)
                    pointerShield.gameObject.SetActive(false);
                return;
            }
            if (pointerShield == null)
            {
                var overlay = new GameObject("Trainer input", typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
                overlay.transform.SetParent(transform, false);
                var canvas = overlay.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;
                var area = new GameObject("Window", typeof(UnityEngine.UI.Image));
                pointerShield = area.GetComponent<RectTransform>();
                pointerShield.SetParent(overlay.transform, false);
                pointerShield.anchorMin = pointerShield.anchorMax = pointerShield.pivot = Vector2.up;
                area.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
            }
            if (!pointerShield.gameObject.activeSelf)
                pointerShield.gameObject.SetActive(true);
            float scale = GetMenuScale(Screen.width, Screen.height);
            pointerShield.anchoredPosition = new Vector2(window.x, -window.y) * scale;
            pointerShield.sizeDelta = window.size * scale;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void ApplyBalanceMinimums(PlayerStore store)
        {
            store.playerCash = credits.ApplyMinimum(store.playerCash);
            store.wildFavor = favor.ApplyMinimum(store.wildFavor);
        }

        private void OnGUI()
        {
            if (!PlayerStore.HasInstance)
                return;

            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -100;
                Inspection.DrawCustomer(PlayerStore.Instance);
                if (visible && !AutosaveHelper.IsSaveUnderWay)
                    DrawTrainerWindow();
            }
            finally
            {
                GUI.depth = previousDepth;
            }
        }

        private void DrawTrainerWindow()
        {
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;
            float scale = GetMenuScale(screenWidth, screenHeight);
            int width = (int)(screenWidth / scale);
            int height = (int)(screenHeight / scale);
            bool classic = UsesClassicMenu;
            window = FitWindow(window, width, height, classic);

            Matrix4x4 previousMatrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                window = GUI.Window(GetInstanceID(), window, DrawPanel, GUIContent.none, GUIStyle.none);
                window = FitWindow(window, width, height, classic);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        internal static float GetMenuScale(int screenWidth, int screenHeight) =>
            Math.Clamp(Math.Min(screenWidth / 820f, screenHeight / 650f), 1f, 3.2f);

        internal static Rect FitWindow(Rect bounds, int screenWidth, int screenHeight, bool classic)
        {
            float width = Math.Min(classic ? ClassicWidth : WindowWidth, screenWidth);
            float height = Math.Min(classic ? ClassicHeight : WindowHeight, screenHeight);
            return new Rect(
                Math.Clamp(bounds.x, 0, screenWidth - width),
                Math.Clamp(bounds.y, 0, screenHeight - height),
                width, height);
        }

        private void DrawPanel(int id)
        {
            Color previousColor = GUI.color;
            Color previousContent = GUI.contentColor;
            Color previousBackground = GUI.backgroundColor;
            GUISkin previousSkin = GUI.skin;
            try
            {
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
                bool classic = UsesClassicMenu;
                ApplyPanelTheme(classic, previousSkin);
                HandleMenuShortcut();
                Rect content;
                Rect dragRegion;
                if (classic)
                {
                    DrawClassicChrome();
                    content = GetClassicContentBounds(window.width, window.height);
                    dragRegion = new Rect(0, 0, window.width, ClassicHeaderHeight);
                }
                else
                {
                    float dragWidth = DrawHeader();
                    DrawTabs();
                    content = GetContentBounds(window.width, window.height);
                    dragRegion = new Rect(0, 0, dragWidth, HeaderHeight);
                }

                GUILayout.BeginArea(content);
                if (Event.current.type == EventType.Layout)
                    visibleMessage = Feedback;
                scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
                if (findingTool)
                    DrawToolFinder();
                else if (showingActivity)
                    DrawActivity();
                else
                    DrawSelectedTab();
                GUILayout.EndScrollView();
                if (!ShowingToolPanel && !string.IsNullOrEmpty(visibleMessage))
                    GUILayout.Label(visibleMessage, theme.Feedback);
                GUILayout.EndArea();

                GUI.DragWindow(dragRegion);
                DrawMenuHint();
            }
            finally
            {
                GUI.skin = previousSkin;
                GUI.color = previousColor;
                GUI.contentColor = previousContent;
                GUI.backgroundColor = previousBackground;
            }
        }

        private float DrawHeader()
        {
            DrawSurface(new Rect(0, 0, window.width, window.height), PanelBorder);
            DrawSurface(new Rect(1, 1, window.width - 2, window.height - 2), PanelBackground);
            DrawSurface(new Rect(1, 1, window.width - 2, HeaderHeight - 1), PanelHeader);
            DrawSurface(new Rect(1, HeaderHeight - 1, window.width - 2, 1), PanelBorder);

            bool compact = window.width < 430;
            float right = window.width - PanelPadding;
            if (DrawChromeButton(TakeHeaderButton(ref right, compact ? 38 : 90, 9, 36),
                Hint(compact ? "×" : Text("Schließen", "Close · F7"), "Trainermenü schließen (F7).", "Close the trainer menu (F7)."), false))
                CloseMenu();
            if (DrawChromeButton(TakeHeaderButton(ref right, 40, 9, 36),
                Hint(Text("EN", "DE"), "Menüsprache wechseln.", "Switch the menu language."), false))
                ToggleLanguage();
            if (DrawChromeButton(TakeHeaderButton(ref right, compact ? 56 : 70, 9, 36),
                Hint(Text("Suchen", "Find"), "Werkzeug per Namen finden (F6).", "Find a tool by name (F6)."), findingTool))
                ToggleToolFinder();
            if (DrawChromeButton(TakeHeaderButton(ref right, compact ? 69 : 88, 9, 36),
                Hint(Text("Klassik", "Classic"), "Zur kompakten klassischen Ansicht wechseln.", "Switch to the compact classic layout."), false))
                ToggleMenuLayout();

            float titleWidth = Math.Max(0, right - PanelPadding);
            GUI.Label(new Rect(PanelPadding, 0, titleWidth, HeaderHeight),
                titleWidth < 245 ? "Trainer" : "Probably Stolen Trainer", theme.Title);
            return Math.Max(0, right);
        }

        private static Rect TakeHeaderButton(ref float right, float width, float y, float height)
        {
            right -= width;
            var bounds = new Rect(right, y, width, height);
            right -= 6;
            return bounds;
        }

        private void ToggleLanguage()
        {
            german.Set(!IsGerman);
            Feedback = "";
            GUIUtility.ExitGUI();
        }

        private void CloseMenu()
        {
            visible = false;
            findingTool = false;
            showingActivity = false;
            GUIUtility.ExitGUI();
        }

        private void DrawTabs()
        {
            string[] labels = IsGerman ? GermanTabs : EnglishTabs;
            for (int index = 0; index < labels.Length; index++)
            {
                var tab = (PanelTab)index;
                bool selected = selectedTab == tab && !ShowingToolPanel;
                if (!DrawChromeButton(GetTabBounds(window.width, index), TabHint(tab, labels[index]), selected) || selected)
                    continue;

                NavigateTo(tab);
            }
        }

        private void NavigateTo(PanelTab tab)
        {
            selectedTab = tab;
            findingTool = false;
            showingActivity = false;
            scrollPosition = Vector2.zero;
            Feedback = "";
            GUI.FocusControl("");
            GUIUtility.ExitGUI();
        }

        private bool DrawChromeButton(Rect bounds, GUIContent label, bool selected) =>
            GUI.Button(bounds, label, selected ? theme.SelectedControl : theme.Control);

        private static void DrawSurface(Rect bounds, Color color)
        {
            if (Event.current.type != EventType.Repaint || bounds.width <= 0 || bounds.height <= 0)
                return;

            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static int TabColumns(float width) => width >= 545 ? TabCount : width >= 280 ? 3 : 2;
        private static Rect GetTabBounds(float width, int index)
        {
            int columns = TabColumns(width);
            float tabWidth = Math.Max(0, (width - 2 * PanelPadding - (columns - 1) * TabGap) / columns);
            return new Rect(PanelPadding + index % columns * (tabWidth + TabGap),
                HeaderHeight + PanelPadding + index / columns * (TabHeight + TabGap), tabWidth, TabHeight);
        }

        private static Rect GetContentBounds(float width, float height)
        {
            float top = GetTabBounds(width, TabCount - 1).yMax + PanelPadding;
            return new Rect(PanelPadding, top, Math.Max(1, width - 2 * PanelPadding),
                Math.Max(1, height - top - PanelPadding));
        }

        private void DrawSelectedTab()
        {
            if (unavailableTabs.Contains(selectedTab))
            {
                GUILayout.Label(Text("Dieser Reiter ist mit der Spiel-API nicht kompatibel. Details stehen im Spielprotokoll.",
                    "This tab is incompatible with the game API. See the game log for details."));
                return;
            }

            try
            {
                DrawTabContents();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                MarkTabUnavailable(selectedTab, error);
                Feedback = "";
                // A failed tab can leave a GUILayout group open.
                GUIUtility.ExitGUI();
            }
        }

        // Keep API binding inside the guarded call and separate from the other tabs.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawTabContents()
        {
            switch (selectedTab)
            {
                case PanelTab.Items:
                    DrawItems();
                    break;
                case PanelTab.Inspection:
                    Inspection.DrawOptions(theme.Section, theme.Title);
                    break;
                case PanelTab.Shop:
                    DrawStoreTools(PlayerStore.Instance);
                    break;
                case PanelTab.Maintenance:
                    DrawMaintenance(PlayerStore.Instance);
                    break;
                default:
                    DrawBalances(PlayerStore.Instance);
                    break;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawBalances(PlayerStore store)
        {
            DrawBalance("Credits", ref store.playerCash, credits, creditPresets, 1000, 10000);
            DrawBalance("Wild Favor", ref store.wildFavor, favor, favorPresets, 100, 1000);
        }

        private void MarkTabUnavailable(PanelTab tab, Exception error)
        {
            unavailableTabs.Add(tab);
            Debug.LogWarning($"Probably Stolen Trainer: {tab} tab disabled due to a game API error. {error}");
        }

        internal static bool IsGameApiError(Exception error) =>
            error is MemberAccessException || error is TypeLoadException ||
            (error is TypeInitializationException initialization && IsGameApiError(initialization.InnerException));

        private void DrawBalance(string name, ref int balance, BalanceControl control, ConfigEntry<string> presets, int small, int large)
        {
            GUILayout.BeginVertical(theme.Section, GUILayout.ExpandWidth(true));
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, theme.Title, GUILayout.MinWidth(110));
            GUILayout.FlexibleSpace();
            GUILayout.Label(Number(balance), theme.Balance);
            GUILayout.EndHorizontal();
            GUILayout.Space(SectionGap);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"+{Number(small)}"))
                AddBalance(name, ref balance, control, small);
            if (GUILayout.Button($"+{Number(large)}"))
                AddBalance(name, ref balance, control, large);
            GUILayout.EndHorizontal();

            GUILayout.Space(SectionGap);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("Betrag", "Amount"), GUILayout.Width(68));
            control.Input = GUILayout.TextField(control.Input, GUILayout.MinWidth(90), GUILayout.ExpandWidth(true));
            if (GUILayout.Button(Text("Setzen", "Set"), theme.Primary, GUILayout.Width(76)))
                ChangeBalance(name, ref balance, control, BalanceChange.Set);
            if (EnabledButton(Text("Rückgängig", "Undo"), control.HasUndo, 98))
                UndoBalance(name, ref balance, control);
            GUILayout.EndHorizontal();

            GUILayout.Space(SectionGap);
            bool advanced = GUILayout.Toggle(control.ShowBalanceOptions, Text("Weitere Guthabenoptionen", "More balance options"));
            if (advanced != control.ShowBalanceOptions)
            {
                control.ShowBalanceOptions = advanced;
                GUIUtility.ExitGUI();
            }
            if (control.ShowBalanceOptions)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Text("Addieren", "Add")))
                    ChangeBalance(name, ref balance, control, BalanceChange.Add);
                if (GUILayout.Button(Text("Abziehen", "Subtract")))
                    ChangeBalance(name, ref balance, control, BalanceChange.Subtract);
                GUILayout.EndHorizontal();
                if (GUILayout.Button(Hint(Text("Betrag als Minimum verwenden", "Use amount as minimum"),
                    "Füllt das Guthaben bis zum eingegebenen Mindestbetrag auf, auch bei geschlossenem Menü.",
                    "Keep the entered minimum even while the menu is closed.")))
                    SetBalanceMinimum(name, ref balance, control);

                DrawBalancePresets(name, ref balance, control, presets);
                DrawBalanceHistory(name, ref balance, control);
            }

            if (control.Minimum is int minimum)
            {
                if (GUILayout.Button(Text($"Mindeststand {Number(minimum)} · Ausschalten", $"Minimum {Number(minimum)} · Turn off")))
                    control.Minimum = null;
            }
            else if (GUILayout.Button(Text("Aktuellen Stand als Minimum halten", "Keep current balance as minimum")))
            {
                control.Minimum = balance;
            }
            GUILayout.EndVertical();
        }

        private void DrawBalanceHistory(string name, ref int balance, BalanceControl control)
        {
            bool showHistory = GUILayout.Toggle(control.ShowHistory, Hint(
                Text("Änderungsverlauf anzeigen", "Show change history"),
                "Zeigt bis zu zehn Trainer-Änderungen für dieses Guthaben, neueste zuerst.",
                "Show up to ten trainer changes for this balance, newest first."));
            if (showHistory != control.ShowHistory)
            {
                control.ShowHistory = showHistory;
                GUIUtility.ExitGUI();
            }
            if (!control.ShowHistory)
                return;

            IReadOnlyList<long> changes = control.Changes;
            string history = Text("Noch keine Änderungen in dieser Sitzung.", "No changes in this session.");
            if (changes.Count > 0)
            {
                var amounts = new string[changes.Count];
                for (int index = 0; index < changes.Count; index++)
                {
                    long change = changes[changes.Count - 1 - index];
                    amounts[index] = change > 0 ? $"+{Number(change)}" : Number(change);
                }
                history = string.Join("  ·  ", amounts);
            }

            GUILayout.Label(history);
            if (EnabledButton(Hint(Text("Aufgezeichnete Änderungen rückgängig machen", "Undo recorded changes"),
                "Macht die Änderungen aus dem Verlauf gemeinsam rückgängig. Spielumsätze bleiben erhalten.",
                "Reverse the recorded changes together while preserving earnings and spending."),
                control.HasUndo, GUI.skin.button))
                UndoBalance(name, ref balance, control, allRecorded: true);
        }

        private void SetBalanceMinimum(string name, ref int balance, BalanceControl control)
        {
            if (!BalanceControl.TryParse(control.Input, out int minimum))
            {
                Feedback = Text("Ganze Zahl von 0 bis 2.147.483.647 eingeben.", "Enter an integer from 0 to 2,147,483,647.");
                return;
            }

            control.SetMinimum(ref balance, minimum);
            Feedback = Text($"Mindeststand für {name} auf {Number(minimum)} gesetzt.", $"{name} minimum set to {Number(minimum)}.");
        }

        private void AddBalance(string name, ref int balance, BalanceControl control, int amount)
        {
            int next = BalanceControl.Increase(balance, amount);
            int added = next - balance;
            control.ApplyManualChange(ref balance, next);
            Feedback = added == 0 ? Text("Obergrenze erreicht", "Upper limit reached") : $"+{Number(added)} {name}";
        }

        private void ChangeBalance(string name, ref int balance, BalanceControl control, BalanceChange change)
        {
            if (!BalanceControl.TryParse(control.Input, out int amount))
            {
                Feedback = Text("Ganze Zahl von 0 bis 2.147.483.647 eingeben.", "Enter an integer from 0 to 2,147,483,647.");
                return;
            }

            ChangeBalance(name, ref balance, control, amount, change);
        }

        private void ChangeBalance(string name, ref int balance, BalanceControl control, int amount, BalanceChange change)
        {
            if (!BalanceControl.TryGetTarget(balance, amount, change, out int value))
            {
                Feedback = Text("Das Ergebnis muss zwischen 0 und 2.147.483.647 liegen.", "The resulting balance must be between 0 and 2,147,483,647.");
                return;
            }

            if (control.Minimum is int minimum && value < minimum)
            {
                Feedback = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                return;
            }

            control.ApplyManualChange(ref balance, value);
            Feedback = Text($"{name} auf {Number(value)} gesetzt", $"{name} set to {Number(value)}");
        }

        private void UndoBalance(string name, ref int balance, BalanceControl control, bool allRecorded = false)
        {
            int count = allRecorded ? control.Changes.Count : 1;
            switch (allRecorded ? control.UndoRecorded(ref balance) : control.Undo(ref balance))
            {
                case BalanceUndoResult.Applied:
                    Feedback = allRecorded
                        ? Text($"{name} · {Number(count)} Änderungen rückgängig. Stand: {Number(balance)}.",
                            $"{name} · Undid {Number(count)} recorded changes. Balance: {Number(balance)}.")
                        : Text($"{name} rückgängig · {Number(balance)}", $"{name} undone · {Number(balance)}");
                    break;
                case BalanceUndoResult.Minimum:
                    Feedback = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                    break;
                case BalanceUndoResult.Limit:
                    Feedback = Text("Rückgängig würde den Wertebereich überschreiten.", "Undo would exceed the balance range.");
                    break;
            }
        }

        private static bool EnabledButton(string label, bool enabled, params GUILayoutOption[] options)
            => EnabledButton(label, enabled, GUI.skin.button, options);

        private static bool EnabledButton(string label, bool enabled, GUIStyle style, params GUILayoutOption[] options)
            => EnabledButton(new GUIContent(label), enabled, style, options);

        private static bool EnabledButton(GUIContent label, bool enabled, GUIStyle style, params GUILayoutOption[] options)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            try
            {
                return GUILayout.Button(label, style, options);
            }
            finally
            {
                GUI.enabled = previous;
            }
        }

        private static bool EnabledButton(string label, bool enabled, float width) =>
            EnabledButton(label, enabled, GUILayout.Width(width));

        internal static string Text(string de, string en) => IsGerman ? de : en;

        internal static string Number(long value) => value.ToString("N0", IsGerman ? German : English);

        private static string DecimalNumber(double value) => value.ToString("0.##", IsGerman ? German : English);

        private static bool IsGerman => german?.Value == true;
    }

    internal sealed class BalanceControl
    {
        private const int UndoLimit = 10;
        private readonly List<long> changes = new List<long>(UndoLimit);
        internal string Input = "";
        internal int? Minimum;
        internal bool ShowBalanceOptions;
        internal bool ShowPresets;
        internal bool ShowHistory;
        internal bool HasUndo => changes.Count > 0;
        internal IReadOnlyList<long> Changes => changes;

        internal void Reset()
        {
            Input = "";
            Minimum = null;
            ShowBalanceOptions = false;
            ShowPresets = false;
            ShowHistory = false;
            changes.Clear();
        }

        internal void ApplyManualChange(ref int balance, int newBalance)
        {
            if (newBalance == balance)
                return;

            if (changes.Count == UndoLimit)
                changes.RemoveAt(0);
            changes.Add((long)newBalance - balance);
            balance = newBalance;
        }

        internal BalanceUndoResult Undo(ref int balance) => UndoChanges(ref balance, 1);

        internal BalanceUndoResult UndoRecorded(ref int balance) => UndoChanges(ref balance, changes.Count);

        private BalanceUndoResult UndoChanges(ref int balance, int count)
        {
            if (!HasUndo)
                return BalanceUndoResult.Unavailable;

            int first = changes.Count - count;
            long previous = balance;
            for (int index = first; index < changes.Count; index++)
                previous -= changes[index];
            if (previous < 0 || previous > int.MaxValue)
                return BalanceUndoResult.Limit;
            if (Minimum is int minimum && previous < minimum)
                return BalanceUndoResult.Minimum;

            balance = (int)previous;
            changes.RemoveRange(first, count);
            return BalanceUndoResult.Applied;
        }

        internal int ApplyMinimum(int balance) => Math.Max(balance, Minimum ?? balance);

        internal void SetMinimum(ref int balance, int minimum)
        {
            Minimum = minimum;
            ApplyManualChange(ref balance, ApplyMinimum(balance));
        }

        internal static int Increase(int balance, int amount) => (int)Math.Min(int.MaxValue, (long)balance + amount);

        internal static bool TryGetTarget(int balance, int amount, BalanceChange change, out int target)
        {
            long result = amount;
            if (change == BalanceChange.Add)
                result = (long)balance + amount;
            else if (change == BalanceChange.Subtract)
                result = (long)balance - amount;

            target = 0;
            if (result < 0 || result > int.MaxValue)
                return false;
            target = (int)result;
            return true;
        }

        internal static bool TryParse(string input, out int value) =>
            int.TryParse(input?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    internal enum BalanceUndoResult
    {
        Unavailable,
        Applied,
        Minimum,
        Limit
    }

    internal enum BalanceChange
    {
        Set,
        Add,
        Subtract
    }
}
