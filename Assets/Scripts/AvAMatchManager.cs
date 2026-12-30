using System;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class AvAMatchManager
    {
        public const int StartingChips = 1000;
        public const int MaxInterventionsPerRound = 2;
        public const float SwitchRefundRatio = 0.80f;

        public const string IntervStimMoney = "stim_money";     // prep: +6g to supported side
        public const string IntervBoostStacks = "boost_stacks"; // any: +25 stacks to top trait
        public const string IntervBattleStim = "battle_stim";   // combat: +40% ASPD, +20% shield 6s
        public const string IntervTaxAudit = "tax_audit";       // prep: -5g to opposing side
        public const string IntervLightning = "ref_lightning";  // combat: 18% true dmg + 3s stun on carry
        public const string IntervFrostWave = "frost_wave";     // combat: 4s cold + 1.6s freeze team

        public int Chips { get; private set; } = StartingChips;
        public int NetProfit => Chips - StartingChips;

        // Champion Bet (whole match)
        public int ChampionSide { get; private set; } = -1; // -1 none, 0 blue, 1 red
        public int ChampionTotalStake { get; private set; }
        public int ChampionExpectedPayout { get; private set; }
        public int ChampionAdjustCount { get; private set; }
        public bool ChampionSettled { get; private set; }
        public bool ChampionWon { get; private set; }
        public int ChampionPayout { get; private set; }

        // Per-round Bet
        public int RoundBetSide { get; private set; } = -1;
        public int RoundBetStake { get; private set; }
        public float RoundBetOdds { get; private set; } = 1.90f;
        public bool RoundBetLocked { get; private set; }
        public int RoundBetsTotal { get; private set; }
        public int RoundBetsWon { get; private set; }

        // Interventions
        public int InterventionsThisRound { get; private set; }
        public int TotalInterventionsUsed { get; private set; }
        public int SupportTargetSide { get; set; } = 0; // 0 blue, 1 red
        public float LiveBlueRoundOdds { get; private set; } = 1.90f;
        public float LiveRedRoundOdds { get; private set; } = 1.90f;
        public float LiveBlueChampOdds { get; private set; } = 1.90f;
        public float LiveRedChampOdds { get; private set; } = 1.90f;

        public void Reset()
        {
            Chips = StartingChips;
            ChampionSide = -1;
            ChampionTotalStake = 0;
            ChampionExpectedPayout = 0;
            ChampionAdjustCount = 0;
            ChampionSettled = false;
            ChampionWon = false;
            ChampionPayout = 0;

            RoundBetSide = -1;
            RoundBetStake = 0;
            RoundBetOdds = 1.90f;
            RoundBetLocked = false;
            RoundBetsTotal = 0;
            RoundBetsWon = 0;

            InterventionsThisRound = 0;
            TotalInterventionsUsed = 0;
            SupportTargetSide = 0;
            LiveBlueRoundOdds = 1.90f;
            LiveRedRoundOdds = 1.90f;
            LiveBlueChampOdds = 1.90f;
            LiveRedChampOdds = 1.90f;
        }

        public static int GetInterventionCost(string id)
        {
            switch (id)
            {
                case IntervStimMoney: return 80;
                case IntervBoostStacks: return 100;
                case IntervBattleStim: return 120;
                case IntervTaxAudit: return 80;
                case IntervLightning: return 120;
                case IntervFrostWave: return 110;
                default: return 100;
            }
        }

        public static bool IsInterventionAvailableInPhase(string id, bool isCombat)
        {
            switch (id)
            {
                case IntervStimMoney:
                case IntervTaxAudit:
                    return !isCombat;
                case IntervBoostStacks:
                    return true;
                case IntervBattleStim:
                case IntervLightning:
                case IntervFrostWave:
                    return isCombat;
                default:
                    return false;
            }
        }

        public void UpdateLiveOdds(PvABotController blue, PvABotController red)
        {
            var (br, rr) = ComputeLiveRoundOdds(blue, red);
            LiveBlueRoundOdds = br;
            LiveRedRoundOdds = rr;
            var (bc, rc) = ComputeLiveChampionOdds(blue, red);
            LiveBlueChampOdds = bc;
            LiveRedChampOdds = rc;
        }

        public static (float blueOdds, float redOdds) ComputeLiveRoundOdds(PvABotController blue, PvABotController red)
        {
            float pb = blue != null ? blue.ComputePowerScore() : 50f;
            float pr = red != null ? red.ComputePowerScore() : 50f;
            float probB = Mathf.Clamp(pb / Mathf.Max(1f, pb + pr), 0.28f, 0.72f);
            float bo = Mathf.Clamp((float)Math.Round(0.95f / probB, 2), 1.30f, 3.20f);
            float ro = Mathf.Clamp((float)Math.Round(0.95f / (1f - probB), 2), 1.30f, 3.20f);
            return (bo, ro);
        }

        public static (float blueOdds, float redOdds) ComputeLiveChampionOdds(PvABotController blue, PvABotController red)
        {
            float pb = blue != null ? blue.ComputePowerScore() * (0.4f + 0.6f * Mathf.Clamp01(blue.Hp / 100f)) : 50f;
            float pr = red != null ? red.ComputePowerScore() * (0.4f + 0.6f * Mathf.Clamp01(red.Hp / 100f)) : 50f;
            float probB = Mathf.Clamp(pb / Mathf.Max(1f, pb + pr), 0.25f, 0.75f);
            float bo = Mathf.Clamp((float)Math.Round(0.96f / probB, 2), 1.25f, 3.60f);
            float ro = Mathf.Clamp((float)Math.Round(0.96f / (1f - probB), 2), 1.25f, 3.60f);
            return (bo, ro);
        }

        public void BeginNewRound(PvABotController blue, PvABotController red)
        {
            RoundBetSide = -1;
            RoundBetStake = 0;
            RoundBetLocked = false;
            InterventionsThisRound = 0;
            UpdateLiveOdds(blue, red);
            RoundBetOdds = SupportTargetSide == 1 ? LiveRedRoundOdds : LiveBlueRoundOdds;
        }

        public bool PlaceInitialChampionBet(int side, int stake, float odds)
        {
            if (side < 0 || side > 7) return false;
            int amt = Mathf.Clamp(stake, 0, Chips);
            if (amt <= 0) return false;
            Chips -= amt;
            ChampionSide = side;
            ChampionTotalStake = amt;
            ChampionExpectedPayout = Mathf.RoundToInt(amt * Mathf.Max(1.1f, odds));
            ChampionAdjustCount = 0;
            SupportTargetSide = side <= 1 ? side : 0;
            return true;
        }

        public bool AddChampionStake(int addStake, float currentOdds)
        {
            if (ChampionSide < 0 || ChampionSide > 7) return false;
            int amt = Mathf.Clamp(addStake, 0, Chips);
            if (amt <= 0) return false;
            Chips -= amt;
            ChampionTotalStake += amt;
            ChampionExpectedPayout += Mathf.RoundToInt(amt * Mathf.Max(1.1f, currentOdds));
            ChampionAdjustCount++;
            return true;
        }

        public bool SwitchChampionBet(int newSide, int newStake, float newOdds)
        {
            if (newSide < 0 || newSide > 7) return false;
            int refund = ChampionTotalStake > 0 ? Mathf.RoundToInt(ChampionTotalStake * SwitchRefundRatio) : 0;
            int available = Chips + refund;
            int amt = Mathf.Clamp(newStake, 0, available);
            if (amt <= 0) return false;
            Chips = available - amt;
            ChampionSide = newSide;
            ChampionTotalStake = amt;
            ChampionExpectedPayout = Mathf.RoundToInt(amt * Mathf.Max(1.1f, newOdds));
            ChampionAdjustCount++;
            SupportTargetSide = newSide <= 1 ? newSide : 0;
            return true;
        }

        public bool SetRoundBet(int side, int stake)
        {
            if (RoundBetLocked) return false;
            // Refund prior unlocked round bet first
            if (RoundBetStake > 0)
            {
                Chips += RoundBetStake;
                RoundBetStake = 0;
                RoundBetSide = -1;
            }
            if (side != 0 && side != 1) return true; // Pass / cancel
            int amt = Mathf.Clamp(stake, 0, Chips);
            if (amt <= 0) return false;
            Chips -= amt;
            RoundBetSide = side;
            RoundBetStake = amt;
            RoundBetOdds = side == 0 ? LiveBlueRoundOdds : LiveRedRoundOdds;
            SupportTargetSide = side;
            return true;
        }

        public void LockRoundBet()
        {
            RoundBetLocked = true;
        }

        public (bool betPlaced, bool won, int payout, int netDelta) SettleRoundBet(int winningSide)
        {
            if (RoundBetSide < 0 || RoundBetStake <= 0)
            {
                RoundBetLocked = true;
                return (false, false, 0, 0);
            }
            int stake = RoundBetStake;
            bool won = RoundBetSide == winningSide;
            int payout = won ? Mathf.RoundToInt(stake * RoundBetOdds) : 0;
            Chips += payout;
            RoundBetsTotal++;
            if (won) RoundBetsWon++;
            RoundBetSide = -1;
            RoundBetStake = 0;
            RoundBetLocked = true;
            return (true, won, payout, payout - stake);
        }

        public (bool won, int payout) SettleChampionBet(int winningSide)
        {
            if (ChampionSettled) return (ChampionWon, ChampionPayout);
            ChampionSettled = true;
            if (ChampionSide == winningSide && ChampionExpectedPayout > 0)
            {
                ChampionWon = true;
                ChampionPayout = ChampionExpectedPayout;
                Chips += ChampionPayout;
            }
            else
            {
                ChampionWon = false;
                ChampionPayout = 0;
            }
            return (ChampionWon, ChampionPayout);
        }

        public bool TrySpendIntervention(string id)
        {
            if (InterventionsThisRound >= MaxInterventionsPerRound) return false;
            int cost = GetInterventionCost(id);
            if (Chips < cost) return false;
            Chips -= cost;
            InterventionsThisRound++;
            TotalInterventionsUsed++;
            return true;
        }

        public bool CanClaimBailout => Chips < 50 && RoundBetStake == 0;

        public bool TryClaimBailout()
        {
            if (!CanClaimBailout) return false;
            Chips += 200;
            return true;
        }

        public string GetWinRateText()
        {
            if (RoundBetsTotal <= 0) return "--";
            return $"{Mathf.RoundToInt((RoundBetsWon * 100f) / RoundBetsTotal)}% ({RoundBetsWon}/{RoundBetsTotal})";
        }
    }
}
