using System;
using System.Collections.Generic;
using Alterverse.Audio;
using Alterverse.Profile;
using Alterverse.Shop;
using UnityEngine;

namespace Alterverse.UI
{
    public sealed partial class MainMenuController
    {
        // CSGORoll-inspired 15-slot Roulette Strip:
        // Slot 0: Green 14x ("RIFT CORE")
        // Slot 14 (left of 0) and Slot 1 (right of 0): Bait / Prism 7x
        // Remaining 12 slots: alternating Red (Solar 2x) and Dark (Void 2x)
        // Exact wheel cycle (0..14):
        // 0: Green14x
        // 1: BaitRed7x  (right neighbor of Green 14x, triggers BOTH Red 2x AND Bait 7x!)
        // 2: Black2x
        // 3: Red2x
        // 4: Black2x
        // 5: Red2x
        // 6: Black2x
        // 7: Red2x
        // 8: Black2x
        // 9: Red2x
        // 10: Black2x
        // 11: Red2x
        // 12: Black2x
        // 13: Red2x
        // 14: BaitBlack7x (left neighbor of Green 14x, triggers BOTH Black 2x AND Bait 7x!)
        private enum RouletteSlotKind
        {
            Green14x = 0,
            Red2x = 1,
            Black2x = 2,
            BaitRed7x = 3,
            BaitBlack7x = 4
        }

        private static readonly RouletteSlotKind[] RouletteWheel =
        {
            RouletteSlotKind.Green14x,    // 0: Green 14x
            RouletteSlotKind.BaitRed7x,   // 1: Right of Green -> 7x Bait + 2x Red
            RouletteSlotKind.Black2x,     // 2
            RouletteSlotKind.Red2x,       // 3
            RouletteSlotKind.Black2x,     // 4
            RouletteSlotKind.Red2x,       // 5
            RouletteSlotKind.Black2x,     // 6
            RouletteSlotKind.Red2x,       // 7
            RouletteSlotKind.Black2x,     // 8
            RouletteSlotKind.Red2x,       // 9
            RouletteSlotKind.Black2x,     // 10
            RouletteSlotKind.Red2x,       // 11
            RouletteSlotKind.Black2x,     // 12
            RouletteSlotKind.Red2x,       // 13
            RouletteSlotKind.BaitBlack7x  // 14: Left of Green -> 7x Bait + 2x Black
        };

        private enum RoulettePhase
        {
            Countdown,
            Spinning,
            ResultHold
        }

        private const float RouletteCountdownSeconds = 9.0f;
        private const float RouletteSpinSeconds = 5.2f;
        private const float RouletteResultHoldSeconds = 2.4f;

        private static readonly Color RouletteRedColor = new(0.91f, 0.33f, 0.28f, 1f);
        private static readonly Color RouletteGreenColor = new(0.11f, 0.85f, 0.36f, 1f);
        private static readonly Color RouletteBlackColor = new(0.20f, 0.24f, 0.31f, 1f);
        private static readonly Color RouletteBaitColor = new(0.47f, 0.65f, 0.84f, 1f);
        private static readonly Color RouletteGoldColor = new(0.98f, 0.78f, 0.26f, 1f);

        private bool rouletteInitialized;
        private RoulettePhase roulettePhase = RoulettePhase.Countdown;
        private float roulettePhaseStartedAt;
        private float rouletteScrollSlot;
        private float rouletteSpinStartSlot;
        private float rouletteSpinTargetSlot;
        private int rouletteWinningIndex;
        private int rouletteLastTickSlot = -1;

        private int rouletteBetInput = 5;
        private int rouletteLastTotalBet = 5;
        private int rouletteBetRed;
        private int rouletteBetGreen;
        private int rouletteBetBlack;
        private int rouletteBetBait;

        private int rouletteLastWinAmount;
        private string rouletteStatusBanner = "";
        private readonly List<int> rouletteHistory = new(100);
        private int rouletteGreenStreak;
        private int rouletteJackpotPool = 2500;

        // Simulated community live pool for authentic CSGORoll feel
        private int simCountRed, simAmountRed;
        private int simCountGreen, simAmountGreen;
        private int simCountBlack, simAmountBlack;
        private int simCountBait, simAmountBait;
        private float nextSimBetAt;

        // One-time 16+ age verification gate
        private const string RouletteAgeVerifiedPrefKey = "DF_RouletteAgeVerified16_v1";
        private const int RouletteMinimumAge = 16;
        private int rouletteAgeInput = 16;
        private string rouletteAgeInputText = "16";
        private string rouletteAgeError = "";

        private static bool IsRouletteAgeVerified()
        {
            return AccountProfilePrefs.GetInt(RouletteAgeVerifiedPrefKey, 0) >= RouletteMinimumAge ||
                   PlayerPrefs.GetInt(RouletteAgeVerifiedPrefKey, 0) >= RouletteMinimumAge;
        }

        private static void SaveRouletteAgeVerified(int age)
        {
            PlayerPrefs.SetInt(RouletteAgeVerifiedPrefKey, age);
            PlayerPrefs.Save();
            AccountProfilePrefs.SetInt(RouletteAgeVerifiedPrefKey, age);
            AccountProfilePrefs.Save();
        }

        private GUIStyle rouletteBigTimerStyle;
        private GUIStyle rouletteTileLabelStyle;
        private GUIStyle rouletteCardHeaderStyle;
        private GUIStyle rouletteHistoryBadgeStyle;

        private static int CryptoRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return System.Security.Cryptography.RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
        }

        private static float CryptoRangeFloat(float minInclusive, float maxInclusive)
        {
            uint u = (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MinValue, int.MaxValue);
            float t = u / (float)uint.MaxValue;
            return minInclusive + (maxInclusive - minInclusive) * t;
        }

        private void EnsureRouletteInitialized()
        {
            if (rouletteInitialized) return;
            rouletteInitialized = true;
            rouletteHistory.Clear();
            for (int i = 0; i < 100; i++)
                rouletteHistory.Add(CryptoRange(0, RouletteWheel.Length));
            rouletteScrollSlot = CryptoRange(0, RouletteWheel.Length);
            StartRouletteCountdown(Time.unscaledTime);
        }

        private void StartRouletteCountdown(float now)
        {
            roulettePhase = RoulettePhase.Countdown;
            roulettePhaseStartedAt = now;
            simCountRed = CryptoRange(1, 4);
            simAmountRed = simCountRed * CryptoRange(2, 12);
            simCountGreen = CryptoRange(2, 7);
            simAmountGreen = simCountGreen * CryptoRange(1, 6);
            simCountBlack = CryptoRange(1, 4);
            simAmountBlack = simCountBlack * CryptoRange(2, 12);
            simCountBait = CryptoRange(1, 5);
            simAmountBait = simCountBait * CryptoRange(1, 8);
            nextSimBetAt = now + CryptoRangeFloat(0.45f, 1.15f);
        }

        private void UpdateRouletteSimulation(float now)
        {
            EnsureRouletteInitialized();

            if (roulettePhase == RoulettePhase.Countdown)
            {
                float elapsed = now - roulettePhaseStartedAt;
                // Gentle continuous idle drift while waiting for roll so the wheel is always alive
                rouletteScrollSlot = Mathf.Repeat(rouletteScrollSlot + Time.unscaledDeltaTime * 0.55f, RouletteWheel.Length);

                if (now >= nextSimBetAt && elapsed < RouletteCountdownSeconds - 0.3f)
                {
                    nextSimBetAt = now + CryptoRangeFloat(0.45f, 1.25f);
                    int pick = CryptoRange(0, 4);
                    int add = CryptoRange(2, 18);
                    if (pick == 0) { simCountRed++; simAmountRed += add; }
                    else if (pick == 1) { simCountGreen++; simAmountGreen += Mathf.Max(1, add / 2); }
                    else if (pick == 2) { simCountBlack++; simAmountBlack += add; }
                    else { simCountBait++; simAmountBait += Mathf.Max(1, add / 2); }
                }

                if (elapsed >= RouletteCountdownSeconds)
                {
                    roulettePhase = RoulettePhase.Spinning;
                    roulettePhaseStartedAt = now;
                    // Cryptographically secure CSPRNG draw independent of bets, timing, or previous spins
                    rouletteWinningIndex = CryptoRange(0, RouletteWheel.Length);
                    rouletteSpinStartSlot = rouletteScrollSlot;

                    // Spin 5 to 7 full revolutions plus exact landing offset with slight sub-tile jitter
                    int fullLoops = CryptoRange(5, 8);
                    float currentMod = Mathf.Repeat(rouletteSpinStartSlot, RouletteWheel.Length);
                    float deltaSlots = (rouletteWinningIndex - currentMod + RouletteWheel.Length) % RouletteWheel.Length;
                    float jitter = CryptoRangeFloat(-0.26f, 0.26f);
                    rouletteSpinTargetSlot = rouletteSpinStartSlot + fullLoops * RouletteWheel.Length + deltaSlots + jitter;
                    rouletteLastTickSlot = Mathf.FloorToInt(rouletteSpinStartSlot);
                    rouletteStatusBanner = "";
                }
            }
            else if (roulettePhase == RoulettePhase.Spinning)
            {
                float elapsed = now - roulettePhaseStartedAt;
                float t = Mathf.Clamp01(elapsed / RouletteSpinSeconds);
                // Quintic ease-out for authentic CSGORoll deceleration curve
                float ease = 1f - Mathf.Pow(1f - t, 4.4f);
                float current = Mathf.Lerp(rouletteSpinStartSlot, rouletteSpinTargetSlot, ease);
                rouletteScrollSlot = Mathf.Repeat(current, RouletteWheel.Length);

                int wholeSlot = Mathf.FloorToInt(current + 0.5f);
                if (wholeSlot != rouletteLastTickSlot)
                {
                    rouletteLastTickSlot = wholeSlot;
                    UiSoundRouter.Confirm();
                }

                if (t >= 1f)
                {
                    roulettePhase = RoulettePhase.ResultHold;
                    roulettePhaseStartedAt = now;
                    SettleRouletteRound(rouletteWinningIndex);
                }
            }
            else if (roulettePhase == RoulettePhase.ResultHold)
            {
                float elapsed = now - roulettePhaseStartedAt;
                if (elapsed >= RouletteResultHoldSeconds)
                {
                    StartRouletteCountdown(now);
                }
            }
        }

        private void SettleRouletteRound(int winIndex)
        {
            winIndex = ((winIndex % RouletteWheel.Length) + RouletteWheel.Length) % RouletteWheel.Length;
            RouletteSlotKind kind = RouletteWheel[winIndex];

            rouletteHistory.Insert(0, winIndex);
            if (rouletteHistory.Count > 100)
                rouletteHistory.RemoveAt(rouletteHistory.Count - 1);

            int totalStaked = rouletteBetRed + rouletteBetGreen + rouletteBetBlack + rouletteBetBait;
            if (totalStaked > 0)
                rouletteLastTotalBet = totalStaked;

            int payout = 0;
            if (kind == RouletteSlotKind.Green14x)
            {
                rouletteGreenStreak = Mathf.Min(3, rouletteGreenStreak + 1);
                payout += rouletteBetGreen * 14;
                if (rouletteGreenStreak >= 3 && rouletteBetGreen > 0)
                {
                    payout += rouletteJackpotPool;
                    rouletteGreenStreak = 0;
                }
            }
            else
            {
                rouletteGreenStreak = 0;
            }

            if (kind == RouletteSlotKind.Red2x || kind == RouletteSlotKind.BaitRed7x)
                payout += rouletteBetRed * 2;
            if (kind == RouletteSlotKind.Black2x || kind == RouletteSlotKind.BaitBlack7x)
                payout += rouletteBetBlack * 2;
            if (kind == RouletteSlotKind.BaitRed7x || kind == RouletteSlotKind.BaitBlack7x)
                payout += rouletteBetBait * 7;

            rouletteLastWinAmount = payout;
            if (payout > 0)
            {
                PlayerWallet.Grant(payout);
                UiSoundRouter.PurchaseSuccess();
                rouletteStatusBanner = $"GEWONNEN! +{payout:N0} SHARDS ({SlotKindSummary(kind)})";
            }
            else if (totalStaked > 0)
            {
                UiSoundRouter.Back();
                rouletteStatusBanner = $"ERGEBNIS: {SlotKindSummary(kind)}";
            }
            else
            {
                rouletteStatusBanner = $"ERGEBNIS: {SlotKindSummary(kind)}";
            }

            rouletteBetRed = 0;
            rouletteBetGreen = 0;
            rouletteBetBlack = 0;
            rouletteBetBait = 0;
        }

        private static string SlotKindSummary(RouletteSlotKind kind) => kind switch
        {
            RouletteSlotKind.Green14x => "GRÜN 14x",
            RouletteSlotKind.BaitRed7x => "ROT 2x + 7x BAIT",
            RouletteSlotKind.BaitBlack7x => "SCHWARZ 2x + 7x BAIT",
            RouletteSlotKind.Red2x => "ROT 2x",
            _ => "SCHWARZ 2x"
        };

        private void EnsureRouletteStyles()
        {
            if (rouletteBigTimerStyle != null) return;
            rouletteBigTimerStyle = new GUIStyle(theme.Heading)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 20,
                fontStyle = FontStyle.Bold
            };
            rouletteTileLabelStyle = new GUIStyle(theme.Heading)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            rouletteCardHeaderStyle = new GUIStyle(theme.Button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            rouletteHistoryBadgeStyle = new GUIStyle(theme.Small)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
        }

        private void PlaceRouletteBet(ref int bucket)
        {
            if (roulettePhase != RoulettePhase.Countdown)
            {
                rouletteStatusBanner = "Warte auf die nächste Runde zum Setzen.";
                return;
            }
            int amount = Mathf.Max(1, rouletteBetInput);
            if (PlayerWallet.Balance < amount)
            {
                rouletteStatusBanner = "Nicht genug Shards! Schau rechts oben ein Video für +5 Shards.";
                UiSoundRouter.Back();
                return;
            }
            if (!PlayerWallet.TrySpend(amount))
            {
                rouletteStatusBanner = "Shards konnten nicht gesetzt werden.";
                UiSoundRouter.Back();
                return;
            }
            bucket += amount;
            rouletteLastTotalBet = amount;
            rouletteStatusBanner = $"{amount:N0} SHARDS GESETZT!";
            UiSoundRouter.Confirm();
        }

        private void DrawRouletteShop()
        {
            EnsureRouletteStyles();
            if (!IsRouletteAgeVerified())
            {
                DrawRouletteAgeGate();
                return;
            }

            float now = Time.unscaledTime;
            UpdateRouletteSimulation(now);

            var ads = RewardedShardAds.Ensure();
            ads.Prepare();

            // ------------------------------------------------------------------
            // 1. TOP BAR: LAST 100 STATS + HISTORY BADGES + TRIPLE GREEN + WATCH AD (+5 SHARDS)
            // ------------------------------------------------------------------
            Rect topPanel = new Rect(Left, 266, ContentWidth - 262, 68);
            theme.Panel(topPanel);

            int cntRed = 0, cntGreen = 0, cntBlack = 0, cntBaitRed = 0, cntBaitBlack = 0;
            for (int i = 0; i < rouletteHistory.Count; i++)
            {
                RouletteSlotKind k = RouletteWheel[rouletteHistory[i]];
                if (k == RouletteSlotKind.Green14x) cntGreen++;
                else if (k == RouletteSlotKind.Red2x) cntRed++;
                else if (k == RouletteSlotKind.Black2x) cntBlack++;
                else if (k == RouletteSlotKind.BaitRed7x) { cntRed++; cntBaitRed++; }
                else if (k == RouletteSlotKind.BaitBlack7x) { cntBlack++; cntBaitBlack++; }
            }

            float sx = topPanel.x + 14f;
            float sy = topPanel.y + 8f;
            theme.Label(new Rect(sx, sy, 74, 20), "LAST 100", theme.Small, true);
            DrawStatPip(new Rect(sx + 76, sy + 2, 16, 16), RouletteRedColor, null);
            theme.Label(new Rect(sx + 96, sy, 34, 20), cntRed.ToString(), theme.Small);

            DrawStatPip(new Rect(sx + 132, sy + 2, 16, 16), RouletteGreenColor, null);
            theme.Label(new Rect(sx + 152, sy, 30, 20), cntGreen.ToString(), theme.Small);

            DrawStatPip(new Rect(sx + 184, sy + 2, 16, 16), RouletteBlackColor, null);
            theme.Label(new Rect(sx + 204, sy, 34, 20), cntBlack.ToString(), theme.Small);

            DrawStatPip(new Rect(sx + 240, sy + 2, 16, 16), RouletteRedColor, RouletteBaitColor);
            theme.Label(new Rect(sx + 260, sy, 28, 20), cntBaitRed.ToString(), theme.Small);

            DrawStatPip(new Rect(sx + 290, sy + 2, 16, 16), RouletteBlackColor, RouletteBaitColor);
            theme.Label(new Rect(sx + 310, sy, 28, 20), cntBaitBlack.ToString(), theme.Small);

            // Triple Green Jackpot indicator on right side of topPanel
            float jx = topPanel.xMax - 245f;
            theme.Label(new Rect(jx, sy, 155, 18), "TRIPLE GREEN JACKPOT", theme.Small, true);
            theme.Label(new Rect(jx, sy + 20, 145, 24), $"★ {rouletteJackpotPool:N0} SHARDS", theme.Heading);
            for (int g = 0; g < 3; g++)
            {
                Rect pip = new Rect(jx + 152 + g * 26f, sy + 12f, 22f, 26f);
                bool lit = g < rouletteGreenStreak;
                FrontEndTheme.RoundedFill(pip, lit ? RouletteGreenColor : new Color(0.14f, 0.20f, 0.27f, 0.85f));
                FrontEndTheme.RoundedOutline(pip, lit ? Color.white : new Color(0.32f, 0.44f, 0.56f, 0.5f));
                theme.FitLabel(pip, "14x", rouletteHistoryBadgeStyle);
            }

            // Last 12 history badges row
            float hx = topPanel.x + 14f;
            float hy = topPanel.y + 34f;
            int showHist = Mathf.Min(12, rouletteHistory.Count);
            for (int i = 0; i < showHist; i++)
            {
                RouletteSlotKind hk = RouletteWheel[rouletteHistory[i]];
                Rect hRect = new Rect(hx + i * 32f, hy, 26f, 26f);
                DrawRouletteMiniBadge(hRect, hk, i == 0);
            }

            // Rewarded Video Card (+5 SHARDS) right next to Top Bar so players can watch & bet immediately
            Rect adPanel = new Rect(Right - 250f, 266f, 250f, 68f);
            theme.Panel(adPanel);
            theme.FitLabel(new Rect(adPanel.x + 12f, adPanel.y + 6f, 130f, 20f),
                $"GRATIS +{RewardedShardAds.RewardAmount} SHARDS", theme.Small);
            theme.FitLabel(new Rect(adPanel.x + 12f, adPanel.y + 24f, 130f, 18f),
                ads.DisplayStatus, theme.Small, true);
            if (theme.Action(new Rect(adPanel.x + 138f, adPanel.y + 12f, 102f, 44f),
                $"▶ +{RewardedShardAds.RewardAmount} VIDEO", true, enabled: ads.CanShow, accent: RouletteGreenColor))
            {
                ads.Show();
            }

            // ------------------------------------------------------------------
            // 2. CONTINUOUS HORIZONTAL ROULETTE WHEEL STRIP (15 SLOTS)
            // ------------------------------------------------------------------
            Rect wheelFrame = new Rect(Left, 342f, ContentWidth, 106f);
            theme.Panel(wheelFrame);

            Rect stripClip = new Rect(wheelFrame.x + 8f, wheelFrame.y + 8f, wheelFrame.width - 16f, wheelFrame.height - 16f);
            float tileW = 78f;
            float tileGap = 8f;
            float tileStep = tileW + tileGap;
            float tileH = stripClip.height - 4f;

            GUI.BeginGroup(stripClip);
            try
            {
                float centerX = stripClip.width * 0.5f;
                int halfVisible = Mathf.CeilToInt(stripClip.width / tileStep * 0.5f) + 2;
                int baseSlot = Mathf.FloorToInt(rouletteScrollSlot);
                float frac = rouletteScrollSlot - baseSlot;

                for (int offset = -halfVisible; offset <= halfVisible; offset++)
                {
                    int slotIdx = ((baseSlot + offset) % RouletteWheel.Length + RouletteWheel.Length) % RouletteWheel.Length;
                    float x = centerX + (offset - frac) * tileStep - tileW * 0.5f;
                    Rect tileRect = new Rect(x, 2f, tileW, tileH);
                    bool isCenter = Mathf.Abs((x + tileW * 0.5f) - centerX) < tileStep * 0.5f;
                    DrawRouletteWheelTile(tileRect, RouletteWheel[slotIdx], slotIdx, isCenter && roulettePhase == RoulettePhase.ResultHold);
                }

                // Crisp white center pointer line + top/bottom triangles like CSGORoll
                FrontEndTheme.Fill(new Rect(centerX - 1.5f, 0f, 3f, stripClip.height), Color.white);
                FrontEndTheme.Fill(new Rect(centerX - 6f, 0f, 12f, 5f), RouletteGoldColor);
                FrontEndTheme.Fill(new Rect(centerX - 6f, stripClip.height - 5f, 12f, 5f), RouletteGoldColor);
            }
            finally
            {
                GUI.EndGroup();
            }

            // ------------------------------------------------------------------
            // 3. COUNTDOWN / ROLL STATUS + GREEN PROGRESS BAR
            // ------------------------------------------------------------------
            Rect statusRect = new Rect(Left, 452f, ContentWidth, 24f);
            float progress = 0f;
            string timerLabel;
            Color barColor = RouletteGreenColor;

            if (roulettePhase == RoulettePhase.Countdown)
            {
                float rem = Mathf.Max(0f, RouletteCountdownSeconds - (now - roulettePhaseStartedAt));
                progress = Mathf.Clamp01(rem / RouletteCountdownSeconds);
                timerLabel = $"ROLLING IN {rem:0.00}s";
                if (!string.IsNullOrEmpty(rouletteStatusBanner))
                    timerLabel += $"   •   {rouletteStatusBanner}";
            }
            else if (roulettePhase == RoulettePhase.Spinning)
            {
                float t = Mathf.Clamp01((now - roulettePhaseStartedAt) / RouletteSpinSeconds);
                progress = 1f - t;
                barColor = RouletteGoldColor;
                timerLabel = "WHEEL SPINNING...";
            }
            else
            {
                progress = 1f;
                RouletteSlotKind winKind = RouletteWheel[rouletteWinningIndex];
                barColor = ColorForKind(winKind);
                timerLabel = !string.IsNullOrEmpty(rouletteStatusBanner)
                    ? rouletteStatusBanner
                    : $"LANDED ON {SlotKindSummary(winKind)}";
            }

            Color prevCol = GUI.color;
            GUI.color = roulettePhase == RoulettePhase.ResultHold && rouletteLastWinAmount > 0 ? RouletteGreenColor : Color.white;
            theme.FitLabel(statusRect, timerLabel, rouletteBigTimerStyle);
            GUI.color = prevCol;

            Rect barBg = new Rect(Left, 478f, ContentWidth, 6f);
            FrontEndTheme.Fill(barBg, new Color(0.08f, 0.12f, 0.18f, 0.95f));
            if (progress > 0f)
                FrontEndTheme.Fill(new Rect(barBg.x, barBg.y, barBg.width * progress, barBg.height), barColor);

            // ------------------------------------------------------------------
            // 4. BET AMOUNT BAR (SHARD BALANCE + CLEAR, LAST, +1, +5, +10, +50, 1/2, X2, MAX)
            // ------------------------------------------------------------------
            Rect betBar = new Rect(Left, 490f, ContentWidth, 46f);
            theme.Panel(betBar);

            theme.Label(new Rect(betBar.x + 14f, betBar.y + 4f, 160f, 16f),
                $"BET AMOUNT (WALLET: {PlayerWallet.Balance:N0})", theme.Small, true);
            theme.Label(new Rect(betBar.x + 14f, betBar.y + 20f, 180f, 22f),
                $"◆ {rouletteBetInput:N0} SHARDS", theme.Heading);

            float btnW = 56f;
            float btnGap = 6f;
            string[] modLabels = { "CLEAR", "LAST", "+1", "+5", "+10", "+50", "1/2", "X2", "MAX" };
            float startBtnsX = betBar.xMax - (modLabels.Length * (btnW + btnGap)) - 8f;

            for (int i = 0; i < modLabels.Length; i++)
            {
                Rect br = new Rect(startBtnsX + i * (btnW + btnGap), betBar.y + 7f, btnW, 32f);
                if (theme.Action(br, modLabels[i]))
                {
                    switch (i)
                    {
                        case 0: rouletteBetInput = 1; break;
                        case 1: rouletteBetInput = Mathf.Max(1, rouletteLastTotalBet); break;
                        case 2: rouletteBetInput += 1; break;
                        case 3: rouletteBetInput += 5; break;
                        case 4: rouletteBetInput += 10; break;
                        case 5: rouletteBetInput += 50; break;
                        case 6: rouletteBetInput = Mathf.Max(1, rouletteBetInput / 2); break;
                        case 7: rouletteBetInput = Mathf.Max(1, rouletteBetInput * 2); break;
                        case 8: rouletteBetInput = Mathf.Max(1, PlayerWallet.Balance); break;
                    }
                }
            }

            // ------------------------------------------------------------------
            // 5. FOUR BETTING COLUMNS (WIN 2x RED, WIN 14x GREEN, WIN 2x BLACK, WIN 7x BAIT)
            // ------------------------------------------------------------------
            float colGap = 14f;
            float colW = (ContentWidth - colGap * 3f) / 4f;
            float colY = 544f;
            float colH = 146f;

            DrawRouletteBetColumn(
                new Rect(Left + 0 * (colW + colGap), colY, colW, colH),
                "WIN 2x", "SOLAR RED (2x)", RouletteRedColor, null,
                ref rouletteBetRed, simCountRed, simAmountRed, "Place Bet");

            DrawRouletteBetColumn(
                new Rect(Left + 1 * (colW + colGap), colY, colW, colH),
                "WIN 14x", "RIFT GREEN (14x)", RouletteGreenColor, null,
                ref rouletteBetGreen, simCountGreen, simAmountGreen, "Place Bet");

            DrawRouletteBetColumn(
                new Rect(Left + 2 * (colW + colGap), colY, colW, colH),
                "WIN 2x", "VOID DARK (2x)", RouletteBlackColor, null,
                ref rouletteBetBlack, simCountBlack, simAmountBlack, "Place Bet");

            DrawRouletteBetColumn(
                new Rect(Left + 3 * (colW + colGap), colY, colW, colH),
                "WIN 7x", "LEFT & RIGHT OF 14x (7x + 2x)", RouletteBaitColor, RouletteRedColor,
                ref rouletteBetBait, simCountBait, simAmountBait, "Place 7x Bet");
        }

        private void DrawRouletteBetColumn(
            Rect card, string title, string subtitle, Color accent, Color? secondaryPip,
            ref int myBet, int poolBets, int poolAmount, string buttonText)
        {
            theme.Panel(card);

            // Header bar with pip(s) + Win Multiplier
            Rect header = new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 34f);
            FrontEndTheme.RoundedFill(header, new Color(0.05f, 0.08f, 0.13f, 0.92f));
            FrontEndTheme.RoundedOutline(header, new Color(accent.r, accent.g, accent.b, 0.55f));

            DrawStatPip(new Rect(header.x + 10f, header.y + 8f, 18f, 18f), accent, secondaryPip);
            theme.FitLabel(new Rect(header.x + 34f, header.y + 2f, header.width - 42f, 18f), title, rouletteCardHeaderStyle);
            theme.FitLabel(new Rect(header.x + 34f, header.y + 17f, header.width - 42f, 14f), subtitle, theme.Small, true);

            // Colored Place Bet button
            Rect btnRect = new Rect(card.x + 8f, card.y + 48f, card.width - 16f, 44f);
            bool canBet = roulettePhase == RoulettePhase.Countdown;
            string btnLabel = myBet > 0 ? $"{buttonText} ({myBet:N0})" : buttonText;
            if (theme.Action(btnRect, btnLabel, true, selected: myBet > 0, enabled: canBet, accent: accent))
            {
                PlaceRouletteBet(ref myBet);
            }

            // Bottom stats: total bets count & total shards staked in this column
            int totalBetsCount = poolBets + (myBet > 0 ? 1 : 0);
            int totalShardsPool = poolAmount + myBet;

            theme.Label(new Rect(card.x + 12f, card.y + 98f, card.width * 0.52f, 20f),
                $"{totalBetsCount} {(totalBetsCount == 1 ? "Bet" : "Bets")}", theme.Small, true);

            TextAnchor oldAlign = theme.Small.alignment;
            theme.Small.alignment = TextAnchor.MiddleRight;
            theme.Label(new Rect(card.x + card.width * 0.45f, card.y + 98f, card.width * 0.55f - 12f, 20f),
                $"◆ {totalShardsPool:N0}", theme.Small);
            theme.Small.alignment = oldAlign;

            // Player's active bet row
            string yourBetText = myBet > 0 ? $"DEIN EINSATZ: {myBet:N0} SHARDS" : "Kein Einsatz platziert";
            theme.FitLabel(new Rect(card.x + 12f, card.y + 118f, card.width - 24f, 20f),
                yourBetText, theme.Small, myBet == 0);
        }

        private void DrawRouletteWheelTile(Rect rect, RouletteSlotKind kind, int slotIndex, bool winningHighlight)
        {
            Color bg = ColorForKind(kind);
            if (winningHighlight)
                bg = Color.Lerp(bg, Color.white, 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 12f));

            FrontEndTheme.RoundedFill(rect, bg);

            // For 7x Bait tiles (left and right of Green 14x), add a distinctive diagonal/top 7x prism accent bar
            if (kind == RouletteSlotKind.BaitRed7x || kind == RouletteSlotKind.BaitBlack7x)
            {
                Rect topBand = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, 16f);
                FrontEndTheme.RoundedFill(topBand, RouletteBaitColor);
                theme.FitLabel(topBand, "7x BAIT", rouletteHistoryBadgeStyle);
            }

            Color border = winningHighlight
                ? Color.white
                : kind == RouletteSlotKind.Green14x
                    ? new Color(0.68f, 1f, 0.78f, 0.95f)
                    : new Color(1f, 1f, 1f, 0.28f);
            FrontEndTheme.RoundedOutline(rect, border);

            // Center emblem / multiplier
            Rect inner = new Rect(rect.x + 12f, rect.y + 20f, rect.width - 24f, rect.height - 40f);
            FrontEndTheme.RoundedFill(inner, new Color(0f, 0f, 0f, 0.24f));

            string mainText = kind switch
            {
                RouletteSlotKind.Green14x => "14x",
                RouletteSlotKind.BaitRed7x => "7x",
                RouletteSlotKind.BaitBlack7x => "7x",
                _ => "2x"
            };
            theme.FitLabel(inner, mainText, rouletteTileLabelStyle);

            string subText = kind switch
            {
                RouletteSlotKind.Green14x => "CORE",
                RouletteSlotKind.BaitRed7x => "RED + 7x",
                RouletteSlotKind.BaitBlack7x => "DARK + 7x",
                RouletteSlotKind.Red2x => "SOLAR",
                _ => "VOID"
            };
            theme.FitLabel(new Rect(rect.x + 4f, rect.yMax - 20f, rect.width - 8f, 16f), subText, rouletteHistoryBadgeStyle);
        }

        private void DrawRouletteMiniBadge(Rect rect, RouletteSlotKind kind, bool isLatest)
        {
            Color c = ColorForKind(kind);
            FrontEndTheme.RoundedFill(rect, c);
            if (kind == RouletteSlotKind.BaitRed7x || kind == RouletteSlotKind.BaitBlack7x)
            {
                FrontEndTheme.Fill(new Rect(rect.x + rect.width * 0.5f, rect.y + 2f, rect.width * 0.5f - 2f, rect.height - 4f), RouletteBaitColor);
            }
            FrontEndTheme.RoundedOutline(rect, isLatest ? Color.white : new Color(1f, 1f, 1f, 0.25f));
            string label = kind == RouletteSlotKind.Green14x ? "14" :
                (kind == RouletteSlotKind.BaitRed7x || kind == RouletteSlotKind.BaitBlack7x) ? "7x" : "2x";
            theme.FitLabel(rect, label, rouletteHistoryBadgeStyle);
        }

        private static void DrawStatPip(Rect rect, Color primary, Color? splitRight)
        {
            FrontEndTheme.RoundedFill(rect, primary);
            if (splitRight.HasValue)
            {
                FrontEndTheme.Fill(new Rect(rect.x + rect.width * 0.5f, rect.y + 1f, rect.width * 0.5f - 1f, rect.height - 2f), splitRight.Value);
            }
            FrontEndTheme.RoundedOutline(rect, new Color(1f, 1f, 1f, 0.35f));
        }

        private static Color ColorForKind(RouletteSlotKind kind) => kind switch
        {
            RouletteSlotKind.Green14x => RouletteGreenColor,
            RouletteSlotKind.Red2x => RouletteRedColor,
            RouletteSlotKind.BaitRed7x => RouletteRedColor,
            RouletteSlotKind.Black2x => RouletteBlackColor,
            RouletteSlotKind.BaitBlack7x => RouletteBlackColor,
            _ => RouletteBlackColor
        };

        private void SetRouletteAgeInput(int value)
        {
            rouletteAgeInput = Mathf.Clamp(value, 1, 99);
            rouletteAgeInputText = rouletteAgeInput.ToString();
            rouletteAgeError = "";
        }

        private void DrawRouletteAgeGate()
        {
            Rect outer = new Rect(Left, 266f, ContentWidth, 424f);
            theme.Panel(outer);

            float cardW = 680f;
            float cardH = 356f;
            Rect card = new Rect(outer.x + (outer.width - cardW) * 0.5f, outer.y + (outer.height - cardH) * 0.5f, cardW, cardH);
            FrontEndTheme.RoundedFill(card, new Color(0.08f, 0.11f, 0.17f, 0.96f));
            FrontEndTheme.RoundedOutline(card, RouletteGoldColor);

            Rect badge = new Rect(card.x + (card.width - 140f) * 0.5f, card.y + 18f, 140f, 34f);
            FrontEndTheme.RoundedFill(badge, RouletteRedColor);
            FrontEndTheme.RoundedOutline(badge, Color.white);
            theme.FitLabel(badge, "AB 16 JAHREN", rouletteCardHeaderStyle);

            theme.FitLabel(
                new Rect(card.x + 24f, card.y + 62f, card.width - 48f, 30f),
                "EINMALIGE ALTERSPRÜFUNG FÜR ROULETTE",
                rouletteCardHeaderStyle);

            theme.FitLabel(
                new Rect(card.x + 36f, card.y + 94f, card.width - 72f, 22f),
                "Bitte gib einmalig dein Alter ein. Zum Freischalten musst du mindestens 16 Jahre alt sein.",
                theme.CenterSubtle);

            float rowY = card.y + 132f;
            float rowW = 476f;
            float rowX = card.x + (card.width - rowW) * 0.5f;

            if (theme.ActionButton(new Rect(rowX, rowY, 68f, 52f), "-5", false))
            {
                SetRouletteAgeInput(rouletteAgeInput - 5);
                UiSoundRouter.Click();
            }

            if (theme.ActionButton(new Rect(rowX + 76f, rowY, 68f, 52f), "-1", false))
            {
                SetRouletteAgeInput(rouletteAgeInput - 1);
                UiSoundRouter.Click();
            }

            Rect fieldRect = new Rect(rowX + 152f, rowY, 172f, 52f);
            FrontEndTheme.RoundedFill(fieldRect, new Color(0.04f, 0.06f, 0.10f, 1f));
            FrontEndTheme.RoundedOutline(fieldRect, rouletteAgeInput >= RouletteMinimumAge ? RouletteGreenColor : RouletteRedColor);

            string edited = GUI.TextField(
                new Rect(fieldRect.x + 12f, fieldRect.y + 6f, fieldRect.width - 24f, fieldRect.height - 12f),
                rouletteAgeInputText ?? rouletteAgeInput.ToString(),
                2,
                rouletteBigTimerStyle);

            if (edited != rouletteAgeInputText)
            {
                string digitsOnly = "";
                for (int i = 0; i < edited.Length; i++)
                {
                    if (char.IsDigit(edited[i]))
                    {
                        digitsOnly += edited[i];
                    }
                }

                rouletteAgeInputText = digitsOnly;
                if (int.TryParse(digitsOnly, out int parsedAge))
                {
                    rouletteAgeInput = Mathf.Clamp(parsedAge, 1, 99);
                    rouletteAgeError = "";
                }
            }

            if (theme.ActionButton(new Rect(rowX + 332f, rowY, 68f, 52f), "+1", false))
            {
                SetRouletteAgeInput(rouletteAgeInput + 1);
                UiSoundRouter.Click();
            }

            if (theme.ActionButton(new Rect(rowX + 408f, rowY, 68f, 52f), "+5", false))
            {
                SetRouletteAgeInput(rouletteAgeInput + 5);
                UiSoundRouter.Click();
            }

            theme.FitLabel(
                new Rect(card.x + 24f, rowY + 58f, card.width - 48f, 20f),
                $"EINGEGEBENES ALTER: {rouletteAgeInput} JAHRE  (MINDESTALTER: 16 JAHRE)",
                theme.CenterSubtle);

            if (!string.IsNullOrEmpty(rouletteAgeError))
            {
                Rect errRect = new Rect(card.x + 48f, rowY + 82f, card.width - 96f, 26f);
                FrontEndTheme.RoundedFill(errRect, new Color(0.65f, 0.14f, 0.14f, 0.85f));
                theme.FitLabel(errRect, rouletteAgeError, rouletteHistoryBadgeStyle);
            }

            float btnY = card.yMax - 68f;
            Rect confirmRect = new Rect(card.x + 48f, btnY, 392f, 48f);
            if (theme.ActionButton(confirmRect, "ALTER BESTÄTIGEN & FREISCHALTEN", true))
            {
                if (rouletteAgeInput >= RouletteMinimumAge)
                {
                    SaveRouletteAgeVerified(rouletteAgeInput);
                    rouletteAgeError = "";
                    rouletteStatusBanner = "ALTER BESTÄTIGT (16+) — ROULETTE FREIGESCHALTET!";
                    UiSoundRouter.PurchaseSuccess();
                }
                else
                {
                    rouletteAgeError = "Zugriff verweigert: Du musst mindestens 16 Jahre alt sein.";
                    UiSoundRouter.Back();
                }
            }

            Rect backRect = new Rect(confirmRect.xMax + 16f, btnY, 176f, 48f);
            if (theme.ActionButton(backRect, "ZURÜCK", false))
            {
                rouletteShop = false;
                skinShop = true;
                UiSoundRouter.Back();
            }
        }
    }
}
