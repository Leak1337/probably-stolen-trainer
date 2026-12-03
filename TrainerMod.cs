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
            TrainerPanel.ConfigureFavorites(config);
            inspection = new InspectionOptions(config);
            TradeWarnings.Initialize(config);
        }

        public void OnEnable()
        {
            if (enabled)
                return;

            enabled = true;
            ModHook.OnGameLoadedNormal += CreatePanel;
            ModHook.OnNewGameStarted += OnNewGame;
            ModHook.OnCreateTooltipLate += inspection.AppendItemDetails;
            TradeWarnings.Start();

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
            ModHook.OnCreateTooltipLate -= inspection.AppendItemDetails;
            TradeWarnings.Stop();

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
        private PanelTab selectedTab;
        private string message = "";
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
            showMaintenanceOptions = false;
            scrollPosition = Vector2.zero;
            visible = false;
            message = "";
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
                    findingTool = false;
                message = "";
            }
        }

        private void LateUpdate()
        {
            if ((!credits.Minimum.HasValue && !favor.Minimum.HasValue) ||
                unavailableTabs.Contains(PanelTab.Balances) || !PlayerStore.HasInstance)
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
                if (visible)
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
            window = FitWindow(window, width, height);

            Matrix4x4 previousMatrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                window = GUI.Window(GetInstanceID(), window, DrawPanel, GUIContent.none, GUIStyle.none);
                window = FitWindow(window, width, height);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        internal static float GetMenuScale(int screenWidth, int screenHeight) =>
            Math.Clamp(Math.Min(screenWidth / 820f, screenHeight / 650f), 1f, 3.2f);

        internal static Rect FitWindow(Rect bounds, int screenWidth, int screenHeight)
        {
            float width = Math.Min(WindowWidth, screenWidth);
            float height = Math.Min(WindowHeight, screenHeight);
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
                PreparePanelStyles();
                GUI.skin = panelSkin;
                HandleFinderShortcut();
                DrawHeader();
                DrawTabs();

                GUILayout.BeginArea(GetContentBounds(window.width, window.height));
                if (Event.current.type == EventType.Layout)
                    visibleMessage = message;
                scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.ExpandHeight(true));
                if (findingTool)
                    DrawToolFinder();
                else
                    DrawSelectedTab();
                GUILayout.EndScrollView();
                if (!findingTool && !string.IsNullOrEmpty(visibleMessage))
                    GUILayout.Label(visibleMessage, feedbackStyle);
                GUILayout.EndArea();

                // Leave the header buttons outside the drag region.
                GUI.DragWindow(new Rect(0, 0, Math.Max(0, window.width - 230), HeaderHeight));
            }
            finally
            {
                GUI.skin = previousSkin;
                GUI.color = previousColor;
                GUI.contentColor = previousContent;
                GUI.backgroundColor = previousBackground;
            }
        }

        private void DrawHeader()
        {
            DrawSurface(new Rect(0, 0, window.width, window.height), PanelBorder);
            DrawSurface(new Rect(1, 1, window.width - 2, window.height - 2), PanelBackground);
            DrawSurface(new Rect(1, 1, window.width - 2, HeaderHeight - 1), PanelHeader);
            DrawSurface(new Rect(1, HeaderHeight - 1, window.width - 2, 1), PanelBorder);

            GUI.Label(new Rect(PanelPadding, 0, Math.Max(0, window.width - 242), HeaderHeight),
                window.width < 470 ? "Trainer" : "Probably Stolen Trainer", titleStyle);
            if (DrawChromeButton(new Rect(window.width - 228, 9, 70, 36), Text("Suchen", "Find"), findingTool))
                ToggleToolFinder();
            if (DrawChromeButton(new Rect(window.width - 152, 9, 40, 36), Text("EN", "DE"), false))
            {
                german.Set(!IsGerman);
                message = "";
                GUIUtility.ExitGUI();
            }
            if (DrawChromeButton(new Rect(window.width - 106, 9, 90, 36), Text("Schließen", "Close · F7"), false))
            {
                visible = false;
                findingTool = false;
                GUIUtility.ExitGUI();
            }
        }

        private void DrawTabs()
        {
            string[] labels = IsGerman ? GermanTabs : EnglishTabs;
            for (int index = 0; index < labels.Length; index++)
            {
                var tab = (PanelTab)index;
                if (!DrawChromeButton(GetTabBounds(window.width, index), labels[index], selectedTab == tab && !findingTool) ||
                    (selectedTab == tab && !findingTool))
                    continue;

                NavigateTo(tab);
            }
        }

        private void NavigateTo(PanelTab tab)
        {
            selectedTab = tab;
            findingTool = false;
            scrollPosition = Vector2.zero;
            message = "";
            GUI.FocusControl("");
            GUIUtility.ExitGUI();
        }

        private bool DrawChromeButton(Rect bounds, string label, bool selected) =>
            GUI.Button(bounds, label, selected ? selectedControlStyle : controlStyle);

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
                message = "";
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
                    Inspection.DrawOptions(cardStyle, titleStyle);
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
            DrawBalance("Credits", ref store.playerCash, credits, 1000, 10000);
            DrawBalance("Wild Favor", ref store.wildFavor, favor, 100, 1000);
        }

        private void MarkTabUnavailable(PanelTab tab, Exception error)
        {
            unavailableTabs.Add(tab);
            Debug.LogWarning($"Probably Stolen Trainer: {tab} tab disabled due to a game API error. {error}");
        }

        internal static bool IsGameApiError(Exception error) =>
            error is MemberAccessException || error is TypeLoadException ||
            (error is TypeInitializationException initialization && IsGameApiError(initialization.InnerException));

        private void DrawBalance(string name, ref int balance, BalanceControl control, int small, int large)
        {
            GUILayout.BeginVertical(cardStyle, GUILayout.MinWidth(240));
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Number(balance), balanceStyle);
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
            control.Input = GUILayout.TextField(control.Input);
            if (GUILayout.Button(Text("Setzen", "Set"), primaryButtonStyle, GUILayout.Width(76)))
                ChangeBalance(name, ref balance, control, BalanceChange.Set);
            if (EnabledButton(Text("Rückgängig", "Undo"), control.HasUndo, 98))
                UndoBalance(name, ref balance, control);
            GUILayout.EndHorizontal();

            GUILayout.Space(SectionGap);
            bool advanced = GUILayout.Toggle(control.ShowAdjustments, Text("Betrag addieren oder abziehen", "Add or subtract an amount"));
            if (advanced != control.ShowAdjustments)
            {
                control.ShowAdjustments = advanced;
                GUIUtility.ExitGUI();
            }
            if (control.ShowAdjustments)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Text("Addieren", "Add")))
                    ChangeBalance(name, ref balance, control, BalanceChange.Add);
                if (GUILayout.Button(Text("Abziehen", "Subtract")))
                    ChangeBalance(name, ref balance, control, BalanceChange.Subtract);
                GUILayout.EndHorizontal();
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

        private void AddBalance(string name, ref int balance, BalanceControl control, int amount)
        {
            int next = BalanceControl.Increase(balance, amount);
            int added = next - balance;
            control.ApplyManualChange(ref balance, next);
            message = added == 0 ? Text("Obergrenze erreicht", "Upper limit reached") : $"+{Number(added)} {name}";
        }

        private void ChangeBalance(string name, ref int balance, BalanceControl control, BalanceChange change)
        {
            if (!BalanceControl.TryParse(control.Input, out int amount))
            {
                message = Text("Ganze Zahl von 0 bis 2.147.483.647 eingeben.", "Enter an integer from 0 to 2,147,483,647.");
                return;
            }

            if (!BalanceControl.TryGetTarget(balance, amount, change, out int value))
            {
                message = Text("Das Ergebnis muss zwischen 0 und 2.147.483.647 liegen.", "The resulting balance must be between 0 and 2,147,483,647.");
                return;
            }

            if (control.Minimum is int minimum && value < minimum)
            {
                message = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                return;
            }

            control.ApplyManualChange(ref balance, value);
            message = Text($"{name} auf {Number(value)} gesetzt", $"{name} set to {Number(value)}");
        }

        private void UndoBalance(string name, ref int balance, BalanceControl control)
        {
            switch (control.Undo(ref balance))
            {
                case BalanceUndoResult.Applied:
                    message = Text($"{name} rückgängig · {Number(balance)}", $"{name} undone · {Number(balance)}");
                    break;
                case BalanceUndoResult.Minimum:
                    message = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                    break;
                case BalanceUndoResult.Limit:
                    message = Text("Rückgängig würde den Wertebereich überschreiten.", "Undo would exceed the balance range.");
                    break;
            }
        }

        private static bool EnabledButton(string label, bool enabled, params GUILayoutOption[] options)
            => EnabledButton(label, enabled, GUI.skin.button, options);

        private static bool EnabledButton(string label, bool enabled, GUIStyle style, params GUILayoutOption[] options)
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

        internal static string Number(int value) => value.ToString("N0", IsGerman ? German : English);

        private static string DecimalNumber(double value) => value.ToString("0.##", IsGerman ? German : English);

        private static bool IsGerman => german?.Value == true;
    }

    internal sealed class BalanceControl
    {
        private const int UndoLimit = 10;
        private readonly List<long> changes = new List<long>(UndoLimit);
        internal string Input = "";
        internal int? Minimum;
        internal bool ShowAdjustments;
        internal bool HasUndo => changes.Count > 0;

        internal void Reset()
        {
            Input = "";
            Minimum = null;
            ShowAdjustments = false;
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

        internal BalanceUndoResult Undo(ref int balance)
        {
            if (!HasUndo)
                return BalanceUndoResult.Unavailable;

            int lastIndex = changes.Count - 1;
            long previous = balance - changes[lastIndex];
            if (previous < int.MinValue || previous > int.MaxValue)
                return BalanceUndoResult.Limit;
            if (Minimum is int minimum && previous < minimum)
                return BalanceUndoResult.Minimum;

            balance = (int)previous;
            changes.RemoveAt(lastIndex);
            return BalanceUndoResult.Applied;
        }

        internal int ApplyMinimum(int balance) => Math.Max(balance, Minimum ?? balance);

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
