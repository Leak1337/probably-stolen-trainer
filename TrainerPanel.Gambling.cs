using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using static ProbablyStolenTrainer.TrainerPanel;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawGambling(PlayerStore store)
        {
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Lotterie und Rubbellose", "Lottery and scratch cards"), theme.Title);
            if (GamblingTools.ScratchBoostAvailable)
            {
                bool largerBrush = GUILayout.Toggle(GamblingTools.ScratchBoost.Value, Hint(
                    Text("Größerer Rubbelpinsel", "Larger scratch brush"),
                    "Verdoppelt die Rubbelgröße, einschließlich aktiver Boni.",
                    "Double the scratch size, including any active bonuses."));
                if (largerBrush != GamblingTools.ScratchBoost.Value)
                    GamblingTools.SetScratchBoost(largerBrush);
            }

            if (!LotteryHelper.IsLotteryUnlocked())
            {
                GUILayout.Label(Text("Die Lotterie ist in diesem Spielstand noch gesperrt.",
                    "The lottery is still locked in this save."));
                GUILayout.EndVertical();
                return;
            }

            int edition = LotteryHelper.GetCurrentEdition();
            GUILayout.Label(Text($"Aktuelle Ziehung · {Number(edition)}", $"Current draw · {Number(edition)}"));
            if (!string.IsNullOrWhiteSpace(store.currentWinningLotteryNumber))
                GUILayout.Label(Text($"Letzte Gewinnzahlen · {store.currentWinningLotteryNumber}",
                    $"Last winning numbers · {store.currentWinningLotteryNumber}"));

            GameGridInventory inventory = GetShopInventory();
            if (EnabledButton(Hint(Text("Eigene Lose prüfen", "Check owned tickets"),
                "Zählt aktuelle, einlösbare und übrige Lose im Ladenbestand.",
                "Count current, redeemable, and other tickets in shop stock."), inventory != null, GUI.skin.button))
                Feedback = DescribeLotteryStock(OwnedTickets(inventory), edition);
            int luck = LotteryHelper.GAMBLERS_COIN_LUCK;
            if (EnabledButton(Hint(Text($"Aktuellen Losen mindestens +{Number(luck)} Glück geben", $"Give current tickets at least +{Number(luck)} luck"),
                "Verwendet den Glückswert der Spielermünze für offene eigene Lose. Höhere Werte bleiben erhalten.",
                "Apply the Gambler's Coin luck value to your current tickets. Higher values are kept."),
                inventory != null, GUI.skin.button))
                BoostCurrentTickets(inventory, edition, luck);
            if (EnabledButton(Hint(Text("Gewinnlose einlösen", "Redeem winning tickets"),
                "Löst bereits gewonnene Lose aus deinem Laden mit der normalen Spielfunktion ein.",
                "Redeem eligible winning tickets from your shop through the game's normal payout."),
                inventory != null, GUI.skin.button))
                RedeemWinningTickets(store, inventory);
            GUILayout.EndVertical();
        }

        private static IEnumerable<GameItem> OwnedTickets(GameGridInventory inventory) =>
            ReadOwnedStock(inventory).Where(item => item.IsTag(LotteryHelper.LOTTERY_TICKET_TAG));

        private void BoostCurrentTickets(GameGridInventory inventory, int edition, int luck)
        {
            int changed = 0;
            foreach (GameItem ticket in OwnedTickets(inventory))
            {
                if (!CanBoostTicket(ticket, edition, luck))
                    continue;

                LotteryHelper.SetSpawnLuck(ticket, luck);
                changed++;
            }
            Feedback = Text($"Lose mit erhöhtem Glück · {Number(changed)}", $"Tickets with raised luck · {Number(changed)}");
        }

        private static bool CanBoostTicket(GameItem ticket, int edition, int luck) =>
            ticket.GetTagReadonly(LotteryHelper.LOTTERY_EDITION_TAG).GetInt() == edition &&
            string.IsNullOrEmpty(ticket.GetTagReadonly(LotteryHelper.LOTTERY_WINNING_NUMBER_TAG).GetString()) &&
            !LotteryHelper.CanRedeemPrize(ticket) &&
            (!LotteryHelper.HasSpawnLuck(ticket) || LotteryHelper.GetSpawnLuck(ticket) < luck);

        private static string DescribeLotteryStock(IEnumerable<GameItem> tickets, int edition)
        {
            int current = 0;
            int redeemable = 0;
            int other = 0;
            foreach (GameItem ticket in tickets)
            {
                if (LotteryHelper.CanRedeemPrize(ticket))
                    redeemable++;
                else if (ticket.GetTagReadonly(LotteryHelper.LOTTERY_EDITION_TAG).GetInt() == edition)
                    current++;
                else
                    other++;
            }
            return Text($"Aktuelle Lose · {Number(current)} | Einlösbar · {Number(redeemable)} | Übrige · {Number(other)}",
                $"Current tickets · {Number(current)} | Redeemable · {Number(redeemable)} | Other · {Number(other)}");
        }

        private void RedeemWinningTickets(PlayerStore store, GameGridInventory inventory)
        {
            int redeemed = 0;
            bool reachedLimit = false;
            foreach (GameItem ticket in OwnedTickets(inventory).Where(LotteryHelper.CanRedeemPrize).ToArray())
            {
                if (!GeneralHelper.IsItemOwned(ticket) || !LotteryHelper.CanRedeemPrize(ticket))
                    continue;

                if (!PrizeFitsBalance(store.playerCash, ticket.unitValue))
                {
                    reachedLimit = true;
                    continue;
                }

                if (LotteryHelper.TryRedeemPrize(ticket))
                    redeemed++;
            }
            string result = Text($"Gewinnlose eingelöst · {Number(redeemed)}", $"Winning tickets redeemed · {Number(redeemed)}");
            if (reachedLimit)
                result += Text(" | Weitere Gewinne passen nicht ins Guthaben.", " | Remaining prizes exceed the balance limit.");
            Feedback = result;
        }

        private static bool PrizeFitsBalance(int balance, long prize) =>
            prize > 0 && prize <= int.MaxValue - (long)balance;
    }

    [HarmonyPatch(typeof(LotteryHelper), nameof(LotteryHelper.UpdateScratchRadius), new Type[] { })]
    internal static class GamblingTools
    {
        private static bool active;
        private static float? originalRadius;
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
            var method = AccessTools.DeclaredMethod(typeof(LotteryHelper), nameof(LotteryHelper.UpdateScratchRadius), Type.EmptyTypes);
            var radius = AccessTools.DeclaredField(typeof(LotteryHelper), nameof(LotteryHelper.scratchRadiusMultiplier));
            ScratchBoostAvailable = method != null && method.IsStatic && method.ReturnType == typeof(void) &&
                radius != null && radius.IsStatic && radius.FieldType == typeof(float);
            return ScratchBoostAvailable;
        }

        internal static void Start() => active = true;

        internal static void Stop()
        {
            active = false;
            RestoreRadius();
        }

        internal static void SetScratchBoost(bool value)
        {
            ScratchBoost.Set(value);
            if (value)
                LotteryHelper.UpdateScratchRadius();
            else
                RestoreRadius();
        }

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

        private static void RestoreRadius()
        {
            if (originalRadius is float radius)
                LotteryHelper.scratchRadiusMultiplier = radius;
            originalRadius = null;
        }

        private static void Postfix()
        {
            if (!active || ScratchBoost?.Value != true)
                return;

            originalRadius = LotteryHelper.scratchRadiusMultiplier;
            LotteryHelper.scratchRadiusMultiplier = originalRadius.Value * 2f;
        }
    }
}
