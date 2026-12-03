using Alterverse.AI;
using Alterverse.Characters;
using Alterverse.Match;
using Alterverse.Multiplayer;
using Alterverse.Profile;
using Alterverse.Shop;
using UnityEngine;

namespace Alterverse.UI
{
    public sealed partial class MainMenuController
    {
        private int offlineEditingSlot;
        private float offlinePortraitWaitAt;
        private const float OfflinePortraitWaitLimit = 8f;

        private bool seamlessMatchmaking;
        private bool seamlessMatchFound;
        private bool seamlessLaunchRequested;
        private float seamlessSearchStartedAt;
        private float seamlessMatchFoundAt;
        private readonly float[] seamlessSlotLockTimes = new float[MatchSession.MaxPlayers];

        public static void SelectLobbyHero(HeroId hero)
        {PlayerHeroSelection.Select(hero);if(instance!=null)instance.selectedHero=(int)hero;}

        public static void LaunchImmediateTacticalAiMatch()
        {
            if (instance != null)
                _ = instance.BeginTacticalAiFillMatchAsync();
        }

        private void ResetSeamlessMatchmaking()
        {
            seamlessMatchmaking = false;
            seamlessMatchFound = false;
            seamlessLaunchRequested = false;
            seamlessSearchStartedAt = 0f;
            seamlessMatchFoundAt = -1f;
        }

        private void CancelSeamlessMatchmaking()
        {
            if (!seamlessMatchmaking || seamlessMatchFound) return;
            ResetSeamlessMatchmaking();
            SetPage(Page.Play);
        }

        private void BeginSeamlessMatchmaking()
        {
            if (RankedService.Instance?.Searching == true || RankedService.Instance?.Busy == true) return;
            if (launching || choosingMatchMode || seamlessMatchmaking || !PrepareSelectedMatch()) return;

            OfflineLobbyRoster.Begin((HeroId)selectedHero);
            seamlessSlotLockTimes[0] = 0f;

            // Stagger slots 1..7 in randomized order so players appear to join naturally over ~3.6s.
            int[] order = { 1, 2, 3, 4, 5, 6, 7 };
            for (int i = order.Length - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (order[i], order[swap]) = (order[swap], order[i]);
            }
            float cursor = Random.Range(0.35f, 0.65f);
            for (int i = 0; i < order.Length; i++)
            {
                seamlessSlotLockTimes[order[i]] = cursor;
                cursor += Random.Range(0.28f, 0.62f);
            }

            seamlessMatchmaking = true;
            seamlessMatchFound = false;
            seamlessLaunchRequested = false;
            seamlessSearchStartedAt = Time.unscaledTime;
            seamlessMatchFoundAt = -1f;
            offlinePortraitWaitAt = Time.unscaledTime;
            launchMessage = "";
            SetPage(Page.Coop);
        }

        private void UpdateSeamlessMatchmaking()
        {
            if (!seamlessMatchmaking) return;
            if (page != Page.Coop && !seamlessLaunchRequested)
            {
                ResetSeamlessMatchmaking();
                return;
            }

            float elapsed = Mathf.Max(0f, Time.unscaledTime - seamlessSearchStartedAt);
            int locked = 1;
            for (int slot = 1; slot < MatchSession.MaxPlayers; slot++)
                if (elapsed >= seamlessSlotLockTimes[slot]) locked++;

            if (!seamlessMatchFound && locked >= MatchSession.MaxPlayers)
            {
                seamlessMatchFound = true;
                seamlessMatchFoundAt = Time.unscaledTime;
                Alterverse.Audio.UiSoundRouter.Confirm();
            }

            if (seamlessMatchFound && !seamlessLaunchRequested && Time.unscaledTime - seamlessMatchFoundAt >= 0.9f)
            {
                seamlessLaunchRequested = true;
                _ = BeginOfflineMatchAsync();
            }
        }

        private async System.Threading.Tasks.Task BeginTacticalAiFillMatchAsync()
        {
            if (choosingMatchMode || launching) return;
            HeroId hero = OnlinePartyService.Instance != null && OnlinePartyService.Instance.InParty
                ? OnlinePartyService.Instance.LocalHero
                : (HeroId)selectedHero;
            if (!HeroUnlockInventory.Owned(hero))
                hero = HeroId.Veyr;
            SelectLobbyHero(hero);
            OfflineLobbyRoster.Begin(hero);
            choosingMatchMode = true;
            try
            {
                if (EdgegapOnlineFlow.Instance != null)
                    await EdgegapOnlineFlow.Instance.LeavePartyAsync();
                else if (OnlinePartyService.Instance != null && OnlinePartyService.Instance.InParty)
                    await OnlinePartyService.Instance.LeavePartyAsync();
                if (CoopLobbyService.Instance != null && CoopLobbyService.Instance.InLobby)
                    await CoopLobbyService.Instance.LeaveLobbyAsync();
                OnlinePartyOverlay.Hide();
                CoopAuthority.EndMatch();
                BeginLaunch();
            }
            finally
            {
                choosingMatchMode = false;
            }
        }

        private void OpenOfflineLobby()
        {
            OfflineLobbyRoster.Begin((HeroId)selectedHero);
            offlineEditingSlot=0;
            offlinePortraitWaitAt=Time.unscaledTime;
            SetPage(Page.Coop); // Retained internal page id; no separate Co-op navigation.
        }

        private void DrawCoop()
        {
            if (!OnlineServerMode.DedicatedServerEnabled)
            {
                DrawSeamlessMatchmaking();
                return;
            }
            DrawOfflineLobby();
        }

        private void DrawSeamlessMatchmaking()
        {
            if (!seamlessMatchmaking)
            {
                SetPage(Page.Play);
                return;
            }
            if (!OfflineLobbyRoster.Prepared)
                OfflineLobbyRoster.Begin((HeroId)selectedHero);

            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            Texture2D pixel = FrontEndTheme.Pixel;
            float now = Time.unscaledTime;
            float elapsed = Mathf.Max(0f, now - seamlessSearchStartedAt);

            int lockedCount = 1;
            for (int slot = 1; slot < MatchSession.MaxPlayers; slot++)
                if (elapsed >= seamlessSlotLockTimes[slot]) lockedCount++;

            bool found = seamlessMatchFound || lockedCount >= MatchSession.MaxPlayers;
            string arenaName = ArenaVariantRuntime.ShuffleEnabled
                ? "RANDOM SECTOR"
                : ArenaShopCatalog.For(ArenaVariantRuntime.Selected).Name.ToUpperInvariant();

            Heading(
                "R35 DROPSHIP  //  MATCHMAKING",
                found
                    ? "All 8 players locked in. Preparing battlefield and synchronizing squads..."
                    : "Scanning active sectors and matching players into a balanced 4v4 lobby.");

            // Top Matchmaking Command Deck
            Rect statusDeck = new(Left, 210f, ContentWidth, 82f);
            theme.Panel(statusDeck);
            DimensionUiMotif.DrawFuiModuleFrame(statusDeck, pixel, found ? thermalOrange : iceBlue, 180f);

            int totalSec = Mathf.FloorToInt(elapsed);
            string clock = $"{totalSec / 60:00}:{totalSec % 60:00}";
            string dots = new string('.', ((int)(now * 2.5f) % 3) + 1);
            string headline = found
                ? "MATCH FOUND  •  DEPLOYING"
                : lockedCount >= 5
                    ? $"LOCKING SQUADS{dots}"
                    : $"SEARCHING FOR PLAYERS{dots}";

            theme.Label(new Rect(Left + 24f, 220f, ContentWidth - 490f, 34f), headline, theme.Heading);
            theme.FitLabel(new Rect(Left + 24f, 254f, ContentWidth - 490f, 20f),
                $"4v4 HOT ZONE  •  ARENA: {arenaName}  •  ELAPSED {clock}", theme.Small, true);

            DimensionUiMotif.DrawFuiRadarScope(new Rect(Right - 434f, 217f, 62f, 62f), pixel, iceBlue, thermalOrange, now);
            theme.StatusBadge(new Rect(Right - 360f, 230f, 168f, 36f),
                found ? "8 / 8 READY" : $"PLAYERS  {lockedCount} / 8",
                found ? thermalOrange : iceBlue);

            if (theme.Action(new Rect(Right - 178f, 228f, 156f, 40f),
                found ? "LOCKED IN" : "CANCEL SEARCH", enabled: !found && !launching))
                CancelSeamlessMatchmaking();

            float barRatio = found
                ? 1f
                : Mathf.Clamp01((lockedCount / (float)MatchSession.MaxPlayers) * 0.85f + 0.1f * Mathf.PingPong(now * 1.2f, 1f));
            theme.Progress(new Rect(statusDeck.x + 22f, statusDeck.yMax - 8f, statusDeck.width - 44f, 4f), barRatio);

            bool portraitsReady = StylizedHeroCard.RosterReady;
            float gap = 14f;
            float cardW = (ContentWidth - gap * 3f) / 4f;

            for (int team = 0; team < 2; team++)
            {
                float rowY = 308f + team * 172f;
                Color teamColor = team == 0 ? iceBlue : thermalOrange;
                theme.StatusBadge(new Rect(Left, rowY, 270f, 24f),
                    team == 0 ? "ZERO SQUAD  //  YOUR TEAM" : "LUMEN SQUAD  //  OPPONENTS",
                    teamColor);

                for (int row = 0; row < MatchSession.TeamSize; row++)
                {
                    int slot = team * MatchSession.TeamSize + row;
                    bool slotLocked = slot == 0 || elapsed >= seamlessSlotLockTimes[slot];
                    Rect card = new(Left + row * (cardW + gap), rowY + 32f, cardW, 126f);
                    theme.Panel(card);
                    DimensionUiMotif.DrawFuiModuleFrame(card, pixel, slotLocked ? teamColor : FrontEndTheme.Muted, 118f);

                    if (!slotLocked)
                    {
                        float scan = Mathf.PingPong(now * 0.9f + slot * 0.27f, 1f);
                        FrontEndTheme.Fill(new Rect(card.x + 12f, card.y + 20f + scan * 84f, card.width - 24f, 2f),
                            new Color(teamColor.r, teamColor.g, teamColor.b, 0.35f));
                        theme.Center(new Rect(card.x + 10f, card.y + 38f, card.width - 20f, 24f), $"MATCHING{dots}");
                        theme.Center(new Rect(card.x + 10f, card.y + 66f, card.width - 20f, 20f), "CONNECTING PLAYER");
                        continue;
                    }

                    if (slot == 0) theme.Frame(card, true);
                    HeroId hero = OfflineLobbyRoster.AtSafe(slot);
                    string playerName = OfflineLobbyRoster.DisplayNameAt(slot);
                    Rect portrait = new(card.x + 10f, card.y + 12f, 76f, 102f);
                    StylizedHeroCard.Draw(portrait, hero, pixel, now + slot * 0.35f, portraitsReady);

                    float infoX = portrait.xMax + 12f;
                    float infoW = card.xMax - infoX - 10f;
                    theme.StatusBadge(new Rect(infoX, card.y + 14f, Mathf.Min(126f, infoW), 22f),
                        slot == 0 ? "YOU  •  READY" : "READY", teamColor);
                    theme.FitLabel(new Rect(infoX, card.y + 44f, infoW, 28f), playerName, theme.Heading);
                    theme.FitLabel(new Rect(infoX, card.y + 74f, infoW, 22f),
                        HeroIdentity.NameFor(hero).ToUpperInvariant(), theme.Small, true);
                    theme.FitLabel(new Rect(infoX, card.y + 96f, infoW, 18f),
                        HeroIdentity.RoleFor(hero).ToString().ToUpperInvariant(), theme.Small, true);
                }
            }

            Rect footer = new(Left, 656f, ContentWidth, 42f);
            theme.Panel(footer);
            string footerText = launchMessage.Length > 0
                ? launchMessage
                : found
                    ? "MATCH LOCKED  •  ENTERING R35 DROP ZONE..."
                    : "4v4 STANDARD MATCHMAKING  •  REGION: AUTO  •  BALANCED SQUADS";
            theme.FitLabel(new Rect(footer.x + 20f, footer.y + 10f, footer.width - 40f, 22f), footerText, theme.Small, true);
        }

        private void DrawOfflineLobby()
        {
            if(!OfflineLobbyRoster.Prepared){OfflineLobbyRoster.Begin((HeroId)selectedHero);offlinePortraitWaitAt=Time.unscaledTime;}
            Heading("R35 DROPSHIP CABIN  //  SQUAD BRIEFING","Strap in your 4-player drop squad aboard the R35 transport before flying to the Front.");
            bool portraitsReady=StylizedHeroCard.RosterReady;
            if(!portraitsReady && Time.unscaledTime-offlinePortraitWaitAt<OfflinePortraitWaitLimit)
            {
                Rect loading=new(Left,218,ContentWidth,300);
                theme.Panel(loading);
                theme.Label(new Rect(loading.x+28,loading.y+42,loading.width-56,40),"PREPARING YOUR SQUAD",theme.Heading);
                theme.FitLabel(new Rect(loading.x+28,loading.y+96,loading.width-56,30),
                    "Getting the hero portraits ready",theme.Body,true);
                theme.Progress(new Rect(loading.x+28,loading.y+150,loading.width-56,8),
                    .2f+.6f*Mathf.PingPong(Time.unscaledTime*.7f,1f));
                if(theme.Action(new Rect(loading.x+28,loading.y+208,220,42),"BACK"))SetPage(Page.Play);
                return;
            }
            float gap=12f,w=(ContentWidth-gap*3)/4f;
            for(int team=0;team<2;team++)
            {
                float y=218+team*139;
                theme.Label(new Rect(Left,y,ContentWidth,22),team==0?"R35 PORT JUMP SEATS  //  YOUR DROP SQUAD":"INBOUND BOGEY TRANSPORT  //  OPPONENT DROP SQUAD",theme.Small,true);
                for(int row=0;row<MatchSession.TeamSize;row++)
                {
                    int slot=team*MatchSession.TeamSize+row;HeroId hero=OfflineLobbyRoster.At(slot);
                    Rect card=new(Left+row*(w+gap),y+27,w,98);theme.Panel(card);
                    StylizedHeroCard.Draw(new Rect(card.x+8,card.y+7,64,82),hero,FrontEndTheme.Pixel,0,portraitsReady);
                    theme.FitLabel(new Rect(card.x+80,card.y+10,w-90,24),slot==0?"JUMP SEAT 01  •  YOU":$"JUMP SEAT 0{row+1}  •  BOT",theme.Small,true);
                    theme.FitLabel(new Rect(card.x+80,card.y+36,w-90,42),HeroIdentity.NameFor(hero),theme.Body);
                    if(slot==offlineEditingSlot)theme.Frame(card,true);
                    if(GUI.Button(card,GUIContent.none,GUIStyle.none))offlineEditingSlot=slot;
                }
            }
            theme.Label(new Rect(Left,500,ContentWidth,22),offlineEditingSlot==0?"CHOOSE YOUR HERO":"CHOOSE BOT HERO",theme.Small,true);
            LobbyHeroPicker.Draw(theme,new Rect(Left,526,ContentWidth,105),OfflineLobbyRoster.At(offlineEditingSlot),!launching,
                hero=>OfflineLobbyRoster.Available(offlineEditingSlot,hero),hero=>
                {
                    if(!OfflineLobbyRoster.Select(offlineEditingSlot,hero))return;
                    if(offlineEditingSlot==0){selectedHero=(int)hero;PlayerHeroSelection.Select(hero);}
                },offlineEditingSlot==0,portraitsReady);
            float third=(ContentWidth-24)/3;
            if(theme.Action(new Rect(Left,646,third,42),"BACK"))SetPage(Page.Play);
            if(theme.Action(new Rect(Left+third+12,646,third,42),"SHUFFLE BOTS"))
                OfflineLobbyRoster.Begin((HeroId)selectedHero);
            if(theme.Action(new Rect(Left+2*(third+12),646,third,42),"START OFFLINE MATCH",true,
                enabled:!choosingMatchMode&&!launching&&HeroUnlockInventory.Owned((HeroId)selectedHero)))
                _=BeginOfflineMatchAsync();
            theme.Label(new Rect(Left,694,ContentWidth,22),launchMessage.Length>0?launchMessage:
                !portraitsReady?"HERO PORTRAITS STILL PREPARING  /  YOU CAN START THE MATCH":
                ArenaShopCatalog.For(ArenaVariantRuntime.Selected).Name+"  •  "+BotDifficultySettings.Label(BotDifficultySettings.Selected),theme.Small,true);
        }
    }
}
