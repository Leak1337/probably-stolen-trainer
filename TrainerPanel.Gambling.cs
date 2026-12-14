using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using static ProbablyStolenTrainer.TrainerPanel;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int LotteryPayoutLimit = 10;
        private bool lotteryUnavailable;
        private GameGridInventory payoutInventory;
        private List<(GameItem Ticket, long Prize)> payoutPlan;
        private LotteryLuckPreview luckPreview;

        private void DrawGambling(PlayerStore store)
        {
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Lotterie und Rubbellose", "Lottery and scratch cards"), theme.Title);
            DrawScratchBrush();
            if (lotteryUnavailable)
            {
                GUILayout.Label(Text("Die Lotterie-Werkzeuge sind mit dieser Spielversion nicht kompatibel.",
                    "Lottery tools are incompatible with this game version."));
            }
            else
            {
                try
                {
                    DrawLotteryTools(store);
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    lotteryUnavailable = true;
                    ClearLotteryPreviews();
                    Debug.LogWarning($"Probably Stolen Trainer: lottery tools disabled. {error}");
                    GUIUtility.ExitGUI();
                }
            }
            GUILayout.EndVertical();
        }

        private static void DrawScratchBrush()
        {
            if (!GamblingTools.ScratchBoostAvailable)
            {
                GUILayout.Label(Text("Der größere Rubbelpinsel ist mit dieser Spielversion nicht kompatibel.",
                    "The larger scratch brush is incompatible with this game version."));
                return;
            }

            bool largerBrush = GUILayout.Toggle(GamblingTools.ScratchBoost.Value, Hint(
                Text("Größerer Rubbelpinsel", "Larger scratch brush"),
                "Verdoppelt die Rubbelgröße, einschließlich aktiver Boni.",
                "Double the scratch size, including any active bonuses."));
            if (largerBrush != GamblingTools.ScratchBoost.Value)
                GamblingTools.SetScratchBoost(largerBrush);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawLotteryTools(PlayerStore store)
        {
            if (!LotteryHelper.IsLotteryUnlocked())
            {
                ClearLotteryPreviews();
                GUILayout.Label(Text("Die Lotterie ist in diesem Spielstand noch gesperrt.",
                    "The lottery is still locked in this save."));
                return;
            }

            int edition = LotteryHelper.GetCurrentEdition();
            GUILayout.Label(Text($"Aktuelle Ziehung · {Number(edition)}", $"Current draw · {Number(edition)}"));
            if (!string.IsNullOrWhiteSpace(store.currentWinningLotteryNumber))
                GUILayout.Label(Text($"Letzte Gewinnzahlen · {store.currentWinningLotteryNumber}",
                    $"Last winning numbers · {store.currentWinningLotteryNumber}"));

            GameGridInventory inventory = GetShopInventory();
            if (inventory == null || !ReferenceEquals(inventory, payoutInventory))
                ClearPayoutPlan();
            if (luckPreview != null && !luckPreview.Matches(inventory, edition))
                luckPreview = null;
            if (EnabledButton(Hint(Text("Eigene Lose prüfen", "Check owned tickets"),
                "Zählt aktuelle, einlösbare und übrige Lose im Ladenbestand.",
                "Count current, redeemable, and other tickets in shop stock."), inventory != null, GUI.skin.button))
                Feedback = DescribeLotteryStock(OwnedTickets(inventory), edition);
            int luck = LotteryHelper.GAMBLERS_COIN_LUCK;
            if (EnabledButton(Hint(Text("Glücksbonus prüfen", "Preview luck boost"),
                "Zeigt, welche offenen eigenen Lose den Glücksbonus der Spielermünze erhalten würden.",
                "Check which owned open tickets would get the Gambler's Coin luck boost."),
                inventory != null, GUI.skin.button))
            {
                luckPreview = BuildLuckPreview(inventory, edition, luck);
                GUIUtility.ExitGUI();
            }
            if (luckPreview != null)
                DrawLuckPreview(luckPreview);

            if (EnabledButton(Hint(Text("Gewinnauszahlung prüfen", "Preview prize payout"),
                "Zeigt bis zu zehn einlösbare Gewinnlose, beginnend mit dem höchsten Gewinn, der ins Guthaben passt.",
                "Preview up to ten winning tickets, starting with the largest prize that fits your balance."),
                inventory != null, GUI.skin.button))
            {
                payoutPlan = PlanLotteryPayout(store.playerCash, OwnedTickets(inventory)
                    .Where(LotteryHelper.CanRedeemPrize).Select(ticket => (ticket, (long)ticket.unitValue)));
                payoutInventory = inventory;
                GUIUtility.ExitGUI();
            }

            if (payoutPlan != null)
                DrawPayoutPlan(store, inventory);
        }

        private static IEnumerable<GameItem> OwnedTickets(GameGridInventory inventory) =>
            ReadOwnedStock(inventory).Where(item => item.IsTag(LotteryHelper.LOTTERY_TICKET_TAG));

        private static LotteryLuckPreview BuildLuckPreview(GameGridInventory inventory, int edition, int luck)
        {
            var preview = new LotteryLuckPreview(inventory, edition, luck);
            foreach (GameItem ticket in OwnedTickets(inventory))
            {
                if (!IsCurrentOpenTicket(ticket, edition))
                    continue;

                int? currentLuck = ReadTicketLuck(ticket);
                if (NeedsLotteryBoost(currentLuck, luck))
                {
                    preview.Tickets.Add(ticket);
                    if (!currentLuck.HasValue)
                        preview.WithoutLuck++;
                }
                else
                {
                    preview.AlreadyAtTarget++;
                }
            }
            return preview;
        }

        private void DrawLuckPreview(LotteryLuckPreview preview)
        {
            string below = Number(preview.Tickets.Count - preview.WithoutLuck);
            string none = Number(preview.WithoutLuck);
            string current = Number(preview.AlreadyAtTarget);
            GUILayout.Label(Text($"Offene Lose · {none} ohne Bonus · {below} unter Ziel · {current} am Ziel oder darüber",
                $"Open tickets · {none} without a bonus · {below} below target · {current} at or above target"));
            string bonus = Number(preview.Luck);
            string count = Number(preview.Tickets.Count);
            if (EnabledButton(Hint(Text($"{count} Lose auf +{bonus} Glück bringen", $"Raise {count} tickets to +{bonus} luck"),
                "Prüft die eingeplanten Lose erneut. Neu hinzugekommene Lose und höhere Bonuswerte bleiben unberührt.",
                "Recheck the previewed tickets. Newly acquired tickets and higher bonuses are left alone."),
                preview.Tickets.Count > 0, theme.Primary))
                ApplyLuckPreview(preview);
        }

        private void ApplyLuckPreview(LotteryLuckPreview preview)
        {
            luckPreview = null;
            GameGridInventory inventory = GetShopInventory();
            if (inventory == null || !preview.Matches(inventory, LotteryHelper.GetCurrentEdition()) || !LotteryHelper.IsLotteryUnlocked())
            {
                Feedback = Text("Die Ziehung oder der Bestand hat sich geändert. Berechne die Vorschau neu.",
                    "The draw or inventory changed. Refresh the luck preview.");
                GUIUtility.ExitGUI();
                return;
            }

            int changed = 0;
            bool failed = false;
            try
            {
                foreach (GameItem ticket in OwnedTickets(inventory))
                {
                    if (!preview.Tickets.TryGetValue(ticket, out GameItem plannedTicket) || !ReferenceEquals(ticket, plannedTicket) ||
                        !IsCurrentOpenTicket(ticket, preview.Edition) ||
                        !NeedsLotteryBoost(ReadTicketLuck(ticket), preview.Luck))
                        continue;

                    LotteryHelper.SetSpawnLuck(ticket, preview.Luck);
                    changed++;
                }
            }
            catch (Exception error) when (!IsGameApiError(error))
            {
                failed = true;
                Debug.LogWarning($"Probably Stolen Trainer: lottery luck boost interrupted. {error}");
            }

            string count = $"{Number(changed)}/{Number(preview.Tickets.Count)}";
            Feedback = Text($"Lose mit erhöhtem Glück · {count}", $"Tickets with raised luck · {count}") +
                (failed ? Text(" Vorgang unterbrochen. Details im Spielprotokoll.", " Boost interrupted. See the game log for details.") : "");
            GUIUtility.ExitGUI();
        }

        private static int? ReadTicketLuck(GameItem ticket) =>
            LotteryHelper.HasSpawnLuck(ticket) ? LotteryHelper.GetSpawnLuck(ticket) : (int?)null;

        private static bool NeedsLotteryBoost(int? current, int target) =>
            target > 0 && (!current.HasValue || current.Value < target);

        private static bool IsCurrentOpenTicket(GameItem ticket, int edition) =>
            ticket.GetTagReadonly(LotteryHelper.LOTTERY_EDITION_TAG).GetInt() == edition &&
            string.IsNullOrEmpty(ticket.GetTagReadonly(LotteryHelper.LOTTERY_WINNING_NUMBER_TAG).GetString()) &&
            !LotteryHelper.CanRedeemPrize(ticket);

        private static string DescribeLotteryStock(IEnumerable<GameItem> tickets, int edition)
        {
            int current = 0;
            int redeemable = 0;
            int other = 0;
            foreach (GameItem ticket in tickets)
            {
                if (LotteryHelper.CanRedeemPrize(ticket))
                    redeemable++;
                else if (IsCurrentOpenTicket(ticket, edition))
                    current++;
                else
                    other++;
            }
            return Text($"Offene Lose der Ziehung · {Number(current)} | Einlösbar · {Number(redeemable)} | Übrige · {Number(other)}",
                $"Open tickets for this draw · {Number(current)} | Redeemable · {Number(redeemable)} | Other · {Number(other)}");
        }

        private static List<(GameItem Ticket, long Prize)> PlanLotteryPayout(int balance,
            IEnumerable<(GameItem Ticket, long Prize)> candidates)
        {
            var plan = new List<(GameItem Ticket, long Prize)>(LotteryPayoutLimit);
            long available = int.MaxValue - (long)balance;
            foreach (var candidate in candidates.OrderByDescending(candidate => candidate.Prize))
            {
                if (candidate.Prize <= 0 || candidate.Prize > available)
                    continue;

                plan.Add(candidate);
                available -= candidate.Prize;
                if (plan.Count == LotteryPayoutLimit)
                    break;
            }
            return plan;
        }

        private void DrawPayoutPlan(PlayerStore store, GameGridInventory inventory)
        {
            if (payoutPlan.Count == 0)
            {
                GUILayout.Label(Text("Keine einlösbaren Gewinne passen ins aktuelle Guthaben.",
                    "No redeemable prizes fit your current balance."));
                return;
            }

            string total = Number(payoutPlan.Sum(entry => entry.Prize));
            string highest = Number(payoutPlan[0].Prize);
            string count = Number(payoutPlan.Count);
            GUILayout.Label(Text($"{count} Lose · {total} Credits insgesamt", $"{count} tickets · {total} credits total"));
            if (payoutPlan.Count > 1)
                GUILayout.Label(string.Join(" + ", payoutPlan.Select(entry => Number(entry.Prize))));
            if (GUILayout.Button(Hint(Text($"Höchsten Gewinn einlösen · {highest}", $"Claim largest prize · {highest}"),
                "Löst das einzelne Los mit dem höchsten Gewinn in der Vorschau ein.",
                "Redeem the single ticket with the largest prize in the preview.")))
                RedeemPayoutPlan(store, inventory, 1);
            if (payoutPlan.Count > 1 && GUILayout.Button(Hint(Text($"Vorschau auszahlen · bis zu {total}", $"Claim previewed prizes · up to {total}"),
                "Prüft die eingeplanten Lose, Gewinnbeträge und den Platz im Guthaben erneut.",
                "Recheck the previewed tickets, prize amounts, and remaining balance capacity.")))
                RedeemPayoutPlan(store, inventory, payoutPlan.Count);
        }

        private void RedeemPayoutPlan(PlayerStore store, GameGridInventory inventory, int count)
        {
            var plan = payoutPlan;
            ClearPayoutPlan();
            int redeemed = 0;
            long paid = 0;
            bool failed = false;
            try
            {
                foreach (var entry in plan.Take(count))
                {
                    if (entry.Prize > int.MaxValue - (long)store.playerCash ||
                        !OwnedTickets(inventory).Any(ticket => ReferenceEquals(ticket, entry.Ticket)) ||
                        entry.Ticket.unitValue != entry.Prize || !LotteryHelper.CanRedeemPrize(entry.Ticket))
                        continue;

                    if (LotteryHelper.TryRedeemPrize(entry.Ticket))
                    {
                        redeemed++;
                        paid += entry.Prize;
                    }
                }
            }
            catch (Exception error) when (!IsGameApiError(error))
            {
                failed = true;
                Debug.LogWarning($"Probably Stolen Trainer: prize payout interrupted. {error}");
            }

            if (redeemed > 0 || failed)
                InvalidateStockSnapshots();

            string message = Text($"Bestätigte Auszahlungen · {Number(redeemed)}/{Number(count)} Lose · {Number(paid)} Credits",
                $"Confirmed payouts · {Number(redeemed)}/{Number(count)} tickets · {Number(paid)} credits");
            if (failed)
                message += Text(" Auszahlung unterbrochen. Prüfe Guthaben und Lose.", " Payout interrupted. Check your balance and tickets.");
            else if (redeemed < count)
                message += Text(" Vorschau für die übrigen Lose neu berechnen.", " Refresh the preview for remaining tickets.");
            Feedback = message;
            GUIUtility.ExitGUI();
        }

        private void ClearPayoutPlan()
        {
            payoutPlan = null;
            payoutInventory = null;
        }

        private void ClearLotteryPreviews()
        {
            luckPreview = null;
            ClearPayoutPlan();
        }

        private sealed class LotteryLuckPreview
        {
            private readonly GameGridInventory inventory;

            internal LotteryLuckPreview(GameGridInventory inventory, int edition, int luck)
            {
                this.inventory = inventory;
                Edition = edition;
                Luck = luck;
            }

            internal int Edition { get; }
            internal int Luck { get; }
            internal HashSet<GameItem> Tickets { get; } = new HashSet<GameItem>();
            internal int WithoutLuck { get; set; }
            internal int AlreadyAtTarget { get; set; }

            internal bool Matches(GameGridInventory currentInventory, int currentEdition) =>
                ReferenceEquals(inventory, currentInventory) && Edition == currentEdition;
        }
    }

    [HarmonyPatch]
    internal static class GamblingTools
    {
        private static bool active;
        private static float? originalRadius;
        private static MethodInfo scratchUpdate;
        internal static ConfigEntry<bool> ScratchBoost { get; private set; }
        internal static bool ScratchBoostAvailable { get; private set; }

        internal static void Initialize(ModConfig config)
        {
            ScratchBoost = config.Define("large_scratch_brush", false, "Trainer",
                () => Text("Größerer Rubbelpinsel", "Larger scratch brush"));
        }

        [HarmonyPrepare]
        private static bool Prepare()
        {
            try
            {
                scratchUpdate = FindScratchUpdate();
                ScratchBoostAvailable = scratchUpdate != null;
                return ScratchBoostAvailable;
            }
            catch (Exception error) when (IsGameApiError(error) || error is AmbiguousMatchException)
            {
                scratchUpdate = null;
                DisableScratchBoost(error);
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MethodInfo FindScratchUpdate()
        {
            var radius = AccessTools.DeclaredField(typeof(LotteryHelper), nameof(LotteryHelper.scratchRadiusMultiplier));
            if (radius == null || !radius.IsStatic || radius.IsInitOnly || radius.IsLiteral || radius.FieldType != typeof(float))
                return null;

            var method = AccessTools.DeclaredMethod(typeof(LotteryHelper), nameof(LotteryHelper.UpdateScratchRadius), Type.EmptyTypes);
            return method != null && method.IsStatic && !method.ContainsGenericParameters && method.ReturnType == typeof(void)
                ? method : null;
        }

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() => scratchUpdate;

        internal static void Start() => active = true;

        internal static void Stop()
        {
            active = false;
            try
            {
                if (originalRadius.HasValue)
                    RestoreRadius();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                DisableScratchBoost(error);
            }
        }

        internal static void SetScratchBoost(bool value)
        {
            try
            {
                ScratchBoost.Set(value);
                if (value)
                    UpdateScratchRadius();
                else if (originalRadius.HasValue)
                    RestoreRadius();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                DisableScratchBoost(error);
            }
            if (!ScratchBoostAvailable)
                GUIUtility.ExitGUI();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void UpdateScratchRadius() => LotteryHelper.UpdateScratchRadius();

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void AddLotteryDetails(List<string> details, GameItem item)
        {
            if (!item.IsTag(LotteryHelper.LOTTERY_TICKET_TAG))
                return;

            if (LotteryHelper.HasSpawnLuck(item))
            {
                int luck = LotteryHelper.GetSpawnLuck(item);
                details.Add(Text($"Losglück · {Number(luck)}", $"Ticket luck · {Number(luck)}"));
            }

            if (LotteryHelper.CanRedeemPrize(item))
            {
                details.Add(Text($"Einlösbarer Gewinn · {Number(item.unitValue)} Credits",
                    $"Claimable prize · {Number(item.unitValue)} credits"));
            }

            if (!string.IsNullOrEmpty(item.GetTagReadonly(LotteryHelper.LOTTERY_WINNING_NUMBER_TAG).GetString()))
            {
                int matches = item.GetTagReadonly(LotteryHelper.LOTTERY_MATCH_COUNT_TAG).GetInt();
                details.Add(Text($"Übereinstimmende Zahlen · {Number(matches)}", $"Matching numbers · {Number(matches)}"));
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RestoreRadius()
        {
            if (originalRadius is float radius)
                LotteryHelper.scratchRadiusMultiplier = radius;
            originalRadius = null;
        }

        private static void DisableScratchBoost(Exception error)
        {
            ScratchBoostAvailable = false;
            originalRadius = null;
            Debug.LogWarning($"Probably Stolen Trainer: larger scratch brush disabled. {error}");
        }

        private static void Postfix()
        {
            if (!active || !ScratchBoostAvailable || ScratchBoost?.Value != true)
                return;

            try
            {
                ApplyScratchBoost();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                DisableScratchBoost(error);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ApplyScratchBoost()
        {
            originalRadius = LotteryHelper.scratchRadiusMultiplier;
            LotteryHelper.scratchRadiusMultiplier = originalRadius.Value * 2f;
        }
    }
}
