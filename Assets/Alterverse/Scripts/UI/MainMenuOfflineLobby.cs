using Alterverse.AI;
using Alterverse.Characters;
using Alterverse.Match;
using Alterverse.Multiplayer;
using Alterverse.Shop;
using UnityEngine;

namespace Alterverse.UI
{
    public sealed partial class MainMenuController
    {
        private int offlineEditingSlot;
        private float offlinePortraitWaitAt;
        private const float OfflinePortraitWaitLimit = 8f;
        public static void SelectLobbyHero(HeroId hero)
        {PlayerHeroSelection.Select(hero);if(instance!=null)instance.selectedHero=(int)hero;}

        public static void LaunchImmediateTacticalAiMatch()
        {
            if (instance != null)
                _ = instance.BeginTacticalAiFillMatchAsync();
        }

        private async System.Threading.Tasks.Task BeginTacticalAiFillMatchAsync()
        {
            if (choosingMatchMode || launching) return;
            HeroId hero = OnlinePartyService.Instance != null && OnlinePartyService.Instance.InParty
                ? OnlinePartyService.Instance.LocalHero
                : (HeroId)selectedHero;
            if (!HeroUnlockInventory.Owned(hero))
                hero = HeroId.Aegis;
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
