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
        // DIMENSIONS FRONT — Original "Aether Reactor Ring" 15-node circular energy synthesizer:
        // Node 0: Singularity Core (14x)
        // Node 1 & Node 14: Flux Catalyst nodes (7x + 2x dual resonance)
        // Nodes 2..13: Alternating Pyra Flare (2x) and Kryos Frost (2x) reactor nodes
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
            RouletteSlotKind.Green14x,    // 0: Singularity Core 14x
            RouletteSlotKind.BaitRed7x,   // 1: Flare Catalyst (7x + 2x Pyra)
            RouletteSlotKind.Black2x,     // 2: Kryos Frost 2x
            RouletteSlotKind.Red2x,       // 3: Pyra Flare 2x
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
            RouletteSlotKind.BaitBlack7x  // 14: Frost Catalyst (7x + 2x Kryos)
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

        // Distinct Alterverse / Dimensions Front elemental palette (Amber-Magma, Cryo-Cobalt, Aether-Violet, Champagne-Prism)
        private static readonly Color RouletteRedColor = new(0.94f, 0.45f, 0.16f, 1f);     // Pyra Amber-Magma
        private static readonly Color RouletteGreenColor = new(0.66f, 0.34f, 0.96f, 1f);   // Singularity Aether-Violet
        private static readonly Color RouletteBlackColor = new(0.16f, 0.48f, 0.78f, 1f);   // Kryos Cryo-Cobalt
        private static readonly Color RouletteBaitColor = new(0.24f, 0.88f, 0.78f, 1f);    // Catalyst Teal-Prism
        private static readonly Color RouletteGoldColor = new(0.95f, 0.78f, 0.46f, 1f);    // Orbital Champagne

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
                rouletteScrollSlot = Mathf.Repeat(rouletteScrollSlot + Time.unscaledDeltaTime * 0.45f, RouletteWheel.Length);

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
                    rouletteWinningIndex = CryptoRange(0, RouletteWheel.Length);
                    rouletteSpinStartSlot = rouletteScrollSlot;

                    int fullLoops = CryptoRange(5, 8);
                    float currentMod = Mathf.Repeat(rouletteSpinStartSlot, RouletteWheel.Length);
                    float deltaSlots = (rouletteWinningIndex - currentMod + RouletteWheel.Length) % RouletteWheel.Length;
                    float jitter = CryptoRangeFloat(-0.22f, 0.22f);
                    rouletteSpinTargetSlot = rouletteSpinStartSlot + fullLoops * RouletteWheel.Length + deltaSlots + jitter;
                    rouletteLastTickSlot = Mathf.FloorToInt(rouletteSpinStartSlot);
                    rouletteStatusBanner = "";
                }
            }
            else if (roulettePhase == RoulettePhase.Spinning)
            {
                float elapsed = now - roulettePhaseStartedAt;
                float t = Mathf.Clamp01(elapsed / RouletteSpinSeconds);
                float ease = 1f - Mathf.Pow(1f - t, 4.2f);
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
                rouletteStatusBanner = $"SYNTHESE ERFOLGREICH! +{payout:N0} SHARDS ({SlotKindSummary(kind)})";
            }
            else if (totalStaked > 0)
            {
                UiSoundRouter.Back();
                rouletteStatusBanner = $"ZYKLUS-FOKUS: {SlotKindSummary(kind)}";
            }
            else
            {
                rouletteStatusBanner = $"ZYKLUS-FOKUS: {SlotKindSummary(kind)}";
            }

            rouletteBetRed = 0;
            rouletteBetGreen = 0;
            rouletteBetBlack = 0;
            rouletteBetBait = 0;
        }

        private static string SlotKindSummary(RouletteSlotKind kind) => kind switch
        {
            RouletteSlotKind.Green14x => "AETHER-SINGULARITÄT 14x",
            RouletteSlotKind.BaitRed7x => "PYRA-KATALYSATOR (2x + 7x)",
            RouletteSlotKind.BaitBlack7x => "KRYOS-KATALYSATOR (2x + 7x)",
            RouletteSlotKind.Red2x => "PYRA-FLARE 2x",
            _ => "KRYOS-FROST 2x"
        };

        private void EnsureRouletteStyles()
        {
            if (rouletteBigTimerStyle != null) return;
            rouletteBigTimerStyle = new GUIStyle(theme.Heading)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 19,
                fontStyle = FontStyle.Bold
            };
            rouletteTileLabelStyle = new GUIStyle(theme.Heading)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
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
                rouletteStatusBanner = "Synthese läuft bereits — bitte auf nächsten Zyklus warten.";
                return;
            }
            int amount = Mathf.Max(1, rouletteBetInput);
            if (PlayerWallet.Balance < amount)
            {
                rouletteStatusBanner = "Nicht genug Shards! Nutze den Gratis-Videobonus (+5 Shards).";
                UiSoundRouter.Back();
                return;
            }
            if (!PlayerWallet.TrySpend(amount))
            {
                rouletteStatusBanner = "Shards konnten nicht geladen werden.";
                UiSoundRouter.Back();
                return;
            }
            bucket += amount;
            rouletteLastTotalBet = amount;
            rouletteStatusBanner = $"{amount:N0} SHARDS IN KANAL GELADEN!";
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
            // DISTINCTIVE ALTERVERSE LAYOUT:
            // Left Column: Circular Orbital Aether Reactor Ring (15 radial nodes around a core hub)
            // Right Column: Telemetry & Overdrive Header + Shard Loadout + 2x2 Elemental Resonance Grid
            // ------------------------------------------------------------------
            float reactorW = 412f;
            Rect reactorPanel = new Rect(Left, 266f, reactorW, 424f);
            theme.Panel(reactorPanel);
            DrawOrbitalAetherReactor(reactorPanel, now);

            float rightX = reactorPanel.xMax + 14f;
            float rightW = ContentWidth - reactorW - 14f;

            // 1. TOP TELEMETRY + OVERDRIVE RESONANCE + REWARDED VIDEO (+5 SHARDS)
            Rect topTelemetry = new Rect(rightX, 266f, rightW - 224f, 82f);
            theme.Panel(topTelemetry);

            int cntRed = 0, cntGreen = 0, cntBlack = 0, cntCatalyst = 0;
            for (int i = 0; i < rouletteHistory.Count; i++)
            {
                RouletteSlotKind k = RouletteWheel[rouletteHistory[i]];
                if (k == RouletteSlotKind.Green14x) cntGreen++;
                else if (k == RouletteSlotKind.Red2x) cntRed++;
                else if (k == RouletteSlotKind.Black2x) cntBlack++;
                else if (k == RouletteSlotKind.BaitRed7x) { cntRed++; cntCatalyst++; }
                else if (k == RouletteSlotKind.BaitBlack7x) { cntBlack++; cntCatalyst++; }
            }

            float tx = topTelemetry.x + 12f;
            float ty = topTelemetry.y + 8f;
            theme.Label(new Rect(tx, ty, 130f, 18f), "REAKTOR-CHRONIK (100)", theme.Small, true);

            DrawStatPip(new Rect(tx + 134f, ty + 2f, 14f, 14f), RouletteRedColor, null);
            theme.Label(new Rect(tx + 152f, ty, 32f, 18f), cntRed.ToString(), theme.Small);

            DrawStatPip(new Rect(tx + 186f, ty + 2f, 14f, 14f), RouletteGreenColor, null);
            theme.Label(new Rect(tx + 204f, ty, 28f, 18f), cntGreen.ToString(), theme.Small);

            DrawStatPip(new Rect(tx + 234f, ty + 2f, 14f, 14f), RouletteBlackColor, null);
            theme.Label(new Rect(tx + 252f, ty, 32f, 18f), cntBlack.ToString(), theme.Small);

            DrawStatPip(new Rect(tx + 286f, ty + 2f, 14f, 14f), RouletteBaitColor, null);
            theme.Label(new Rect(tx + 304f, ty, 32f, 18f), cntCatalyst.ToString(), theme.Small);

            // Recent 10 pulse nodes
            int showHist = Mathf.Min(10, rouletteHistory.Count);
            for (int i = 0; i < showHist; i++)
            {
                RouletteSlotKind hk = RouletteWheel[rouletteHistory[i]];
                Rect hRect = new Rect(tx + i * 31f, ty + 32f, 26f, 26f);
                DrawRouletteMiniBadge(hRect, hk, i == 0);
            }

            // Overdrive Resonance Bonus on right edge of topTelemetry
            float odX = topTelemetry.xMax - 178f;
            theme.FitLabel(new Rect(odX, ty, 168f, 16f), "3x SINGULARITÄT-BONUS", rouletteHistoryBadgeStyle, true);
            theme.FitLabel(new Rect(odX, ty + 18f, 168f, 22f), $"★ {rouletteJackpotPool:N0} SHARDS", rouletteCardHeaderStyle);
            for (int g = 0; g < 3; g++)
            {
                Rect pip = new Rect(odX + 34f + g * 36f, ty + 44f, 30f, 18f);
                bool lit = g < rouletteGreenStreak;
                FrontEndTheme.RoundedFill(pip, lit ? RouletteGreenColor : new Color(0.12f, 0.16f, 0.24f, 0.9f));
                FrontEndTheme.RoundedOutline(pip, lit ? Color.white : new Color(0.32f, 0.44f, 0.56f, 0.45f));
                theme.FitLabel(pip, "14x", rouletteHistoryBadgeStyle);
            }

            // Rewarded Video Card (+5 SHARDS)
            Rect adPanel = new Rect(Right - 214f, 266f, 214f, 82f);
            theme.Panel(adPanel);
            theme.FitLabel(new Rect(adPanel.x + 10f, adPanel.y + 8f, adPanel.width - 20f, 18f),
                $"GRATIS +{RewardedShardAds.RewardAmount} SHARDS", rouletteCardHeaderStyle);
            if (theme.Action(new Rect(adPanel.x + 12f, adPanel.y + 30f, adPanel.width - 24f, 40f),
                $"▶ +{RewardedShardAds.RewardAmount} VIDEO-BONUS", true, enabled: ads.CanShow, accent: RouletteBaitColor))
            {
                ads.Show();
            }

            // 2. SHARD ENERGY LOADOUT BAR
            Rect betBar = new Rect(rightX, 356f, rightW, 56f);
            theme.Panel(betBar);

            theme.Label(new Rect(betBar.x + 14f, betBar.y + 6f, 210f, 16f),
                $"SHARD-LADUNG (KONTO: {PlayerWallet.Balance:N0})", theme.Small, true);
            theme.Label(new Rect(betBar.x + 14f, betBar.y + 24f, 210f, 24f),
                $"◆ {rouletteBetInput:N0} SHARDS", theme.Heading);

            float btnW = 52f;
            float btnGap = 5f;
            string[] modLabels = { "MIN", "LETZTE", "+1", "+5", "+10", "+50", "1/2", "X2", "MAX" };
            float startBtnsX = betBar.xMax - (modLabels.Length * (btnW + btnGap)) - 8f;

            for (int i = 0; i < modLabels.Length; i++)
            {
                Rect br = new Rect(startBtnsX + i * (btnW + btnGap), betBar.y + 11f, btnW, 34f);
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

            // 3. 2x2 ELEMENTAL RESONANCE CHANNELS (Unique 2x2 reactor matrix instead of 4 bottom columns)
            float gridY = 420f;
            float cellGap = 12f;
            float cellW = (rightW - cellGap) * 0.5f;
            float cellH = (270f - cellGap) * 0.5f;

            DrawRouletteBetColumn(
                new Rect(rightX, gridY, cellW, cellH),
                "PYRA-FLARE • 2x", "SOLAR-RESONANZ (2-FACHE AUSZAHLUNG)", RouletteRedColor, null,
                ref rouletteBetRed, simCountRed, simAmountRed, "IN PYRA LADEN");

            DrawRouletteBetColumn(
                new Rect(rightX + cellW + cellGap, gridY, cellW, cellH),
                "KRYOS-FROST • 2x", "CRYO-RESONANZ (2-FACHE AUSZAHLUNG)", RouletteBlackColor, null,
                ref rouletteBetBlack, simCountBlack, simAmountBlack, "IN KRYOS LADEN");

            DrawRouletteBetColumn(
                new Rect(rightX, gridY + cellH + cellGap, cellW, cellH),
                "AETHER-SINGULARITÄT • 14x", "KERN-TREFFER (14-FACHE AUSZAHLUNG)", RouletteGreenColor, null,
                ref rouletteBetGreen, simCountGreen, simAmountGreen, "IN KERN LADEN");

            DrawRouletteBetColumn(
                new Rect(rightX + cellW + cellGap, gridY + cellH + cellGap, cellW, cellH),
                "FLUX-KATALYSATOR • 7x", "FLANKEN-KNOTEN (7x + 2x KOMBI)", RouletteBaitColor, RouletteGoldColor,
                ref rouletteBetBait, simCountBait, simAmountBait, "IN KATALYSATOR LADEN");
        }

        private void DrawOrbitalAetherReactor(Rect panel, float now)
        {
            // Header
            theme.FitLabel(new Rect(panel.x + 12f, panel.y + 10f, panel.width - 24f, 22f),
                "ORBITALER AETHER-REAKTOR", rouletteCardHeaderStyle);

            // Circular 15-node ring geometry
            Vector2 center = new Vector2(panel.x + panel.width * 0.5f, panel.y + 206f);
            float radius = 144f;
            float nodeW = 46f;
            float nodeH = 42f;

            // Subtle outer orbital frame ring
            Rect coreBox = new Rect(center.x - 84f, center.y - 64f, 168f, 128f);
            FrontEndTheme.RoundedFill(coreBox, new Color(0.05f, 0.08f, 0.14f, 0.96f));
            FrontEndTheme.RoundedOutline(coreBox, RouletteGoldColor);

            // Top target beacon chevron above 12-o'clock position
            Rect pointerBadge = new Rect(center.x - 42f, center.y - radius - 38f, 84f, 18f);
            FrontEndTheme.RoundedFill(pointerBadge, RouletteGoldColor);
            theme.FitLabel(pointerBadge, "▼ FOKUS ▼", rouletteHistoryBadgeStyle);

            int activeTopIndex = ((Mathf.RoundToInt(rouletteScrollSlot) % RouletteWheel.Length) + RouletteWheel.Length) % RouletteWheel.Length;

            // Draw all 15 orbital nodes rotating smoothly around the core
            for (int i = 0; i < RouletteWheel.Length; i++)
            {
                float rel = (i - rouletteScrollSlot) / RouletteWheel.Length;
                float angleRad = rel * Mathf.PI * 2f - Mathf.PI * 0.5f; // -PI/2 puts current scroll slot at 12 o'clock
                float nx = center.x + Mathf.Cos(angleRad) * radius - nodeW * 0.5f;
                float ny = center.y + Mathf.Sin(angleRad) * radius - nodeH * 0.5f;

                bool isFocused = i == activeTopIndex;
                bool winPulse = isFocused && roulettePhase == RoulettePhase.ResultHold;
                Rect nodeRect = isFocused
                    ? new Rect(nx - 4f, ny - 4f, nodeW + 8f, nodeH + 8f)
                    : new Rect(nx, ny, nodeW, nodeH);

                DrawOrbitalReactorNode(nodeRect, RouletteWheel[i], isFocused, winPulse);
            }

            // Center Reactor Hub Telemetry
            string phaseTitle;
            string subStatus;
            Color progressCol = RouletteBaitColor;
            float progress;

            if (roulettePhase == RoulettePhase.Countdown)
            {
                float rem = Mathf.Max(0f, RouletteCountdownSeconds - (now - roulettePhaseStartedAt));
                progress = Mathf.Clamp01(rem / RouletteCountdownSeconds);
                phaseTitle = $"{rem:0.0}s";
                subStatus = "LADE-ZYKLUS";
            }
            else if (roulettePhase == RoulettePhase.Spinning)
            {
                float t = Mathf.Clamp01((now - roulettePhaseStartedAt) / RouletteSpinSeconds);
                progress = 1f - t;
                progressCol = RouletteGoldColor;
                phaseTitle = "SYNTHESE";
                subStatus = $"KNOTEN #{activeTopIndex + 1}";
            }
            else
            {
                progress = 1f;
                RouletteSlotKind winKind = RouletteWheel[rouletteWinningIndex];
                progressCol = ColorForKind(winKind);
                phaseTitle = winKind == RouletteSlotKind.Green14x ? "14x KERN" :
                    (winKind == RouletteSlotKind.BaitRed7x || winKind == RouletteSlotKind.BaitBlack7x) ? "7x + 2x" : "2x FOKUS";
                subStatus = SlotKindSummary(winKind);
            }

            theme.FitLabel(new Rect(coreBox.x + 8f, coreBox.y + 14f, coreBox.width - 16f, 16f),
                "REAKTOR-STATUS", rouletteHistoryBadgeStyle, true);
            theme.FitLabel(new Rect(coreBox.x + 8f, coreBox.y + 34f, coreBox.width - 16f, 34f),
                phaseTitle, rouletteBigTimerStyle);
            theme.FitLabel(new Rect(coreBox.x + 8f, coreBox.y + 72f, coreBox.width - 16f, 18f),
                subStatus, rouletteHistoryBadgeStyle);

            Rect barBg = new Rect(coreBox.x + 16f, coreBox.yMax - 22f, coreBox.width - 32f, 8f);
            FrontEndTheme.Fill(barBg, new Color(0.08f, 0.12f, 0.18f, 0.95f));
            if (progress > 0f)
                FrontEndTheme.Fill(new Rect(barBg.x, barBg.y, barBg.width * progress, barBg.height), progressCol);

            // Bottom status banner inside reactor panel
            string footerMsg = !string.IsNullOrEmpty(rouletteStatusBanner)
                ? rouletteStatusBanner
                : "Wähle rechts deine Shard-Ladung und kopple einen Resonanz-Kanal.";
            Rect footerRect = new Rect(panel.x + 12f, panel.yMax - 36f, panel.width - 24f, 24f);
            FrontEndTheme.RoundedFill(footerRect, new Color(0.05f, 0.08f, 0.13f, 0.92f));
            theme.FitLabel(footerRect, footerMsg, rouletteHistoryBadgeStyle);
        }

        private void DrawOrbitalReactorNode(Rect rect, RouletteSlotKind kind, bool isFocused, bool winPulse)
        {
            Color bg = ColorForKind(kind);
            if (winPulse)
                bg = Color.Lerp(bg, Color.white, 0.35f + 0.2f * Mathf.Sin(Time.unscaledTime * 12f));

            FrontEndTheme.RoundedFill(rect, bg);

            if (kind == RouletteSlotKind.BaitRed7x || kind == RouletteSlotKind.BaitBlack7x)
            {
                Rect topBand = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, 11f);
                FrontEndTheme.RoundedFill(topBand, RouletteBaitColor);
            }

            Color border = isFocused
                ? RouletteGoldColor
                : kind == RouletteSlotKind.Green14x
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.28f);
            FrontEndTheme.RoundedOutline(rect, border);

            string mainText = kind switch
            {
                RouletteSlotKind.Green14x => "14x",
                RouletteSlotKind.BaitRed7x => "7x",
                RouletteSlotKind.BaitBlack7x => "7x",
                _ => "2x"
            };
            theme.FitLabel(new Rect(rect.x + 2f, rect.y + 4f, rect.width - 4f, rect.height - 16f), mainText, rouletteTileLabelStyle);

            string tag = kind switch
            {
                RouletteSlotKind.Green14x => "AETHER",
                RouletteSlotKind.BaitRed7x => "FLUX",
                RouletteSlotKind.BaitBlack7x => "FLUX",
                RouletteSlotKind.Red2x => "PYRA",
                _ => "KRYOS"
            };
            theme.FitLabel(new Rect(rect.x + 2f, rect.yMax - 15f, rect.width - 4f, 13f), tag, rouletteHistoryBadgeStyle);
        }

        private void DrawRouletteBetColumn(
            Rect card, string title, string subtitle, Color accent, Color? secondaryPip,
            ref int myBet, int poolBets, int poolAmount, string buttonText)
        {
            theme.Panel(card);

            Rect header = new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 34f);
            FrontEndTheme.RoundedFill(header, new Color(0.05f, 0.08f, 0.13f, 0.92f));
            FrontEndTheme.RoundedOutline(header, new Color(accent.r, accent.g, accent.b, 0.55f));

            DrawStatPip(new Rect(header.x + 10f, header.y + 8f, 18f, 18f), accent, secondaryPip);
            theme.FitLabel(new Rect(header.x + 34f, header.y + 2f, header.width - 42f, 18f), title, rouletteCardHeaderStyle);
            theme.FitLabel(new Rect(header.x + 34f, header.y + 17f, header.width - 42f, 14f), subtitle, theme.Small, true);

            Rect btnRect = new Rect(card.x + 8f, card.y + 46f, card.width - 16f, 40f);
            bool canBet = roulettePhase == RoulettePhase.Countdown;
            string btnLabel = myBet > 0 ? $"{buttonText} ({myBet:N0})" : buttonText;
            if (theme.Action(btnRect, btnLabel, true, selected: myBet > 0, enabled: canBet, accent: accent))
            {
                PlaceRouletteBet(ref myBet);
            }

            int totalBetsCount = poolBets + (myBet > 0 ? 1 : 0);
            int totalShardsPool = poolAmount + myBet;

            theme.Label(new Rect(card.x + 12f, card.y + 90f, card.width * 0.52f, 18f),
                $"{totalBetsCount} Kopplungen", theme.Small, true);

            TextAnchor oldAlign = theme.Small.alignment;
            theme.Small.alignment = TextAnchor.MiddleRight;
            theme.Label(new Rect(card.x + card.width * 0.45f, card.y + 90f, card.width * 0.55f - 12f, 18f),
                $"◆ {totalShardsPool:N0}", theme.Small);
            theme.Small.alignment = oldAlign;

            string yourBetText = myBet > 0 ? $"AKTIVE LADUNG: {myBet:N0} SHARDS" : "Keine aktive Ladung";
            theme.FitLabel(new Rect(card.x + 12f, card.y + 108f, card.width - 24f, 18f),
                yourBetText, theme.Small, myBet == 0);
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
                "EINMALIGE ALTERSPRÜFUNG FÜR AETHER-ROULETTE",
                rouletteCardHeaderStyle);

            theme.FitLabel(
                new Rect(card.x + 36f, card.y + 94f, card.width - 72f, 22f),
                "Bitte gib einmalig dein Alter ein. Zum Freischalten musst du mindestens 16 Jahre alt sein.",
                rouletteHistoryBadgeStyle,
                true);

            float rowY = card.y + 132f;
            float rowW = 476f;
            float rowX = card.x + (card.width - rowW) * 0.5f;

            if (theme.Action(new Rect(rowX, rowY, 68f, 52f), "-5"))
            {
                SetRouletteAgeInput(rouletteAgeInput - 5);
                UiSoundRouter.Confirm();
            }

            if (theme.Action(new Rect(rowX + 76f, rowY, 68f, 52f), "-1"))
            {
                SetRouletteAgeInput(rouletteAgeInput - 1);
                UiSoundRouter.Confirm();
            }

            Rect fieldRect = new Rect(rowX + 152f, rowY, 172f, 52f);
            FrontEndTheme.RoundedFill(fieldRect, new Color(0.04f, 0.06f, 0.10f, 1f));
            FrontEndTheme.RoundedOutline(fieldRect, rouletteAgeInput >= RouletteMinimumAge ? RouletteBaitColor : RouletteRedColor);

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

            if (theme.Action(new Rect(rowX + 332f, rowY, 68f, 52f), "+1"))
            {
                SetRouletteAgeInput(rouletteAgeInput + 1);
                UiSoundRouter.Confirm();
            }

            if (theme.Action(new Rect(rowX + 408f, rowY, 68f, 52f), "+5"))
            {
                SetRouletteAgeInput(rouletteAgeInput + 5);
                UiSoundRouter.Confirm();
            }

            theme.FitLabel(
                new Rect(card.x + 24f, rowY + 58f, card.width - 48f, 20f),
                $"EINGEGEBENES ALTER: {rouletteAgeInput} JAHRE  (MINDESTALTER: 16 JAHRE)",
                rouletteHistoryBadgeStyle,
                true);

            if (!string.IsNullOrEmpty(rouletteAgeError))
            {
                Rect errRect = new Rect(card.x + 48f, rowY + 82f, card.width - 96f, 26f);
                FrontEndTheme.RoundedFill(errRect, new Color(0.65f, 0.14f, 0.14f, 0.85f));
                theme.FitLabel(errRect, rouletteAgeError, rouletteHistoryBadgeStyle);
            }

            float btnY = card.yMax - 68f;
            Rect confirmRect = new Rect(card.x + 48f, btnY, 392f, 48f);
            if (theme.Action(confirmRect, "ALTER BESTÄTIGEN & FREISCHALTEN", true))
            {
                if (rouletteAgeInput >= RouletteMinimumAge)
                {
                    SaveRouletteAgeVerified(rouletteAgeInput);
                    rouletteAgeError = "";
                    rouletteStatusBanner = "ALTER BESTÄTIGT (16+) — AETHER-REAKTOR FREIGESCHALTET!";
                    UiSoundRouter.PurchaseSuccess();
                }
                else
                {
                    rouletteAgeError = "Zugriff verweigert: Du musst mindestens 16 Jahre alt sein.";
                    UiSoundRouter.Back();
                }
            }

            Rect backRect = new Rect(confirmRect.xMax + 16f, btnY, 176f, 48f);
            if (theme.Action(backRect, "ZURÜCK"))
            {
                rouletteShop = false;
                skinShop = true;
                UiSoundRouter.Back();
            }
        }
    }
}
