using System;
using System.Collections.Generic;
using Alterverse.AI;
using Alterverse.Characters;
using Alterverse.Content;
using Alterverse.Match;
using Alterverse.Multiplayer;
using Alterverse.Online;
using Alterverse.Profile;
using Alterverse.Shop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Alterverse.UI
{
    public sealed partial class MainMenuController : MonoBehaviour
    {
        private enum Page { Home, Play, Heroes, Shop, Inventory, Profile, Quests, Leaderboard, Settings, Coop, BattlePass, Clans, Friends }
        private static MainMenuController instance;
        public static bool IsVisible => instance != null && instance.visible && instance.isActiveAndEnabled;
        private static readonly string[] NavigationLabels = { "PLAY", "HEROES", "STORE", "INVENTORY", "BATTLE PASS", "PROFILE", "FRIENDS", "CLANS", "DAILY", "RANKING", "SETTINGS" };
        private static readonly Page[] NavigationPages = { Page.Play, Page.Heroes, Page.Shop, Page.Inventory, Page.BattlePass, Page.Profile, Page.Friends, Page.Clans, Page.Quests, Page.Leaderboard, Page.Settings };
        private static readonly int[] HomeNavigation={0,1,2,3,6};
        private static readonly string[] Roles = { "ASSASSIN", "TANK", "MARKSMAN", "MAGE", "SUPPORT", "BRUISER", "TEMPORAL SKIRMISHER", "TIDAL BRUISER", "FELINE ASSASSIN", "VOID DUELIST", "MECH / SHIELD BREAKER", "SOLAR ARTILLERY MAGE", "GLACIAL VANGUARD TANK" };
        private static readonly string[] RoleDescriptions = {
            "Close the distance. Isolate a vulnerable target, strike, then disengage.",
            "Hold the front. Shield your team and interrupt enemies at close range.",
            "Keep your distance. Deliver sustained fire while allies protect your position.",
            "Control the fight. Place powerful area attacks where enemies want to move.",
            "Keep allies fighting. Heal, shield and slow enemies from the backline.",
            "Win the long fight. Trade at close range with heavy strikes and sustain.",
            "Slip between seconds. Reposition through rifts, control space and strike with chronolight.",
            "Hook an enemy with your anchor. Shield yourself and control fights with a water vortex.",
            "A small cat astronaut. Jet into range, scratch one enemy, then slip away.", "A two-handed greatsword duelist from an unknown galaxy. Longer melee reach, measured damage and timely frontal parries.", "Compact mech: rapid Gatling fire, short grenade arcs and a shield-breaking electrical ultimate.", "Command concentrated solar plasma from the backline. Burn through enemy shields and call down cataclysmic supernova detonations.", "Lead the vanguard with a cryogenic halberd and tower shield. Fortify nearby allies with frost armor and freeze enemy formations solid." };
        private static readonly string[] Strengths = { "BURST / MOBILITY", "PROTECTION / CONTROL", "RANGE / SUSTAINED DAMAGE", "AREA DAMAGE / CONTROL", "HEALING / PROTECTION", "MELEE / ENDURANCE", "MOBILITY / CONTROL", "PULL / AREA CONTROL", "MOBILITY / SINGLE TARGET", "MELEE REACH / PARRY", "GATLING / GRENADES / SHIELD BREAK", "SOLAR BEAM / SHIELD MELT / SUPERNOVA", "ALLY BASTION / FROST CHARGE / FREEZE" };
        private Page page = Page.Home;
        private bool visible = true, launching, coopLaunching, nameRerollBusy, suspended;
        private bool choosingMatchMode;
        private Vector2 heroRosterScroll, dailyQuestScroll;
        private int selectedHero, shopAvatarIndex, battlePassPageStart=1, battlePassPreviewLevel=1, weaponSkinVariant;
        private int playArenaBrowseIndex=-1,mapShopPageStart;
        private bool battlePassPreviewPremium;
        private bool skinShop=true,shardShop,itemShop,weaponShop,mapShop,battlePassShop,heroShop,rouletteShop,cosmeticBusy;
        private float pageChangedAt, launchAt, menuWidth = 1280;
        private bool shopPurchasePending;
        private string profileMessage = "", shopMessage = "", launchMessage = "";
        private string coopInviteCode = "";
        private FrontEndTheme theme;
        private GUIStyle homeLogo,homeSubtitle;
        private bool draggingHeroStage;
        private float lastHeroDragX;
        private MenuCosmicBackdrop backdrop;
        private MenuUniverseBackground cosmicBackground;
        private MenuHeroShowcase showcase;
        private CosmeticCollectionPanel collection;
        private System.Action<int> changeCollectionHero;
        private float master, music, sfx;
        private bool audioDirty;
        private readonly LanguagePicker languagePicker = new LanguagePicker();
        private const float MenuHeight = 720;
        private float Left => (menuWidth - ContentWidth + (page==Page.Home?0:240))*.5f;
        private float ContentWidth => Mathf.Min(1360,menuWidth-(page==Page.Home?64:288));
        private float Right => Left+ContentWidth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (DedicatedServerNetworkRuntime.Requested) return;
            if (FindAnyObjectByType<MainMenuController>() == null) new GameObject("DF_MainMenu").AddComponent<MainMenuController>();
        }
        private void Awake()
        {
            // Headless servers must never initialize profile, video or hero preview UI.
            if (DedicatedServerNetworkRuntime.Requested)
            {
                visible = false;
                enabled = false;
                Destroy(gameObject);
                return;
            }
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            showcase = gameObject.AddComponent<MenuHeroShowcase>();
            cosmicBackground = gameObject.AddComponent<MenuUniverseBackground>();
            changeCollectionHero=ChangeHero;
            PrepareAccountPresentation();
            if(GooglePlayLevelLeaderboard.IsConfigured)GooglePlayLevelLeaderboard.AuthenticateAndSync();
            MatchClock.Set(PauseReason.Menu,true);
        }
        public static void ShowHome()
        {
            // Hide any previous arena camera before exposing the menu's first rendered frame.
            Alterverse.Prototype.PrototypeBootstrap.PrepareTransitionFrame();
            if (instance == null) { new GameObject("DF_MainMenu").AddComponent<MainMenuController>(); return; }
            instance.visible = true; instance.launching = false; instance.coopLaunching=false; instance.ResetSeamlessMatchmaking(); instance.page = Page.Home;
            instance.profileMessage = ""; instance.shopMessage = ""; instance.pageChangedAt = Time.unscaledTime;
            instance.collection?.Invalidate();
            instance.showcase?.InvalidateLoadout();
            instance.gameObject.SetActive(true);
            if(GooglePlayLevelLeaderboard.IsConfigured)GooglePlayLevelLeaderboard.AuthenticateAndSync();
            MatchClock.Set(PauseReason.Menu,true);
        }

        public static void ShowLaunchFailure(string message)
        {
            ShowHome();
            if(instance==null)return;
            instance.page=Page.Play;
            instance.launchMessage=message;
        }

        public static void ShowCoopAfterMatch(string message="")
        {
            Alterverse.Prototype.PrototypeBootstrap.PrepareTransitionFrame();
            if(instance==null)new GameObject("DF_MainMenu").AddComponent<MainMenuController>();
            if(instance==null)return;
            instance.visible=true;instance.launching=false;instance.coopLaunching=false;instance.ResetSeamlessMatchmaking();instance.page=Page.Play;
            instance.nameRerollBusy=false;
            instance.profileMessage="";instance.shopMessage="";instance.launchMessage=message??"";
            instance.pageChangedAt=Time.unscaledTime;
            instance.collection?.Invalidate();instance.showcase?.InvalidateLoadout();
            instance.gameObject.SetActive(true);
            MatchClock.Set(PauseReason.Result,false);
            MatchClock.Set(PauseReason.Menu,true);
        }

        private void OnEnable() { if (visible) MatchClock.Set(PauseReason.Menu,true); }
        private void OnApplicationPause(bool paused)
        {
            suspended = paused;
            if (paused)
            {
                FlushAudio();
                if(launching)
                {
                    launching=false;
                    page=Page.Play;
                    coopLaunching=false;
                }
            }
            if (visible && !CoopAuthority.Active) MatchClock.Set(PauseReason.Menu,true);
        }
        private void OnApplicationFocus(bool focused)
        {
            if(!focused&&launching)
            {
                launching=false;
                page=coopLaunching?Page.Coop:Page.Play;
                coopLaunching=false;
            }
            if (focused && visible) { MatchClock.Set(PauseReason.Menu,true);collection?.Invalidate();showcase?.InvalidateLoadout(); }
        }
        private void OnDisable() { FlushAudio();backdrop?.Dispose();backdrop=null; }
        private void OnDestroy() { collection?.Dispose();backdrop?.Dispose(); if (instance == this) instance = null; }
        private void Update()
        {
            if (!visible || suspended || OnlineMatchLoadingScreen.IsVisible) return;
            // Warm the small lobby portraits only when a roster/party view needs them, and after tab transition settles.
            if (!launching && (page == Page.Coop || choosingMatchMode || OnlinePartyOverlay.IsOpen) && Time.unscaledTime - pageChangedAt > .25f)
                StylizedHeroCard.PrepareRoster();
            if (!PrepareAccountPresentation()) return;
            UpdateReviewPrompt();
            if (ReviewPromptVisible)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    reviewPromptOpen = false;
                return;
            }
            EdgegapOnlineFlow onlineFlow = EdgegapOnlineFlow.Instance;
            if(page==Page.Play&&!OnlinePartyOverlay.IsOpen&&OnlinePartyOverlay.LastError.Length>0)
                launchMessage=OnlinePartyOverlay.LastError;
            if (OnlineServerMode.DedicatedServerEnabled && page == Page.Play && onlineFlow != null &&
                (onlineFlow.Busy || onlineFlow.IsSearching || !string.IsNullOrEmpty(onlineFlow.LastError)))
                launchMessage = onlineFlow.Status;
            UpdateSeamlessMatchmaking();
            bool previewSkin=page==Page.Shop&&skinShop&&!shardShop&&!itemShop&&!weaponShop&&!mapShop&&!battlePassShop&&!heroShop&&!rouletteShop;
            bool previewInventory=page==Page.Inventory&&collection.InventoryPreview;
            bool previewWeapon=page==Page.Shop&&weaponShop;
            bool previewPremiumHero=page==Page.Shop&&heroShop;
            HeroId previewHero=previewPremiumHero?PremiumShopHero:(HeroId)selectedHero;
            showcase.Present(previewHero,
                !launching&&(page==Page.Home||page==Page.Play||page==Page.Heroes||previewSkin||previewWeapon||previewInventory||previewPremiumHero),
                previewSkin?null:previewWeapon?(bool?)false:null,
                previewWeapon?(bool?)true:null,
                previewSkin?(UniversalHeroCosmetic?)collection.Preview(false):previewInventory?(UniversalHeroCosmetic?)collection.Preview(true):null,
                previewWeapon?weaponSkinVariant:(int?)null);
            if (!OnlinePartyOverlay.IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (languagePicker.IsOpen) languagePicker.Close();
                else if (seamlessMatchmaking && !seamlessMatchFound) CancelSeamlessMatchmaking();
                else if (launching) launching = false;
                else SetPage(Page.Home);
            }
            if (launching && Time.unscaledTime-launchAt >= .55f) EnterMatch();
        }
        private void SetPage(Page next)
        {
            if (page == next || launching || seamlessMatchFound) return;
            if (seamlessMatchmaking && next != Page.Coop) ResetSeamlessMatchmaking();
            FlushAudio(); languagePicker.Close(); page = next; pageChangedAt = Time.unscaledTime;
            profileMessage = ""; shopMessage = ""; GUI.FocusControl(null);
            confirmRoute=confirmPlayer=confirmLabel=null;
            if(next==Page.Leaderboard)requestedRankingTab=-1;
            if(next==Page.Clans || next==Page.Friends)SocialService.Instance?.Load("/social/state");
        }
        private void OnGUI()
        {
            if (!visible || OnlineMatchLoadingScreen.IsVisible) return;
            Matrix4x4 oldMatrix = GUI.matrix; Color oldColor = GUI.color; bool oldEnabled = GUI.enabled;
            try
            {
                GUI.color = Color.white; GUI.enabled = !launching;
                backdrop ??= new MenuCosmicBackdrop();
                backdrop.Draw(new Rect(0,0,Screen.width,Screen.height),cosmicBackground?.Image);
                if (!ReviewPromptVisible && OnlinePartyOverlay.IsOpen)
                {
                    OnlinePartyOverlay.DrawFromMenu();
                    return;
                }
                if (RankedPanel.Visible) return;
                Rect safe = Screen.safeArea;
                if (safe.width <= 0 || safe.height <= 0) return;
                float scale = Mathf.Min(safe.height/MenuHeight,safe.width/1500f);
                menuWidth = safe.width/scale;
                float y = Screen.height-safe.yMax+(safe.height-MenuHeight*scale)*.5f;
                GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x,y,0),Quaternion.identity,Vector3.one*scale);
                theme ??= new FrontEndTheme();
                Color activeHeroAccent = Alterverse.Visuals.StylizedArtDirection.HeroAccent((HeroId)selectedHero);
                Vector2 pointerPos = Event.current != null ? Event.current.mousePosition : new Vector2(menuWidth * .5f, MenuHeight * .5f);
                Vector2 pointerNorm = new Vector2(
                    Mathf.Clamp((pointerPos.x / Mathf.Max(1f, menuWidth)) * 2f - 1f + (showcase != null ? showcase.UserYawOffset / 90f : 0f), -1f, 1f),
                    Mathf.Clamp((pointerPos.y / MenuHeight) * 2f - 1f, -1f, 1f));
                DimensionUiMotif.DrawCosmicParallaxOverlay(new Rect(0, 0, menuWidth, MenuHeight), Texture2D.whiteTexture, activeHeroAccent, Time.unscaledTime, pointerNorm);
                if (page == Page.Play || page == Page.Coop)
                    DimensionUiMotif.DrawDropshipBayAtmosphere(new Rect(0, 0, menuWidth, MenuHeight), Texture2D.whiteTexture, activeHeroAccent, Time.unscaledTime, page == Page.Coop);
                if (!PrepareAccountPresentation()) { DrawAccountStartup(); return; }
                if (ReviewPromptVisible) { DrawReviewPrompt(); return; }
                if (launching) { DrawLaunch(); return; }
                bool choosingLanguage = languagePicker.IsOpen;
                if (choosingLanguage) GUI.enabled = false;
                // Keep the same backdrop brightness on Home and every menu page.
                // A page-wide scrim and alpha reveal made navigation change the artwork
                // and control contrast; individual panels already provide their own surface.
                if(page != Page.Home) DrawNavigation();
                GUI.color = Color.white;
                if(shopPurchasePending)
                {shopMessage=PaidShardCommerce.Instance?.Status??shopMessage;if(!PaidShardCommerce.Spending)shopPurchasePending=false;}
                switch (page)
                {
                    case Page.Home: DrawHome(); break;
                    case Page.Play: DrawPlay(); break;
                    case Page.Heroes: DrawHeroes(); break;
                    case Page.Shop: DrawShop(); break;
                    case Page.BattlePass: Heading("Battle Pass","Play matches. Unlock seasonal rewards. Claim your progress."); DrawBattlePassShop(); break;
                    case Page.Inventory: DrawInventory(); break;
                    case Page.Profile: DrawProfile(); break;
                    case Page.Friends: DrawFriends(); break;
                    case Page.Quests: DrawQuests(); break;
                    case Page.Leaderboard: DrawLeaderboard(); break;
                    case Page.Settings: DrawSettings(); break;
                    case Page.Coop: DrawCoop(); break;
                    case Page.Clans: DrawClans(); break;
                    default: DrawPlay(); break;
                }
                if (choosingLanguage)
                {
                    GUI.enabled = true;
                    languagePicker.Draw(theme, new Rect(0, 0, menuWidth, MenuHeight));
                }
            }
            finally { GUI.matrix = oldMatrix; GUI.color = oldColor; GUI.enabled = oldEnabled; }
        }
        private void DrawNavigation()
        {
            float rail=Left-232;
            theme.FitLabel(new Rect(rail,26,208,35),"DIMENSIONS",theme.Heading);
            theme.Label(new Rect(rail,61,208,27),"F  R  O  N  T",theme.Small,true);
            FrontEndTheme.Fill(new Rect(rail+218,26,1,660),new Color(.53f,.64f,.75f,.22f));
            if(theme.Navigation(new Rect(rail,110,202,42),GameLanguage.Text("HOME"),0,selected:page==Page.Home))SetPage(Page.Home);
            for(int i=0;i<NavigationLabels.Length;i++)
                if(theme.Navigation(new Rect(rail,162+i*48,202,42),GameLanguage.Text(NavigationLabels[i]),NavigationIcon(NavigationPages[i]),
                    primary:i==0,selected:page==NavigationPages[i]))SetPage(NavigationPages[i]);
            float headerWidth=ContentWidth-448-(DiscordClickReward.Claimed?0:252);
            string pageHeader=page==Page.Coop&&!OnlineServerMode.DedicatedServerEnabled?"MATCHMAKING":page.ToString().ToUpperInvariant();
            theme.FitLabel(new Rect(Left,25,headerWidth,30),"COMMAND DECK  /  "+pageHeader,theme.Heading);
            theme.Label(new Rect(Left,57,headerWidth,22),$"LEVEL {PlayerExperience.Level}",theme.Small,true);
            DrawDiscordButton(new Rect(Right-432f,29f,140f,38f));
            DrawShardWallet(new Rect(Right-280,20,280,56));
            FrontEndTheme.Fill(new Rect(Left,85,ContentWidth,1),new Color(.75f,.65f,.47f,.50f));
        }
        private const string DiscordInviteUrl = "https://discord.gg/52WYQMHqy";
        private void DrawDiscordButton(Rect rect)
        {
            bool hovered=rect.Contains(Event.current.mousePosition);
            if(theme.Navigation(rect,"DISCORD",11))
            {
                try { DiscordClickReward.TryGrant(); }
                catch (Exception ex) { Debug.LogWarning("DIMENSIONS FRONT: Discord click reward could not be saved: "+ex.Message); }
                Application.OpenURL(DiscordInviteUrl);
            }
            if(!DiscordClickReward.Claimed)
            {
                Rect offer=new Rect(rect.x-252f,rect.y,244f,rect.height);
                theme.Panel(offer);
                theme.FitLabel(new Rect(offer.x+8f,offer.y,offer.width-36f,offer.height),
                    "JOIN AND EARN 5 SHARDS",theme.Small);
                // Draw the arrow as geometry so it works with every localized font.
                Color arrow=new Color(.49f,.60f,1f,1f);
                float tip=offer.xMax-9f,mid=offer.center.y;
                FrontEndTheme.Fill(new Rect(tip-15f,mid-1f,14f,2f),arrow);
                for(int step=0;step<5;step++)
                {
                    FrontEndTheme.Fill(new Rect(tip-step,mid-step,2f,2f),arrow);
                    FrontEndTheme.Fill(new Rect(tip-step,mid+step-1f,2f,2f),arrow);
                }
            }
            Color blurple=new Color(.35f,.40f,.95f,hovered?.95f:.72f);
            FrontEndTheme.Fill(new Rect(rect.x+1f,rect.y+8f,2f,rect.height-16f),blurple);
            if(hovered)
                DimensionUiMotif.DrawCornerCuts(rect,Texture2D.whiteTexture,blurple);
        }
        private void DrawShardWallet(Rect rect)
        {
            theme.Panel(rect);
            ShardShopVisualOverlay.DrawWallet(rect,PlayerWallet.Balance);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))OpenShardStore();
        }
        private static int NavigationIcon(Page target) => target switch
        {
            Page.Play=>1, Page.Heroes=>2, Page.Shop=>3, Page.Inventory=>4,
            Page.Profile=>5, Page.Quests=>6, Page.Leaderboard=>7, Page.Settings=>8,
            Page.BattlePass=>9, Page.Clans=>10, Page.Friends=>5, _=>0
        };

        private void Heading(string title, string description)
        {
            theme.Label(new Rect(Left,110,ContentWidth,52),title,theme.Title);
            theme.Label(new Rect(Left,166,ContentWidth,30),description,theme.Body,true);
        }
        private string HeroName => HeroIdentity.NameFor((HeroId)selectedHero);

        private string ArenaBrowseStatus(ArenaVariant arena,bool owned,bool selected)
        {
            if(selected)return "SELECTED FOR NEXT MATCH";
            if(owned)return "FREE  •  TAP ARENA TO SELECT";
            ArenaShopItem item=ArenaShopCatalog.For(arena);
            return item.Price>0?$"LOCKED  •  {item.Price} SHARDS IN STORE":"FREE  •  TAP ARENA TO SELECT";
        }

        private void HandleHeroStageDrag(Rect stageRect)
        {
            Event ev = Event.current;
            if (ev == null) return;
            if (ev.type == EventType.MouseDown && stageRect.Contains(ev.mousePosition))
            {
                draggingHeroStage = true;
                lastHeroDragX = ev.mousePosition.x;
                ev.Use();
            }
            else if (draggingHeroStage && ev.type == EventType.MouseDrag)
            {
                float dx = ev.mousePosition.x - lastHeroDragX;
                lastHeroDragX = ev.mousePosition.x;
                showcase?.AddUserYaw(-dx * .85f);
                ev.Use();
            }
            else if (draggingHeroStage && (ev.type == EventType.MouseUp || ev.type == EventType.Ignore))
            {
                draggingHeroStage = false;
            }
        }

        private void DrawPortrait(Rect rect)
        {
            Color accent=Alterverse.Visuals.StylizedArtDirection.HeroAccent((HeroId)selectedHero);
            float pulse=showcase!=null?showcase.SwitchPulse:0f;
            float yaw=showcase!=null?showcase.UserYawOffset:0f;
            if(showcase!=null)
            {
                showcase.DrawPreviewWithBackdropEffect(rect,local=>
                    DimensionUiMotif.DrawDimensionalRiftStage(local,Texture2D.whiteTexture,accent,Time.unscaledTime,pulse,yaw));
            }
            DimensionUiMotif.DrawCornerCuts(rect,Texture2D.whiteTexture,Color.Lerp(accent,Color.white,pulse*.45f));
            FrontEndTheme.Fill(new Rect(rect.x+rect.width*.18f,rect.yMax-10,rect.width*.64f,2),new Color(accent.r,accent.g,accent.b,.62f+pulse*.28f));
            HandleHeroStageDrag(rect);
        }

        private void DrawHome()
        {
            // Home is split into a generous navigation rail on the left and a branded
            // hero/showcase area on the right. Keep all geometry in the existing 1500x720
            // menu coordinate system so safe-area scaling remains unchanged.
            // Use the full left-hand area as a two-column navigation grid.
            // Button actions remain the same; only their hit rectangles change.
            float navWidth = Mathf.Min(600f, ContentWidth * .40f);
            float brandX = Left + navWidth + 34f;
            float heroX = Left + ContentWidth * .62f;
            Rect heroStageRect = HomeHeroPreviewRect(heroX);
            Color heroAccent = Alterverse.Visuals.StylizedArtDirection.HeroAccent((HeroId)selectedHero);
            DimensionUiMotif.DrawDimensionalRiftStage(heroStageRect, Texture2D.whiteTexture, heroAccent, Time.unscaledTime,
                showcase != null ? showcase.SwitchPulse : 0f, showcase != null ? showcase.UserYawOffset : 0f);
            // Render the actual selected loadout over the environment, without an opaque card.
            if (showcase?.Image != null)
                GUI.DrawTexture(heroStageRect, showcase.Image, ScaleMode.ScaleToFit, true);
            HandleHeroStageDrag(heroStageRect);

            // Move the game wordmark away from the navigation rail and give it a clear
            // dedicated brand area on the upper-right half of the home screen.
            homeLogo ??= new GUIStyle(theme.Title) { fontSize = 62, fontStyle = FontStyle.Normal };
            float brandWidth = Mathf.Min(390f, ContentWidth * .34f);
            theme.FitLabel(new Rect(brandX, 34f, brandWidth, 76f), "DIMENSIONS", homeLogo);
            if (homeSubtitle == null)
            {
                homeSubtitle = new GUIStyle(theme.Heading);
                homeSubtitle.normal.textColor = FrontEndTheme.Accent;
            }
            theme.Label(new Rect(brandX + 4f, 104f, 360f, 36f), "F  R  O  N  T", homeSubtitle);
            DimensionUiMotif.DrawHeaderLine(new Rect(brandX + 4f, 142f, 268f, 2f),
                Texture2D.whiteTexture, heroAccent, FrontEndTheme.Accent, Time.unscaledTime);
            float brandTaglineWidth = Mathf.Max(220f, heroX - brandX - 70f);
            theme.FitLabel(new Rect(brandX + 4f, 150f, brandTaglineWidth, 24f),
                "BEYOND BORDERS. HIGHER HORIZONS.", theme.Small, true);

            Rect profile = new Rect(Right - 280f, 24f, 280f, 70f);
            theme.Panel(profile);
            AvatarBadgeRenderer.Draw(new Rect(profile.x + 12f, profile.y + 12f, 44f, 44f),
                PlayerProfile.Avatar, Texture2D.whiteTexture, Time.unscaledTime);
            theme.FitLabel(new Rect(profile.x + 68f, profile.y + 8f, 196f, 25f),
                PlayerProfile.PlayerName, theme.Body);
            theme.Label(new Rect(profile.x + 68f, profile.y + 32f, 196f, 23f),
                $"LEVEL {PlayerExperience.Level}", theme.Small, true);
            theme.Progress(new Rect(profile.x + 68f, profile.y + 60f, 194f, 3f),
                PlayerExperience.LevelProgress);
            if (GUI.Button(profile, GUIContent.none, GUIStyle.none)) SetPage(Page.Profile);
            DrawShardWallet(new Rect(profile.x - 292f, profile.y, 280f, profile.height));
            DrawDiscordButton(new Rect(profile.xMax - 148f, profile.yMax + 8f, 148f, 38f));

            // Five primary destinations fill the left area in a two-column grid.
            // The same NavigationPages callbacks are preserved for every button.
            int[] homeNavigation = HomeNavigation;
            const float navTop = 178f;
            const float navHeight = 70f;
            const float navColumnGap = 18f;
            const float navRowGap = 14f;
            float navColumnWidth = (navWidth - 10f - navColumnGap) * .5f;
            FrontEndTheme.Fill(new Rect(Left, navTop - 12f, navWidth, 3f),
                new Color(.66f, .75f, .84f, .45f));
            for (int index = 0; index < homeNavigation.Length; index++)
            {
                int i = homeNavigation[index];
                int column = index % 2;
                int row = index / 2;
                float navX = Left + 10f + column * (navColumnWidth + navColumnGap);
                float navY = navTop + row * (navHeight + navRowGap);
                Rect navRect = new Rect(navX, navY, navColumnWidth, navHeight);
                if (theme.Navigation(navRect, GameLanguage.Text(NavigationLabels[i]),
                    NavigationIcon(NavigationPages[i]), primary: index == 0))
                    SetPage(NavigationPages[i]);
                if (index == 0)
                    DimensionUiMotif.DrawButtonShimmer(navRect, Texture2D.whiteTexture,
                        FrontEndTheme.Accent, Time.unscaledTime,
                        navRect.Contains(Event.current.mousePosition));
            }

            // The product message sits beside navigation, while the selected hero remains
            // the visual centrepiece and its caption stays attached to the preview stage.
            float textX = brandX;
            float textWidth = Mathf.Max(250f, heroX - textX - 70f);
            theme.FitLabel(new Rect(textX, 214f, textWidth, 30f),
                "CHOOSE. DEPLOY. CONQUER.", homeSubtitle);
            theme.Label(new Rect(textX, 252f, textWidth, 84f),
                "TWO REALITIES.\nONE FRONT.", theme.Title);
            theme.Label(new Rect(textX, 342f, Mathf.Max(220f, textWidth - 12f), 68f),
                "Choose your hero. Fight alongside your team. Claim the Hotzone and break the enemy core.",
                theme.Body, true);

            DrawHomeHeroSpotlightCaption(heroAccent);

            SyncHomeBannerBlockState();
            const float blockerW = 176f;
            const float blockerGap = 8f;
            float footerWidth = ContentWidth * .66f;
            if (HomeAdvertisingActive)
                footerWidth = Mathf.Min(footerWidth,
                    HomeBannerMenuRect.x - blockerW - blockerGap - Left - 14f);
            float cardWidth = Mathf.Min(232f, (footerWidth - 24f) / 3f);
            DrawHomeCard(new Rect(Left, 542f, cardWidth, 126f),
                "01  /  DEPLOYMENT", "ENTER THE FRONT", Page.Play);
            DrawHomeCard(new Rect(Left + cardWidth + 12f, 542f, cardWidth, 126f),
                "02  /  SEASON REWARDS", "BATTLE PASS", Page.BattlePass);
            DrawHomeCard(new Rect(Left + (cardWidth + 12f) * 2f, 542f, cardWidth, 126f),
                "03  /  DAILY OBJECTIVES", "MISSIONS", Page.Quests);
            if (theme.Navigation(new Rect(Left, 672f, cardWidth, 44f),
                GameLanguage.Text("RANKING"), NavigationIcon(Page.Leaderboard)))
                SetPage(Page.Leaderboard);
            if (theme.Navigation(new Rect(Left + cardWidth + 12f, 672f, cardWidth, 44f),
                GameLanguage.Text("SETTINGS"), NavigationIcon(Page.Settings)))
                SetPage(Page.Settings);
            if (theme.Navigation(new Rect(Left + (cardWidth + 12f) * 2f, 672f, cardWidth, 44f),
                GameLanguage.Text("CLANS"), NavigationIcon(Page.Clans)))
                SetPage(Page.Clans);
            DrawHomeNews();
            DrawHomeAdvertising();
            if (HomeAdvertisingActive)
                DrawHomeBannerBlocker(blockerW, blockerGap);
        }

        private static void SyncHomeBannerBlockState()
        {
            // Migrate the old string flag once. The profile value is an integer;
            // writing a string under the same PlayerPrefs key erased it offline.
            bool legacyBlocked=PlayerPrefs.GetString(BannerBlockedPrefKey,"")=="1";
            if(!legacyBlocked)return;
            if(AccountProfilePrefs.GetInt(BannerBlockedPrefKey,0)!=1)
                AccountProfilePrefs.SetInt(BannerBlockedPrefKey,1);
            if(AccountProfilePrefs.Attached)PlayerPrefs.DeleteKey(BannerBlockedPrefKey);
            AccountProfilePrefs.Save();
        }

        private void DrawHomeBannerBlocker(float blockerW,float blockerGap)
        {
            Rect bannerRect=HomeBannerMenuRect;
            float cardH=Mathf.Max(104f,bannerRect.height);
            float cardY=bannerRect.yMax-cardH;
            Rect card=new Rect(bannerRect.x-blockerW-blockerGap,cardY,blockerW,cardH);
            Color goldAccent=new Color(1f,.78f,.22f,1f);
            theme.Panel(card);
            FrontEndTheme.Fill(new Rect(card.x+8f,card.y+1f,card.width-16f,2f),goldAccent);
            DimensionUiMotif.DrawCornerCuts(card,Texture2D.whiteTexture,goldAccent);
            theme.FitLabel(new Rect(card.x+8f,card.y+6f,card.width-16f,20f),"AD BLOCKER",theme.Small,true);
            theme.FitLabel(new Rect(card.x+8f,card.y+24f,card.width-16f,26f),"BLOCK BANNER",theme.Heading);
            theme.FitLabel(new Rect(card.x+8f,card.y+48f,card.width-16f,20f),"PERMANENT • HOME",theme.Small,true);
            bool affordable=PlayerWallet.CanAfford(BannerBlockPrice);
            string actionLabel=affordable?$"{BannerBlockPrice} SHARDS":$"NEED {BannerBlockPrice} SHARDS";
            Rect btnRect=new Rect(card.x+6f,card.yMax-34f,card.width-12f,28f);
            if(ShardPurchaseAction(btnRect,actionLabel,BannerBlockPrice,primary:true,enabled:!PaidShardCommerce.Spending))
                PurchaseHomeBannerBlock();
        }

        private static void PurchaseHomeBannerBlock()
        {
            if(IsHomeBannerBlocked||!PlayerWallet.CanAfford(BannerBlockPrice)) return;
            ProfileTransaction.Recover();
            if(IsHomeBannerBlocked||!PlayerWallet.CanAfford(BannerBlockPrice)) return;
            if(PlayerWallet.EarnedBalance>=BannerBlockPrice)
            {
                ProfileTransaction.Commit(
                    new ProfileTransaction.Write("DF_Shards",PlayerWallet.EarnedBalance-BannerBlockPrice),
                    new ProfileTransaction.Write(BannerBlockedPrefKey,1));
            }
            else if(PlayerWallet.TrySpend(BannerBlockPrice))
            {
                AccountProfilePrefs.SetInt(BannerBlockedPrefKey,1);
                AccountProfilePrefs.Save();
            }
            else
            {
                return;
            }
            Alterverse.Audio.DimensionAudio.Play(Alterverse.Audio.DimensionSound.Purchase,.72f);
        }

        private void DrawHomeHeroSpotlightCaption(Color heroAccent)
        {
            float cx=HomeHeroCaptionX,cy=HomeHeroCaptionY,cw=HomeHeroCaptionWidth;
            FrontEndTheme.Fill(new Rect(cx,cy-6f,Mathf.Min(72f,cw*.45f),2f),heroAccent);
            float arrowW=28f,arrowH=28f;
            bool showArrows=cw>=170f;
            float labelW=showArrows?cw-66f:cw;
            theme.FitLabel(new Rect(cx,cy,labelW,35f),HeroName,theme.Heading);
            theme.FitLabel(new Rect(cx,cy+36f,cw,20f),Roles[selectedHero]+"  •  DRAG TO ROTATE",theme.Small,true);
            if(showArrows)
            {
                if(theme.Action(new Rect(cx+cw-60f,cy+3f,arrowW,arrowH),"<"))
                    ChangeHero((selectedHero-1+HeroIdentity.HeroCount)%HeroIdentity.HeroCount);
                if(theme.Action(new Rect(cx+cw-28f,cy+3f,arrowW,arrowH),">"))
                    ChangeHero((selectedHero+1)%HeroIdentity.HeroCount);
            }
        }

        private static void HomeQuestSummary(out float fraction,out string badgeText,out bool claimReady)
        {
            int total=PlayerChallengeContent.Daily.Length;
            int completed=0;
            claimReady=LoginStreakProgress.CanClaimToday && !LoginStreakProgress.ReceivedToday;
            float progressSum=0f;
            for(int i=0;i<total;i++)
            {
                int p=DailyQuestProgress.Progress(i),t=Mathf.Max(1,DailyQuestProgress.Target(i));
                float f=Mathf.Clamp01(p/(float)t);
                progressSum+=f;
                if(p>=t)
                {
                    completed++;
                    if(!DailyQuestProgress.Claimed(i))claimReady=true;
                }
            }
            fraction=total>0?Mathf.Clamp01(progressSum/total):0f;
            badgeText=claimReady?"CLAIM READY":$"{completed}/{total} DONE";
        }

        private void DrawHomeCard(Rect rect,string eyebrow,string title,Page target)
        {
            bool hovered=rect.Contains(Event.current.mousePosition);
            Rect drawRect=hovered?new Rect(rect.x,rect.y-2f,rect.width,rect.height):rect;
            theme.Panel(drawRect);
            backdrop.DrawCard(new Rect(drawRect.x+1,drawRect.y+1,drawRect.width-2,drawRect.height-2),target==Page.Play?0:target==Page.BattlePass?1:2);
            FrontEndTheme.Fill(new Rect(drawRect.x+1,drawRect.yMax-54,drawRect.width-2,53),new Color(.018f,.028f,.043f,.95f));
            theme.Frame(drawRect,hovered);

            Color cardAccent=FrontEndTheme.Accent;
            string badgeText=null;
            Color badgeColor=FrontEndTheme.Accent;
            float cardProgress=-1f;

            if(target==Page.Play)
            {
                ArenaShopItem arenaItem=ArenaShopCatalog.For(ArenaVariantRuntime.Selected);
                cardAccent=ArenaVariantRuntime.ShuffleEnabled?FrontEndTheme.Positive:new Color(arenaItem.Accent.r,arenaItem.Accent.g,arenaItem.Accent.b,1f);
                badgeText="4v4 LIVE";
                badgeColor=FrontEndTheme.Positive;
                cardProgress=1f;
                DimensionUiMotif.DrawButtonShimmer(drawRect,Texture2D.whiteTexture,cardAccent,Time.unscaledTime,hovered);
            }
            else if(target==Page.BattlePass)
            {
                int claimable=BattlePassProgress.AvailableClaimCount();
                cardAccent=new Color(1f,.76f,.38f,1f);
                badgeText=claimable>0?$"CLAIM ×{claimable}":$"LVL {BattlePassProgress.Level}/{BattlePassProgress.MaxLevel}";
                badgeColor=claimable>0?FrontEndTheme.Positive:cardAccent;
                cardProgress=BattlePassProgress.LevelProgress;
                if(hovered||claimable>0)DimensionUiMotif.DrawCornerCuts(drawRect,Texture2D.whiteTexture,badgeColor);
            }
            else if(target==Page.Quests)
            {
                HomeQuestSummary(out cardProgress,out badgeText,out bool ready);
                cardAccent=ready?FrontEndTheme.Positive:new Color(.38f,.86f,1f,1f);
                badgeColor=cardAccent;
                if(hovered||ready)DimensionUiMotif.DrawCornerCuts(drawRect,Texture2D.whiteTexture,badgeColor);
            }

            if(!string.IsNullOrEmpty(badgeText)&&drawRect.width>=140f)
            {
                float bw=Mathf.Min(108f,drawRect.width-20f);
                Rect badgeRect=new Rect(drawRect.xMax-bw-8f,drawRect.y+8f,bw,22f);
                FrontEndTheme.Fill(badgeRect,new Color(.015f,.024f,.038f,.88f));
                theme.StatusBadge(badgeRect,badgeText,badgeColor);
            }

            FrontEndTheme.Fill(new Rect(drawRect.x+14,drawRect.yMax-53,hovered?48:28,2),cardAccent);
            theme.FitLabel(new Rect(drawRect.x+14,drawRect.yMax-49,drawRect.width-28,19),eyebrow,theme.Small,true);
            theme.FitLabel(new Rect(drawRect.x+14,drawRect.yMax-30,drawRect.width-28,23),title,theme.Heading);
            if(cardProgress>=0f)
                theme.Progress(new Rect(drawRect.x+14,drawRect.yMax-5,drawRect.width-28,3),cardProgress);
            if(GUI.Button(drawRect,GUIContent.none,GUIStyle.none))
            {
                Alterverse.Audio.UiSoundRouter.Confirm();
                SetPage(target);
            }
        }
        private void DrawPlay()
        {
            Color iceBlue=DimensionUiMotif.FuiIceBlue;
            Color thermalOrange=DimensionUiMotif.FuiThermalOrange;
            Texture2D pixel=FrontEndTheme.Pixel;
            float now=Time.unscaledTime;

            Heading("R35 Dropship Bay","Board the R35 troop transport, lock in your hero and target sector, and fly to the Front.");
            DimensionUiMotif.DrawFuiCompassTape(new Rect(Left+ContentWidth*.32f,118f,ContentWidth*.36f,14f),pixel,iceBlue,thermalOrange,now);

            float w = ContentWidth*.52f;
            Rect playCard = new Rect(Left,214,w,394);
            theme.Panel(playCard);
            DimensionUiMotif.DrawFuiModuleFrame(playCard,pixel,iceBlue,176f);
            theme.Label(new Rect(Left+10,215,168,16),"SYS // R35 FLIGHT DECK",theme.Small,false);

            theme.StatusBadge(new Rect(Left+28,236,196,24),"ULTRACENTER  •  READY",iceBlue);
            theme.StatusBadge(new Rect(Left+w-192,236,164,24),"TARGET: FRONT",thermalOrange);
            theme.Label(new Rect(Left+28,262,w-140,42),"MATCH 4v4",theme.Title);
            theme.Label(new Rect(Left+28,304,w-140,44),"Aboard the R35 Insertion Transport.\nFour versus four. Two lanes. Fly out and break the enemy Reality Core.",theme.Body,true);

            // Embedded Top-Down Spacecraft FUI Radar Scope on top-right of the command card
            DimensionUiMotif.DrawFuiRadarScope(new Rect(Left+w-102f,264f,74f,74f),pixel,iceBlue,thermalOrange,now);

            float lobbyButtonWidth=w-56;
            if(theme.Action(new Rect(Left+28,354,lobbyButtonWidth,32),"INVITE TO GAME",true,enabled:!GameInviteShare.Busy))
                _=GameInviteShare.ShareAsync();
            BattleItemType equippedItem=BattleItemInventory.Equipped;
            theme.Label(new Rect(Left+28,396,w-56,18),equippedItem==BattleItemType.None?"BATTLE ITEM  /  NONE":$"BATTLE ITEM  /  {BattleItemInventory.Name(equippedItem)}  ×{BattleItemInventory.Count(equippedItem)}",theme.Small,true);
            HeroId deploymentHero=(HeroId)selectedHero;
            theme.Label(new Rect(Left+28,418,w-56,18),WeaponSkinInventory.Equipped(deploymentHero)?$"WEAPON  /  {WeaponSkinCatalog.For(deploymentHero,WeaponSkinInventory.EquippedVariant(deploymentHero)).Name}":deploymentHero==HeroId.Veyr?"WEAPON  /  SHADOW STEEL":deploymentHero==HeroId.Traveler?"WEAPON  /  PLANET FLUX":"WEAPON  /  ORIGINAL",theme.Small,true);

            theme.Label(new Rect(Left+28,448,w-200,20),"TELEMETRY  /  HDG 015° N  •  MACH 4.2 CRUISE",theme.Small,true);
            DimensionUiMotif.DrawFuiWaveform(new Rect(Left+w-172f,442f,144f,32f),iceBlue);
            theme.Progress(new Rect(Left+28,482,w-56,3),1);
            theme.Label(new Rect(Left+28,520,w-230,20),"ARENA  //  TOPOGRAPHIC TARGET SECTOR",theme.Small,true);
            bool arenaShuffle=ArenaVariantRuntime.ShuffleEnabled;
            if(theme.Action(new Rect(Left+w-194,514,166,28),arenaShuffle?"SHUFFLE  ON":"SHUFFLE",selected:arenaShuffle))
            {
                ArenaVariantRuntime.SetShuffleEnabled(!arenaShuffle);
                arenaShuffle=!arenaShuffle;
                launchMessage=arenaShuffle?"Arena shuffle enabled.":"Arena shuffle disabled.";
            }
            ArenaVariant selectedArena=ArenaVariantRuntime.Selected;
            int arenaCount=ArenaShopCatalog.Items.Length;
            if(arenaCount>0)
            {
                if(playArenaBrowseIndex<0||playArenaBrowseIndex>=arenaCount)
                    playArenaBrowseIndex=ArenaShopCatalog.IndexOf(selectedArena);

                float arrowW=46f,selectorGap=8f;
                float selectorX=Left+28f,selectorW=w-56f;
                if(theme.Action(new Rect(selectorX,544,arrowW,44),"<",enabled:arenaCount>1))
                {
                    playArenaBrowseIndex=(playArenaBrowseIndex-1+arenaCount)%arenaCount;
                    ArenaShopItem target=ArenaShopCatalog.Items[playArenaBrowseIndex];
                    if(!arenaShuffle&&ArenaUnlockInventory.Owned(target.Variant))
                    {
                        ArenaVariantRuntime.Select(target.Variant);
                        selectedArena=target.Variant;
                    }
                    launchMessage="";
                }

                ArenaShopItem browsed=ArenaShopCatalog.Items[playArenaBrowseIndex];
                bool owned=ArenaUnlockInventory.Owned(browsed.Variant);
                bool selectedNow=selectedArena==browsed.Variant;
                float centerX=selectorX+arrowW+selectorGap;
                float centerW=selectorW-arrowW*2-selectorGap*2;
                string arenaLabel=$"{playArenaBrowseIndex+1} / {arenaCount}   •   {browsed.Name}";
                if(theme.Action(new Rect(centerX,544,centerW,44),arenaLabel,selected:selectedNow,enabled:owned))
                {
                    ArenaVariantRuntime.Select(browsed.Variant);
                    selectedArena=browsed.Variant;
                    launchMessage="";
                }
                FrontEndTheme.Fill(new Rect(centerX+16,584,centerW-32,3),selectedNow?thermalOrange:iceBlue);

                if(theme.Action(new Rect(selectorX+selectorW-arrowW,544,arrowW,44),">",enabled:arenaCount>1))
                {
                    playArenaBrowseIndex=(playArenaBrowseIndex+1)%arenaCount;
                    ArenaShopItem target=ArenaShopCatalog.Items[playArenaBrowseIndex];
                    if(!arenaShuffle&&ArenaUnlockInventory.Owned(target.Variant))
                    {
                        ArenaVariantRuntime.Select(target.Variant);
                        selectedArena=target.Variant;
                    }
                    launchMessage="";
                }

                browsed=ArenaShopCatalog.Items[playArenaBrowseIndex];
                owned=ArenaUnlockInventory.Owned(browsed.Variant);
                selectedNow=selectedArena==browsed.Variant;
                theme.Center(new Rect(selectorX,590,selectorW,18),arenaShuffle
                    ?"SHUFFLE ON  •  RANDOM OWNED ARENA EACH MATCH"
                    :ArenaBrowseStatus(browsed.Variant,owned,selectedNow));
            }

            bool heroReleaseLocked = !HeroUnlockCatalog.Released(deploymentHero);
            bool matchButtonsEnabled = AccountServerBootstrap.CloudProfileReady &&
                !choosingMatchMode && !OnlinePlanHandshake.Preparing && !seamlessMatchmaking &&
                !RankedPanel.Visible && RankedService.Instance?.Searching != true && RankedService.Instance?.Busy != true &&
                (EdgegapOnlineFlow.Instance == null || !EdgegapOnlineFlow.Instance.Busy) &&
                (OnlinePartyService.Instance == null || !OnlinePartyService.Instance.Busy) &&
                (CoopLobbyService.Instance == null || !CoopLobbyService.Instance.Busy);

            if (OnlineServerMode.DedicatedServerEnabled)
            {
                const float matchButtonGap = 8f;
                float matchButtonWidth = (w - matchButtonGap * 2) / 3f;
                Rect onlineBtnRect = new Rect(Left,620,matchButtonWidth,58);
                Rect rankedBtnRect = new Rect(Left+matchButtonWidth+matchButtonGap,620,matchButtonWidth,58);
                Rect offlineBtnRect = new Rect(Left+2*(matchButtonWidth+matchButtonGap),620,matchButtonWidth,58);
                if (theme.Action(onlineBtnRect,"Play Online",true,
                    enabled:matchButtonsEnabled,locked:heroReleaseLocked)) _ = BeginOnlineMatchmakingAsync();
                if (matchButtonsEnabled && !heroReleaseLocked)
                    DimensionUiMotif.DrawButtonShimmer(onlineBtnRect,Texture2D.whiteTexture,iceBlue,Time.unscaledTime,onlineBtnRect.Contains(Event.current.mousePosition));
                if (theme.Action(rankedBtnRect,"Ranked",true,
                    enabled:matchButtonsEnabled && HeroUnlockInventory.Owned((HeroId)selectedHero),locked:heroReleaseLocked || !RankedAvailability.Enabled))
                { PlayerHeroSelection.Select((HeroId)selectedHero); RankedPanel.Show(); }
                if (theme.Action(offlineBtnRect,"Play Offline",primary:true,
                    enabled:matchButtonsEnabled,locked:heroReleaseLocked)) OpenOfflineLobby();
                if (matchButtonsEnabled && !heroReleaseLocked)
                    DimensionUiMotif.DrawButtonShimmer(offlineBtnRect,Texture2D.whiteTexture,thermalOrange,Time.unscaledTime+1.2f,offlineBtnRect.Contains(Event.current.mousePosition));
            }
            else
            {
                const float matchButtonGap = 12f;
                float matchButtonWidth = (w - matchButtonGap) * .5f;
                Rect playGameBtnRect = new Rect(Left,620,matchButtonWidth,58);
                Rect hostLobbyBtnRect = new Rect(Left+matchButtonWidth+matchButtonGap,620,matchButtonWidth,58);
                if (theme.Action(playGameBtnRect,"PLAY GAME",true,
                    enabled:matchButtonsEnabled,locked:heroReleaseLocked)) BeginSeamlessMatchmaking();
                if (matchButtonsEnabled && !heroReleaseLocked)
                    DimensionUiMotif.DrawButtonShimmer(playGameBtnRect,Texture2D.whiteTexture,iceBlue,Time.unscaledTime,playGameBtnRect.Contains(Event.current.mousePosition));
                if (theme.Action(hostLobbyBtnRect,"HOST LOBBY",true,
                    enabled:matchButtonsEnabled,locked:heroReleaseLocked)) _ = BeginOnlineMatchmakingAsync();
                if (matchButtonsEnabled && !heroReleaseLocked)
                    DimensionUiMotif.DrawButtonShimmer(hostLobbyBtnRect,Texture2D.whiteTexture,thermalOrange,Time.unscaledTime+1.2f,hostLobbyBtnRect.Contains(Event.current.mousePosition));
            }
            theme.Label(new Rect(Left,684,w,22),launchMessage.Length>0?launchMessage:GameInviteShare.Status.Length>0?GameInviteShare.Status:
                !AccountServerBootstrap.CloudProfileReady?"WAIT FOR CLOUD SYNC  /  PROFILE > GOOGLE ACCOUNT":
                arenaShuffle?"ARENA SHUFFLE  /  RANDOM OWNED MAP":
                $"SELECTED ARENA  /  {ArenaShopCatalog.For(selectedArena).Name}",theme.Small,true);

            float x = Left+w+32, rw = ContentWidth-w-32;
            theme.StatusBadge(new Rect(x+24,170,Mathf.Min(236f,rw-48f),24),"DECRYPTOR  //  UNIT 01",iceBlue);
            Rect portraitFrame = new Rect(x,198,rw,330);
            DrawPortrait(portraitFrame);
            DimensionUiMotif.DrawFuiModuleFrame(portraitFrame,pixel,iceBlue,142f);
            DimensionUiMotif.DrawFuiCircleGauge(new Rect(x+rw-78f,538f,52f,52f),thermalOrange,15f);
            theme.FitLabel(new Rect(x+rw-68f,555f,34f,18f),"98%",theme.Small,false);
            theme.Label(new Rect(x+24,538,rw-106,40),HeroName,theme.Heading);
            theme.Label(new Rect(x+24,578,rw-106,24),Roles[selectedHero],theme.Small,true);
            if (theme.Action(new Rect(x+24,620,rw-48,54),"CHANGE HERO")) SetPage(Page.Heroes);
        }
        private void DrawHeroes()
        {
            const float rosterWidth=244f,rowStep=48f;
            float portraitX=Left+rosterWidth+16;
            float portraitWidth=Mathf.Clamp(ContentWidth*.275f,292f,356f);
            float attacksX=portraitX+portraitWidth+18;
            float attacksWidth=Right-attacksX;
            // The heading sits above the hero card so the roster can use the full column.
            theme.Label(new Rect(portraitX,110,Right-portraitX,52),"Heroes",theme.Title);
            theme.Label(new Rect(portraitX,166,Right-portraitX,30),$"{HeroIdentity.HeroCount} heroes. Choose how you fight.",theme.Body,true);
            Rect roster=new Rect(Left,112,rosterWidth,572);
            float listHeight=Mathf.Max(roster.height,HeroIdentity.HeroCount*rowStep-5f);
            float rowWidth=rosterWidth-(listHeight>roster.height?20f:0f);
            heroRosterScroll=FrontEndTheme.BeginTouchScrollView(roster,heroRosterScroll,new Rect(0,0,rowWidth,listHeight),false,false);
            try
            {
                for(int i=0;i<HeroIdentity.HeroCount;i++)
                {
                    Rect row=new Rect(0,i*rowStep,rowWidth,rowStep-5f);
                    HeroId rowHero=(HeroId)i;
                    bool chosen=i==selectedHero;
                    bool owned=HeroUnlockInventory.Owned(rowHero);
                    if(theme.Action(row,"",selected:chosen))ChangeHero(i);
                    FrontEndTheme.Fill(new Rect(row.x+5,row.y+10,3,row.height-20),Alterverse.Visuals.StylizedArtDirection.HeroAccent(rowHero));
                    const float labelX=18f;
                    theme.Label(new Rect(row.x+labelX,row.y+3f,row.width-labelX-14,22f),HeroIdentity.NameFor(rowHero),theme.Body);
                    string subtitle=!HeroUnlockCatalog.Released(rowHero)?"COMING SOON":owned?Roles[i]:$"LOCKED  •  {HeroUnlockCatalog.Price(rowHero):N0} SHARDS";
                    theme.Label(new Rect(row.x+labelX,row.y+24f,row.width-labelX-14,16f),subtitle,theme.Small,true);
                }
            }
            finally{GUI.EndScrollView();}

            HeroId heroId=(HeroId)selectedHero;
            bool heroOwned=HeroUnlockInventory.Owned(heroId);
            bool heroReleaseLocked=!HeroUnlockCatalog.Released(heroId);
            Color accent=Alterverse.Visuals.StylizedArtDirection.HeroAccent(heroId);
            theme.Label(new Rect(portraitX,212,portraitWidth,44),HeroName,theme.Heading);
            theme.FitLabel(new Rect(portraitX,250,portraitWidth,22),Roles[selectedHero]+"  •  "+Strengths[selectedHero],theme.Small,true);
            DrawPortrait(new Rect(portraitX,282,portraitWidth,272));
            theme.Label(new Rect(portraitX,566,portraitWidth,46),RoleDescriptions[selectedHero],theme.Small,true);
            string weaponStatus=WeaponSkinInventory.Equipped(heroId)?WeaponSkinCatalog.For(heroId).Name:
                heroId==HeroId.VoidKnight?"RIFT EDGE GREATSWORD":heroId==HeroId.Veyr?"SHADOW STEEL":heroId==HeroId.Traveler?"CHRONOLUX FOCUS":heroId==HeroId.Nerok?"ABYSSAL ANCHOR":heroId==HeroId.Timmy?"SUIT CLAWS":"ORIGINAL WEAPON";
            theme.FitLabel(new Rect(portraitX,616,portraitWidth,24),
                heroOwned?"EQUIPMENT  /  "+weaponStatus:$"PREMIUM HERO  /  {HeroUnlockCatalog.Price(heroId):N0} SHARDS",theme.Small,true);

            string heroAction=heroReleaseLocked||heroOwned?"DEPLOY":"VIEW IN STORE";
            if(theme.Action(new Rect(portraitX,646,portraitWidth,38),heroAction,true,locked:heroReleaseLocked))
            {
                if(heroOwned)SetPage(Page.Play);
                else
                {
                    heroShop=true;skinShop=shardShop=itemShop=weaponShop=mapShop=battlePassShop=rouletteShop=false;
                    SetPage(Page.Shop);
                }
            }

            theme.Label(new Rect(attacksX,212,attacksWidth,28),"COMBAT LOADOUT",theme.Heading);
            theme.FitLabel(new Rect(attacksX,240,attacksWidth,20),
                heroId==HeroId.Traveler?"Premium presentation • same fair combat budget":"Mobile combat loadout • damage / range / cooldown / effects",
                theme.Small,true);
            HeroAttackCard[] attacks=HeroAttackCatalog.For(heroId);
            const float cardHeight=82f,gap=5f;
            for(int i=0;i<attacks.Length;i++)
            {
                Rect card=new Rect(attacksX,266+i*(cardHeight+gap),attacksWidth,cardHeight);
                DrawHeroAttackCard(card,attacks[i],accent,i==attacks.Length-1);
            }
        }

        private void DrawHeroAttackCard(Rect rect,HeroAttackCard attack,Color accent,bool ultimate)
        {
            theme.Panel(rect);
            FrontEndTheme.Fill(new Rect(rect.x,rect.y,4,rect.height),accent);
            Rect keyRect=new Rect(rect.x+14,rect.y+10,76,24);
            FrontEndTheme.Fill(keyRect,ultimate?accent:FrontEndTheme.Raised);
            theme.Label(keyRect,attack.Key,theme.Small);
            theme.FitLabel(new Rect(rect.x+102,rect.y+7,rect.width-116,26),attack.Name,theme.Body);
            theme.FitLabel(new Rect(rect.x+14,rect.y+36,rect.width-28,18),attack.Stats,theme.Small,true);
            theme.Label(new Rect(rect.x+14,rect.y+56,rect.width-28,22),attack.Effect,theme.Small,true);
        }
        private void ChangeHero(int index)
        {
            if (index==selectedHero) return;
            selectedHero=Mathf.Clamp(index,0,HeroIdentity.HeroCount-1);
            weaponSkinVariant=0;
            HeroId hero=(HeroId)selectedHero;
            if(HeroUnlockInventory.Owned(hero))PlayerHeroSelection.Select(hero);
            bool previewSkin=page==Page.Shop&&skinShop&&!shardShop&&!itemShop&&!weaponShop&&!mapShop&&!battlePassShop&&!heroShop&&!rouletteShop;
            bool previewInventory=page==Page.Inventory&&collection.InventoryPreview;
            bool previewWeapon=page==Page.Shop&&weaponShop;
            showcase.Present(hero,true,
                previewSkin?null:previewWeapon?(bool?)false:null,
                previewWeapon?(bool?)true:null,
                previewSkin?(UniversalHeroCosmetic?)collection.Preview(false):previewInventory?(UniversalHeroCosmetic?)collection.Preview(true):null);
        }
        private void DrawShop()
        {
            if(shopMessage=="Saving purchase…"||PaidShardCommerce.Spending)shopMessage=PaidShardCommerce.Instance?.Status??shopMessage;
            Heading("Store","Cosmetics, premium heroes, arenas, shards, roulette, battle supply and seasonal progression.");
            float tabW=94f,tabGap=6f;
            bool avatarShop=!skinShop&&!shardShop&&!itemShop&&!weaponShop&&!mapShop&&!battlePassShop&&!heroShop&&!rouletteShop;
            if(theme.Action(new Rect(Left,204,tabW,52),"COSMETICS",selected:skinShop))
            {skinShop=true;shardShop=itemShop=weaponShop=mapShop=battlePassShop=heroShop=rouletteShop=false;shopMessage="";}
            if(theme.Action(new Rect(Left+(tabW+tabGap),204,tabW,52),"AVATARS",selected:avatarShop))
            {skinShop=shardShop=itemShop=weaponShop=mapShop=battlePassShop=heroShop=rouletteShop=false;shopMessage="";}
            theme.Label(new Rect(Right-264,116,264,42),collection.BalanceText((HeroId)selectedHero),theme.Small);
            Rect shardTab=new Rect(Left+(tabW+tabGap)*2,204,tabW,52);
            if(theme.Action(shardTab,"SHARDS",selected:shardShop,accent:ShardShopVisualOverlay.TabAccent))
            {skinShop=itemShop=weaponShop=mapShop=battlePassShop=heroShop=rouletteShop=false;shardShop=true;shopMessage="";}
            ShardShopVisualOverlay.DrawTabSparkles(shardTab,shardShop);
            if(theme.Action(new Rect(Left+(tabW+tabGap)*3,204,tabW,52),"WEAPONS",selected:weaponShop))
            {skinShop=shardShop=itemShop=mapShop=battlePassShop=heroShop=rouletteShop=false;weaponShop=true;shopMessage="";}
            if(theme.Action(new Rect(Left+(tabW+tabGap)*4,204,tabW,52),"HERO",selected:heroShop))
            {skinShop=shardShop=itemShop=weaponShop=mapShop=battlePassShop=rouletteShop=false;heroShop=true;shopMessage="";}
            if(theme.Action(new Rect(Left+(tabW+tabGap)*5,204,tabW,52),"MAPS",selected:mapShop))
            {skinShop=shardShop=itemShop=weaponShop=battlePassShop=heroShop=rouletteShop=false;mapShop=true;shopMessage="";}
            float wideX=Left+(tabW+tabGap)*6;
            if(theme.Action(new Rect(wideX,204,118,52),"BATTLE ITEM",selected:itemShop))
            {skinShop=shardShop=weaponShop=mapShop=battlePassShop=heroShop=rouletteShop=false;itemShop=true;shopMessage="";}
            if(theme.Action(new Rect(wideX+124,204,118,52),"BATTLE PASS",selected:battlePassShop))
            {skinShop=shardShop=itemShop=weaponShop=mapShop=heroShop=rouletteShop=false;battlePassShop=true;shopMessage="";}
            Rect rouletteTab=new Rect(wideX+248,204,116,52);
            if(theme.Action(rouletteTab,"ROULETTE",selected:rouletteShop,accent:new Color(.11f,.85f,.36f,1f)))
            {skinShop=shardShop=itemShop=weaponShop=mapShop=battlePassShop=heroShop=false;rouletteShop=true;shopMessage="";}

            if(rouletteShop){DrawRouletteShop();return;}
            if(heroShop){DrawPremiumHeroShop();return;}
            if(battlePassShop){DrawBattlePassShop();return;}
            if(itemShop){DrawBattleItemShop();return;}
            if(mapShop){DrawMapShop();return;}
            if(weaponShop){DrawWeaponSkinShop();return;}
            if(shardShop){DrawShardShop();return;}
            if(skinShop){DrawSkinShop();return;}
            AvatarShopItem item=AvatarShopCatalog.Items[Mathf.Clamp(shopAvatarIndex,0,AvatarShopCatalog.Items.Length-1)];
            bool owned=AvatarInventory.IsOwned(item.AvatarId), equipped=PlayerProfile.Avatar==item.AvatarId;
            float galleryWidth=ContentWidth*.56f;
            theme.Panel(new Rect(Left,270,galleryWidth,390));
            ShopAvatarPreview.Draw(new Rect(Left+32,258,230,230),item,Texture2D.whiteTexture,Time.unscaledTime);
            theme.Label(new Rect(Left+292,264,galleryWidth-320,80),item.Name,theme.Heading);
            theme.Label(new Rect(Left+292,354,galleryWidth-320,52),item.Theme,theme.Body,true);
            theme.Label(new Rect(Left+292,428,galleryWidth-320,36),owned?"OWNED":$"{item.Price} SHARDS",theme.Body);
            if (theme.Action(new Rect(Left+32,542,64,60),"<")) { shopAvatarIndex=(shopAvatarIndex-1+AvatarShopCatalog.Items.Length)%AvatarShopCatalog.Items.Length; shopMessage=""; }
            theme.Center(new Rect(Left+102,542,90,60),$"{shopAvatarIndex+1} / {AvatarShopCatalog.Items.Length}");
            if (theme.Action(new Rect(Left+198,542,64,60),">")) { shopAvatarIndex=(shopAvatarIndex+1)%AvatarShopCatalog.Items.Length; shopMessage=""; }
            bool affordable=PlayerWallet.CanAfford(item.Price);
            string action=equipped?"EQUIPPED":owned?"EQUIP":affordable?"UNLOCK":"NEED MORE SHARDS";
            if (ShardPurchaseAction(new Rect(Left+292,542,galleryWidth-320,60),action,owned?0:item.Price,true,enabled:!cosmeticBusy&&!equipped&&(owned||affordable||PlayerWallet.Balance<item.Price)))
            {
                if (owned) { PlayerProfile.Avatar=item.AvatarId; shopMessage="Avatar equipped."; }
                else { AvatarPurchaseResult result=AvatarShopService.TryPurchase(item); shopPurchasePending=result==AvatarPurchaseResult.Pending; shopMessage=result==AvatarPurchaseResult.Pending?"Saving purchase…":result==AvatarPurchaseResult.Purchased?"Unlocked and equipped.":result==AvatarPurchaseResult.InsufficientShards?"Not enough shards.":"Purchase could not be completed."; }
            }
            theme.Label(new Rect(Left+32,618,galleryWidth-64,26),shopMessage,theme.Small,true);
            float x=Left+galleryWidth+32, w=ContentWidth-galleryWidth-32;
            theme.Label(new Rect(x,244,w,36),"One shard balance",theme.Heading);
            theme.Label(new Rect(x,296,w,100),"Earn shards in matches or buy shard packs. They all enter the same balance and can be spent on any shard-priced item.",theme.Body,true);
            FrontEndTheme.Fill(new Rect(x,436,w,1),FrontEndTheme.Raised);
            theme.Label(new Rect(x,462,w,40),"Premium cosmetics",theme.Heading);
            theme.Label(new Rect(x,518,w,62),FounderEntitlement.Owned?"First Traveler status active.\nYour owned cosmetics remain available.":"The real-money store is not available yet.",theme.Body,true);
            if(RecallCosmeticEntitlement.Owned) theme.Label(new Rect(x,600,w,48),RecallCosmeticCatalog.DisplayName+" / OWNED",theme.Small,true);
        }
        private HeroId PremiumShopHero=>HeroUnlockCatalog.Purchasable((HeroId)selectedHero)?
            (HeroId)selectedHero:HeroId.Traveler;

        private void DrawPremiumHeroShop()
        {
            HeroId hero=PremiumShopHero;
            bool owned=HeroUnlockInventory.Owned(hero);
            bool releaseLocked=!HeroUnlockCatalog.Released(hero);
            int price=HeroUnlockCatalog.Price(hero);
            showcase.Present(hero,true,false,false,null);

            float w=ContentWidth*.54f,x=Left+w+32,rw=ContentWidth-w-32;
            theme.Panel(new Rect(Left,270,w,394));
            FrontEndTheme.Fill(new Rect(Left,270,5,394),Alterverse.Visuals.StylizedArtDirection.HeroAccent(hero));
            float tabGap=6f;
            float tabWidth=(w-44f-tabGap*6f)/7f;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*0,282,tabWidth,32),"TRAVELER",selected:hero==HeroId.Traveler))
                selectedHero=(int)HeroId.Traveler;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*1,282,tabWidth,32),"NEROK",selected:hero==HeroId.Nerok))
                selectedHero=(int)HeroId.Nerok;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*2,282,tabWidth,32),"TIMMY",selected:hero==HeroId.Timmy))
                selectedHero=(int)HeroId.Timmy;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*3,282,tabWidth,32),"VOID KNIGHT",selected:hero==HeroId.VoidKnight))
                selectedHero=(int)HeroId.VoidKnight;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*4,282,tabWidth,32),"BOLT-7",selected:hero==HeroId.Bolt7))
                selectedHero=(int)HeroId.Bolt7;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*5,282,tabWidth,32),"SOLARIS",selected:hero==HeroId.Solaris))
                selectedHero=(int)HeroId.Solaris;
            if(theme.Action(new Rect(Left+22+(tabWidth+tabGap)*6,282,tabWidth,32),"KRYOS",selected:hero==HeroId.Kryos))
                selectedHero=(int)HeroId.Kryos;
            DrawPortrait(new Rect(Left+22,320,w-44,280));
            theme.Center(new Rect(Left+22,614,w-44,34),hero==HeroId.Solaris?"PREMIUM HERO  •  SOLAR ARTILLERY MAGE":hero==HeroId.Kryos?"PREMIUM HERO  •  GLACIAL VANGUARD TANK":hero==HeroId.Bolt7?"PREMIUM HERO  •  COMPACT MECH":hero==HeroId.VoidKnight?"PREMIUM HERO  •  ARMORED SKIRMISHER":hero==HeroId.Timmy?"PREMIUM HERO  •  FELINE ASSASSIN":hero==HeroId.Nerok?
                "PREMIUM HERO  •  TIDAL BRUISER":"PREMIUM HERO  •  TEMPORAL SKIRMISHER");

            theme.Label(new Rect(x,276,rw,58),HeroIdentity.NameFor(hero).ToUpperInvariant(),theme.Title);
            theme.Label(new Rect(x,342,rw,28),hero==HeroId.Solaris?"SOLAR BEAM / SHIELD MELT / SUPERNOVA":hero==HeroId.Kryos?"ALLY BASTION / FROST CHARGE / FREEZE":hero==HeroId.Bolt7?"GATLING / GRENADES / SHIELD BREAK":hero==HeroId.VoidKnight?"GREATSWORD / PARRY / LIFE DRAIN":hero==HeroId.Timmy?"JETPACK / CLAWS / SINGLE TARGET":hero==HeroId.Nerok?
                "ANCHOR / PULL / AREA CONTROL":"TIME / LIGHT / MOBILITY  •  NO COMBAT POWER ADVANTAGE",theme.Small,true);
            theme.Label(new Rect(x,384,rw,92),
                hero==HeroId.Solaris?
                "Command concentrated solar plasma from the backline. Fire high-velocity Solar Lances, erupt molten Magma Rifts that burn the ground for 3s, and call down a Supernova Collapse. Coming soon.":hero==HeroId.Kryos?
                "Lead the vanguard with a cryogenic halberd and Aegis tower shield. Chill enemies with a 20% slow chance on basic strikes, shield nearby allies with Cryo Bastion, and freeze formations with Absolute Zero.":hero==HeroId.Bolt7?
                "A compact combat mech with a rapid-fire Gatling, two short-range grenades and Piston Ram. Null Field strips current enemy shields from its area.":hero==HeroId.VoidKnight?
                "An armored swordsman from an unknown galaxy. Control distance with a two-handed greatsword, parry incoming strikes and drain enemy health with Eventide Cleave.":hero==HeroId.Timmy?
                "A small cat astronaut with suit claws and a twin-nozzle jetpack. Pounce into range, scratch one enemy and slip away. Coming soon.":hero==HeroId.Nerok?
                "A shark bruiser with a heavy anchor. Hook enemies, protect yourself and draw opponents into an abyssal vortex.":
                "A shadow moving between seconds. Bend chronolight, open paired rifts and control space with temporal fields. Premium presentation; balanced by the same combat budget as every hero.",
                theme.Body,true);
            theme.Label(new Rect(x,494,rw,34),owned?"OWNED":$"{price:N0} SHARDS",theme.Heading);
            FrontEndTheme.Fill(new Rect(x,536,rw,3),Alterverse.Visuals.StylizedArtDirection.HeroAccent(hero));

            string action=releaseLocked?$"UNLOCK {price:N0} SHARDS":owned?"SELECT "+HeroIdentity.NameFor(hero).ToUpperInvariant():
                PlayerWallet.CanAfford(price)?$"UNLOCK {price:N0} SHARDS":$"NEED {price:N0} SHARDS";
            bool enabled=owned||PlayerWallet.CanAfford(price)||!PaidShardCommerce.Spending&&PlayerWallet.Balance<price;
            if(ShardPurchaseAction(new Rect(x,558,rw,62),action,owned?0:price,true,enabled:enabled,locked:releaseLocked))
            {
                if(owned)
                {
                    selectedHero=(int)hero;
                    PlayerHeroSelection.Select(hero);
                    SetPage(Page.Heroes);
                }
                else
                {
                    HeroUnlockResult result=HeroUnlockInventory.Purchase(hero);
                    shopPurchasePending=result==HeroUnlockResult.Pending;
                    shopMessage=result==HeroUnlockResult.Pending?"Saving purchase…":result==HeroUnlockResult.Purchased?
                        HeroIdentity.NameFor(hero).ToUpperInvariant()+" UNLOCKED":
                        result==HeroUnlockResult.InsufficientShards?"Not enough shards.":"Purchase unavailable. Reconnect your account.";
                    if(result==HeroUnlockResult.Purchased)
                    {
                        selectedHero=(int)hero;
                        PlayerHeroSelection.Select(hero);
                        showcase.InvalidateLoadout();
                    }
                }
            }
            theme.Label(new Rect(x,636,rw,38),shopMessage.Length>0?shopMessage:
                releaseLocked?"COMING SOON  •  PURCHASE AND DEPLOYMENT LOCKED":
                $"SHARDS {PlayerWallet.Balance:N0}  •  PRICE {price:N0}",theme.Small,true);
        }

        private void DrawShardShop()
        {
            theme.Label(new Rect(Left,270,ContentWidth*.5f,32),"SHARD EXCHANGE",theme.Heading);
            var store=GooglePlayShardStore.Instance;
            var sub=ShardPacks.Subscription;
            if(sub!=null)
            {
                float clubWidth=ContentWidth-268;
                Rect club=new Rect(Left,312,clubWidth,128);
                theme.Panel(club);ShardShopVisualOverlay.DrawSubscriptionArtwork(club);
                theme.Label(new Rect(Left+124,321,clubWidth-140,22),sub.Name+"  /  MONTHLY SUBSCRIPTION",theme.Small);
                theme.FitLabel(new Rect(Left+124,343,clubWidth-140,30),$"{sub.Amount:N0} SHARDS EVERY MONTH",theme.Heading);
                int discount=store?.SubscriptionDiscount??0;
                string benefit=discount>0?$"SAVE {discount}% per shard vs. available one-time packs":store?.SubscriptionStatus??"Subscription setup in progress";
                theme.Label(new Rect(Left+124,371,clubWidth-140,20),benefit,theme.Small,true);
                bool active=store?.SubscriptionActive==true;
                string price=store?.Price(sub.Id)??"Unavailable";
                string action=active?"SUBSCRIPTION ACTIVE":price=="Unavailable"?"COMING SOON":price+" / MONTH";
                if(theme.Action(new Rect(Left+124,393,190,26),action,true,enabled:store!=null&&store.CanBuy(sub.Id)))store.Buy(sub.Id);
                if(theme.Action(new Rect(Left+328,393,174,26),"MANAGE / CANCEL"))store?.ManageSubscription();
                theme.FitLabel(new Rect(Left+16,420,clubWidth-32,18),"Monthly billing until cancelled in Google Play. Shards after each successful payment.",theme.Small,true);
            }
            DrawRewardedShardPanel();
            int packCount=ShardPacks.All.Length;
            float w=packCount>0?(ContentWidth-14f*(packCount-1))/packCount:0f;
            for(int i=0;i<packCount;i++)
            {
                var pack=ShardPacks.All[i];float x=Left+i*(w+14);
                Rect card=new Rect(x,446,w,192);theme.Panel(card);
                ShardShopVisualOverlay.DrawPackCard(card,pack,i);
                if(theme.Action(new Rect(x+14,584,w-28,44),store!=null?store.Price(pack.Id):"Unavailable",true,enabled:store!=null&&store.CanBuy(pack.Id)))store.Buy(pack.Id);
            }
            theme.Label(new Rect(Left,648,ContentWidth-190,42),store!=null?store.Status:"Store unavailable.",theme.Small,true);
            if(theme.Action(new Rect(Right-170,648,170,42),"RECONNECT",enabled:store!=null&&!store.Busy))store.Reconnect();
        }

        private void DrawSkinShop()
        {
            collection.Draw(theme,new Rect(Left,270,ContentWidth,410),(HeroId)selectedHero,false,showcase,changeCollectionHero,OpenShardStore);
        }

        private void DrawWeaponSkinShop()
        {
            HeroId hero=(HeroId)selectedHero;
            WeaponSkinItem item=WeaponSkinCatalog.For(hero,weaponSkinVariant);
            bool heroAvailable=HeroUnlockInventory.Owned(hero);
            if(hero==HeroId.Timmy)
            {
                showcase.Present(hero,true);DrawPortrait(new Rect(Left,270,ContentWidth*.54f,340));
                theme.Label(new Rect(Left+ContentWidth*.54f+32,282,ContentWidth*.46f-32,120),"ANDROMEDA TIMMY  /  ORIGINAL SUIT CLAWS",theme.Heading,true);
                theme.Label(new Rect(Left+ContentWidth*.54f+32,412,ContentWidth*.46f-32,100),"Weapon cosmetics are not available yet.",theme.Body,true);
                if(theme.Action(new Rect(Left,614,64,54),"<"))ChangeHero((selectedHero+HeroIdentity.HeroCount-1)%HeroIdentity.HeroCount);
                if(theme.Action(new Rect(Right-64,614,64,54),">"))ChangeHero((selectedHero+1)%HeroIdentity.HeroCount);
                return;
            }
            bool owned=WeaponSkinInventory.Owned(hero,weaponSkinVariant);
            bool equipped=WeaponSkinInventory.EquippedVariant(hero)==weaponSkinVariant;
            float w=ContentWidth*.54f,x=Left+w+32,rw=ContentWidth-w-32;

            showcase.Present(hero,true,false,true,null,weaponSkinVariant);
            DrawPortrait(new Rect(Left,270,w,340));
            FrontEndTheme.Fill(new Rect(Left+24,286,5,290),item.Glow);
            theme.Label(new Rect(Left+42,282,w-84,28),"WEAPON SKIN PREVIEW",theme.Small,true);

            if(theme.Action(new Rect(Left,614,64,54),"<")){ChangeHero((selectedHero+HeroIdentity.HeroCount-1)%HeroIdentity.HeroCount);shopMessage="";}
            theme.Center(new Rect(Left+72,614,w-144,54),$"{HeroName}  /  {item.WeaponName}");
            if(theme.Action(new Rect(Left+w-64,614,64,54),">")){ChangeHero((selectedHero+1)%HeroIdentity.HeroCount);shopMessage="";}

            theme.Label(new Rect(x,282,rw,62),item.Name,theme.Title);
            theme.Label(new Rect(x,350,rw,34),item.WeaponName.ToUpperInvariant()+"  /  COSMETIC WEAPON SKIN",theme.Small,true);
            theme.Label(new Rect(x,396,rw,76),item.Description+"  Visual only — no gameplay advantage.",theme.Body,true);

            bool variantChanged=false;
            if(theme.Action(new Rect(x,480,54,44),"<")){weaponSkinVariant=(weaponSkinVariant+1)%2;variantChanged=true;}
            theme.Center(new Rect(x+62,480,rw-124,44),$"VARIANT {weaponSkinVariant+1} / 2");
            if(theme.Action(new Rect(x+rw-54,480,54,44),">")){weaponSkinVariant=(weaponSkinVariant+1)%2;variantChanged=true;}
            if(variantChanged)
            {
                shopMessage="";
                showcase.Present(hero,true,false,true,null,weaponSkinVariant);
            }

            theme.Label(new Rect(x,532,rw,32),owned?(equipped?"OWNED  •  EQUIPPED":"OWNED"):item.Price+" SHARDS",theme.Heading);
            FrontEndTheme.Fill(new Rect(x,570,rw,3),item.Glow);

            string originalName=hero==HeroId.Veyr?"SHADOW STEEL":"ORIGINAL";
            string action=!WeaponSkinInventory.Released(hero)?"COMING SOON":!heroAvailable?"UNLOCK HERO FIRST":equipped?$"USE {originalName}":owned?"EQUIP":
                PlayerWallet.CanAfford(item.Price)?"BUY & EQUIP":$"NEED {item.Price} SHARDS";
            bool enabled=WeaponSkinInventory.Released(hero)&&heroAvailable&&(equipped||owned||PlayerWallet.CanAfford(item.Price)||!PaidShardCommerce.Spending&&PlayerWallet.Balance<item.Price);
            float primaryBtnW=owned?(rw-12f)*.54f:rw;
            if(ShardPurchaseAction(new Rect(x,588,primaryBtnW,54),action,equipped||owned?0:item.Price,true,enabled:enabled))
            {
                if(equipped)
                {
                    WeaponSkinInventory.EquipOriginal(hero);
                    shopMessage=originalName+" equipped.";
                }
                else if(owned)
                {
                    WeaponSkinInventory.Equip(hero,weaponSkinVariant);
                    shopMessage=item.Name+" equipped.";
                }
                else
                {
                    AvatarPurchaseResult result=WeaponSkinInventory.Purchase(hero,weaponSkinVariant);
                    shopPurchasePending=result==AvatarPurchaseResult.Pending;
                    shopMessage=result==AvatarPurchaseResult.Pending?"Saving purchase…":result==AvatarPurchaseResult.Purchased?item.Name+" unlocked and equipped.":
                        result==AvatarPurchaseResult.InsufficientShards?"Not enough shards.":"Purchase could not be completed.";
                }
                showcase.InvalidateLoadout();
                showcase.Present(hero,true,false,true,null,weaponSkinVariant);
            }
            if(owned)
            {
                int refund=WeaponSkinInventory.RefundValue(hero,weaponSkinVariant);
                if(theme.Action(new Rect(x+primaryBtnW+12f,588,rw-primaryBtnW-12f,54),$"SELL +{refund:N0} (70%)",false,accent:FrontEndTheme.Warning))
                {
                    if(WeaponSkinInventory.Sell(hero,weaponSkinVariant,out int granted))
                    {
                        shopMessage=$"{item.Name} sold for +{granted:N0} Shards (70%).";
                        showcase.InvalidateLoadout();
                        showcase.Present(hero,true,false,true,null,weaponSkinVariant);
                    }
                }
            }

            theme.Label(new Rect(x,650,rw,42),shopMessage.Length>0?shopMessage:
                $"SHARDS {PlayerWallet.Balance}  •  TWO DISTINCT SKINS PER HERO",theme.Small,true);
        }

        private void DrawMapShop()
        {
            theme.Label(new Rect(Left,276,ContentWidth,36),"Arena Collection",theme.Heading);
            theme.Label(new Rect(Left,316,ContentWidth,28),"Unlock arenas here. Arena selection and shuffle are handled from PLAY.",theme.Small,true);
            int count=ArenaShopCatalog.PurchasableItems.Length;
            const int visible=3;
            int maxStart=Mathf.Max(0,count-visible);
            mapShopPageStart=Mathf.Clamp(mapShopPageStart,0,maxStart);

            float gap=14f,cardW=(ContentWidth-gap*(visible-1))/visible;
            for(int slot=0;slot<visible;slot++)
            {
                int index=mapShopPageStart+slot;
                if(index>=count)break;

                ArenaShopItem item=ArenaShopCatalog.PurchasableItems[index];
                ArenaVariant arena=item.Variant;
                bool owned=ArenaUnlockInventory.Owned(arena);
                bool releaseLocked=!ArenaShopCatalog.PurchaseAvailable(arena);
                float x=Left+slot*(cardW+gap);

                theme.Panel(new Rect(x,356,cardW,274));
                FrontEndTheme.Fill(new Rect(x,356,cardW,5),item.Accent);
                FrontEndTheme.Fill(new Rect(x+18,378,cardW-36,72),new Color(item.Accent.r*.18f,item.Accent.g*.18f,item.Accent.b*.18f,.72f));
                FrontEndTheme.Fill(new Rect(x+36,416,cardW-72,3),new Color(item.Accent.r,item.Accent.g,item.Accent.b,.72f));

                theme.Label(new Rect(x+18,466,cardW-36,32),item.Name,theme.Heading);
                theme.Label(new Rect(x+18,500,cardW-36,22),releaseLocked?"COMING SOON":item.Subtitle,theme.Small,true);
                string status=owned
                    ?(item.Price>0?"OWNED":"FREE")
                    :item.Price+" SHARDS";
                theme.Label(new Rect(x+18,530,cardW-36,28),status,theme.Body);

                string action;
                bool enabled=true;
                if(releaseLocked)action=$"UNLOCK {item.Price}";
                else if(owned){action=item.Price>0?"OWNED":"FREE";enabled=false;}
                else if(PlayerWallet.CanAfford(item.Price))action=$"UNLOCK {item.Price}";
                else {action=$"NEED {item.Price} SHARDS";enabled=!PaidShardCommerce.Spending&&PlayerWallet.Balance<item.Price;}

                if(ShardPurchaseAction(new Rect(x+18,572,cardW-36,44),action,item.Price,enabled:enabled,locked:releaseLocked))
                {
                    if(!owned)
                    {
                        ArenaPurchaseResult result=ArenaUnlockInventory.Purchase(arena);
                        shopPurchasePending=result==ArenaPurchaseResult.Pending;
                        if(result==ArenaPurchaseResult.Purchased)
                            shopMessage=item.Name+" UNLOCKED. Choose it from PLAY.";
                        else if(result==ArenaPurchaseResult.Pending)shopMessage="Saving purchase…";
                        else if(result==ArenaPurchaseResult.InsufficientShards)shopMessage="Not enough shards.";
                        else shopMessage="Arena purchase could not be completed.";
                    }
                }
            }

            bool canBack=mapShopPageStart>0;
            bool canForward=mapShopPageStart<maxStart;
            if(theme.Action(new Rect(Left,640,48,38),"<",enabled:canBack))
            {
                mapShopPageStart=Mathf.Max(0,mapShopPageStart-visible);
                shopMessage="";
            }
            int first=count==0?0:mapShopPageStart+1;
            int last=Mathf.Min(count,mapShopPageStart+visible);
            theme.Center(new Rect(Left+56,640,150,38),$"{first}–{last} / {count}");
            if(theme.Action(new Rect(Left+214,640,48,38),">",enabled:canForward))
            {
                mapShopPageStart=Mathf.Min(maxStart,mapShopPageStart+visible);
                shopMessage="";
            }

            theme.Label(new Rect(Left,684,ContentWidth,24),shopMessage.Length>0?shopMessage:
                $"MAP SELECTION  /  PLAY MENU    •    SHARDS {PlayerWallet.Balance}",theme.Small,true);
        }

        private void DrawBattlePassShop()
        {
            if(BattlePassProgress.HasUnseenLevel&&string.IsNullOrEmpty(shopMessage))
            {
                shopMessage=$"BATTLE PASS LEVEL UP  •  LEVEL {BattlePassProgress.Level}";
                BattlePassProgress.AcknowledgeCurrentLevel();
            }
            const int visible=4;
            int current=BattlePassProgress.Level;
            battlePassPreviewLevel=Mathf.Clamp(battlePassPreviewLevel,1,BattlePassProgress.MaxLevel);
            battlePassPageStart=Mathf.Clamp(battlePassPageStart,1,BattlePassProgress.MaxLevel-visible+1);
            Color gold=new Color(1f,.76f,.38f);
            float previewW=Mathf.Clamp(ContentWidth*.28f,310f,380f);
            float trackW=ContentWidth-previewW-20f;
            float px=Left+trackW+20f;

            // The season banner pairs immediate progress with a tangible final reward.
            Rect seasonBanner=new Rect(Left,270,trackW,94);
            backdrop.DrawCard(seasonBanner,1);
            FrontEndTheme.Fill(seasonBanner,new Color(.018f,.028f,.043f,.68f));
            theme.Frame(seasonBanner);
            FrontEndTheme.Fill(new Rect(Left+18,288,4,56),FrontEndTheme.Accent);
            theme.FitLabel(new Rect(Left+34,281,trackW-260,22),BattlePassProgress.SeasonName,theme.Small,true);
            theme.FitLabel(new Rect(Left+34,305,trackW-260,38),$"LEVEL {current} / {BattlePassProgress.MaxLevel}",theme.Heading);
            float progressX=Left+trackW-218;
            theme.FitLabel(new Rect(progressX,288,198,24),current>=BattlePassProgress.MaxLevel?"SEASON COMPLETE":$"{BattlePassProgress.XpToNextLevel:N0} XP TO NEXT",theme.Small);
            theme.Progress(new Rect(progressX,322,198,9),BattlePassProgress.LevelProgress);
            theme.FitLabel(new Rect(progressX,338,198,18),$"{BattlePassProgress.Xp:N0} TOTAL BP XP",theme.Small,true);

            if(theme.Action(new Rect(px,270,previewW,94),"",selected:battlePassPreviewLevel==50&&battlePassPreviewPremium))
            {battlePassPreviewLevel=50;battlePassPreviewPremium=true;battlePassPageStart=47;}
            HeadwearIconRenderer.Draw(new Rect(px+8,280,78,72));
            theme.FitLabel(new Rect(px+92,283,previewW-108,20),"THE FINAL REWARD",theme.Small,true);
            theme.FitLabel(new Rect(px+92,307,previewW-108,28),HeadwearSelection.BetaCapName,theme.Heading);
            theme.FitLabel(new Rect(px+92,339,previewW-108,18),"LEVEL 50  •  PREMIUM HEADWEAR",theme.Small,true);

            if(theme.Action(new Rect(Left,378,108,36),"FREE",selected:!battlePassPreviewPremium))battlePassPreviewPremium=false;
            if(theme.Action(new Rect(Left+116,378,132,36),"PREMIUM",selected:battlePassPreviewPremium))battlePassPreviewPremium=true;
            if(theme.Action(new Rect(Left+trackW-150,378,150,36),"MY LEVEL"))
            {battlePassPreviewLevel=current;battlePassPageStart=Mathf.Min(47,1+((current-1)/visible)*visible);}

            float gap=12f,cardW=(trackW-gap*(visible-1))/visible;
            Color trackColor=battlePassPreviewPremium?gold:FrontEndTheme.Accent;
            FrontEndTheme.Fill(new Rect(Left+cardW*.5f,429,trackW-cardW,3),FrontEndTheme.Raised);
            float reached=Mathf.Clamp01((current-battlePassPageStart)/(float)(visible-1));
            FrontEndTheme.Fill(new Rect(Left+cardW*.5f,429,(trackW-cardW)*reached,3),trackColor);
            for(int i=0;i<visible;i++)
            {
                int level=battlePassPageStart+i;
                float x=Left+i*(cardW+gap);
                FrontEndTheme.Fill(new Rect(x+cardW*.5f-5,425,10,10),level<=current?trackColor:FrontEndTheme.Muted);
                DrawBattlePassRewardRow(new Rect(x,444,cardW,174),level,battlePassPreviewPremium);
            }
            DrawBattlePassRewardPreview(new Rect(px,378,previewW,240),battlePassPreviewLevel,battlePassPreviewPremium);

            if(theme.Action(new Rect(Left,632,44,44),"<",enabled:battlePassPageStart>1))battlePassPageStart=Mathf.Max(1,battlePassPageStart-visible);
            theme.Center(new Rect(Left+48,632,92,44),$"{battlePassPageStart}–{battlePassPageStart+visible-1} / 50");
            if(theme.Action(new Rect(Left+144,632,44,44),">",enabled:battlePassPageStart+visible<=BattlePassProgress.MaxLevel))battlePassPageStart=Mathf.Min(47,battlePassPageStart+visible);
            int available=BattlePassProgress.AvailableClaimCount();
            if(theme.Action(new Rect(Left+200,632,trackW-200,44),available>0?$"CLAIM ALL  •  {available} READY":"ALL AVAILABLE REWARDS CLAIMED",available>0,enabled:available>0))
            {int claimed=BattlePassProgress.ClaimAllAvailable();shopMessage=$"{claimed} Battle Pass rewards claimed.";}
            if(!BattlePassProgress.PremiumUnlocked)
            {
                bool canBuy=PlayerWallet.CanAfford(BattlePassProgress.PremiumPrice);
                if(ShardPurchaseAction(new Rect(px,632,previewW,44),canBuy?$"UNLOCK PREMIUM • {BattlePassProgress.PremiumPrice:N0} SHARDS":$"PREMIUM • NEED {BattlePassProgress.PremiumPrice-PlayerWallet.Balance:N0} SHARDS",BattlePassProgress.PremiumPrice,true,enabled:canBuy||!PaidShardCommerce.Spending&&PlayerWallet.Balance<BattlePassProgress.PremiumPrice))
                {
                    BattlePassPurchaseResult result=BattlePassProgress.UnlockPremium();
                    shopPurchasePending=result==BattlePassPurchaseResult.Pending;
                    shopMessage=result==BattlePassPurchaseResult.Pending?"Saving purchase…":result==BattlePassPurchaseResult.Unlocked?"PREMIUM BATTLE PASS UNLOCKED.":"Premium purchase unavailable.";
                }
            }
            else theme.Center(new Rect(px,632,previewW,44),"PREMIUM ACTIVE");
            theme.FitLabel(new Rect(Left,684,ContentWidth,20),shopMessage.Length>0?shopMessage:
                $"PLAY MATCHES. EARN BP XP. CLAIM REWARDS.    •    {BattlePassProgress.PremiumShardReturn} SHARDS AVAILABLE THROUGH PREMIUM REWARDS",theme.Small,true);
        }

        private void DrawBattlePassRewardRow(Rect rect,int level,bool premium)
        {
            BattlePassReward reward=premium?BattlePassProgress.PremiumRewardFor(level):BattlePassProgress.FreeRewardFor(level);
            string status=BattlePassProgress.Status(premium,level);
            bool selected=battlePassPreviewLevel==level&&battlePassPreviewPremium==premium;
            Color accent=premium?new Color(1f,.76f,.38f):FrontEndTheme.Accent;
            if(theme.Action(rect,"",selected:selected))
            {battlePassPreviewLevel=level;battlePassPreviewPremium=premium;}
            FrontEndTheme.Fill(new Rect(rect.x+12,rect.y+4,rect.width-24,3),accent);
            theme.FitLabel(new Rect(rect.x+12,rect.y+13,rect.width-24,22),$"LEVEL {level}",theme.Small);
            if(!reward.IsEmpty)
            {
                float iconSize=62f;
                Rect icon=reward.Headwear==UniversalHeroCosmetic.BetaCap
                    ?new Rect(rect.x+10,rect.y+34,rect.width-20,74)
                    :new Rect(rect.center.x-iconSize*.5f,rect.y+42,iconSize,iconSize);
                DrawBattlePassRewardIcon(icon,reward);
                string title=reward.Headwear==UniversalHeroCosmetic.BetaCap?HeadwearSelection.BetaCapName:reward.AvatarId>=0?"BETA CROWN":reward.Shards>0?$"{reward.Shards} SHARDS + CORE":$"{reward.ItemAmount}× {BattleItemInventory.Name(reward.Item)}";
                theme.FitLabel(new Rect(rect.x+10,rect.y+111,rect.width-20,22),title,theme.Small);
            }
            else theme.Center(new Rect(rect.x+10,rect.y+48,rect.width-20,72),"KEEP GOING");
            bool available=premium?BattlePassProgress.CanClaimPremium(level):BattlePassProgress.CanClaimFree(level);
            FrontEndTheme.Fill(new Rect(rect.x+10,rect.yMax-30,rect.width-20,22),available?new Color(.26f,.20f,.10f):new Color(.035f,.05f,.07f));
            theme.Center(new Rect(rect.x+10,rect.yMax-30,rect.width-20,22),reward.IsEmpty?"PROGRESS TIER":available?"READY TO CLAIM":status);
        }

        private void DrawBattlePassRewardPreview(Rect rect,int level,bool premium)
        {
            BattlePassReward reward=premium?BattlePassProgress.PremiumRewardFor(level):BattlePassProgress.FreeRewardFor(level);
            theme.Panel(rect);
            Color accent=premium?new Color(1f,.76f,.38f):FrontEndTheme.Accent;
            FrontEndTheme.Fill(new Rect(rect.x+16,rect.y+4,rect.width-32,3),accent);
            theme.FitLabel(new Rect(rect.x+16,rect.y+13,rect.width-32,22),$"{(premium?"PREMIUM":"FREE")}  /  LEVEL {level}",theme.Small,true);
            DrawBattlePassRewardIcon(reward.Headwear==UniversalHeroCosmetic.BetaCap
                ?new Rect(rect.x+8,rect.y+40,100,86):new Rect(rect.x+18,rect.y+45,82,82),reward);
            theme.FitLabel(new Rect(rect.x+114,rect.y+46,rect.width-130,28),reward.Headwear==UniversalHeroCosmetic.BetaCap?HeadwearSelection.BetaCapName:reward.AvatarId>=0?"BETA CROWN":reward.Shards>0?$"{reward.Shards} SHARDS":reward.IsEmpty?"KEEP GOING":$"{reward.ItemAmount}× CORE",theme.Heading);
            theme.Label(new Rect(rect.x+114,rect.y+80,rect.width-130,50),BattlePassRewardDescription(reward),theme.Small,true);
            theme.FitLabel(new Rect(rect.x+16,rect.y+141,rect.width-32,22),reward.IsEmpty?"No free reward at this level.":reward.Label,theme.Small);
            bool canClaim=premium?BattlePassProgress.CanClaimPremium(level):BattlePassProgress.CanClaimFree(level);
            string status=BattlePassProgress.Status(premium,level);
            string action=canClaim?"CLAIM REWARD":reward.IsEmpty?"KEEP EARNING XP":status=="CLAIMED"?"CLAIMED":premium&&!BattlePassProgress.PremiumUnlocked?"PREMIUM REQUIRED":$"REACH LEVEL {level}";
            if(theme.Action(new Rect(rect.x+16,rect.yMax-58,rect.width-32,42),action,canClaim,enabled:canClaim))
            {
                bool claimed=premium?BattlePassProgress.ClaimPremium(level):BattlePassProgress.ClaimFree(level);
                if(claimed)shopMessage=(premium?"Premium":"Free")+" reward claimed.";
            }
        }

        private void DrawBattlePassRewardIcon(Rect rect,BattlePassReward reward)
        {
            if(reward.Headwear==UniversalHeroCosmetic.BetaCap){HeadwearIconRenderer.Draw(rect);return;}
            if(reward.AvatarId>=0) { AvatarBadgeRenderer.Draw(rect,reward.AvatarId,Texture2D.whiteTexture,Time.unscaledTime); return; }
            if(reward.Item!=BattleItemType.None) { BattleItemIconRenderer.Draw(rect,reward.Item); return; }
            if(reward.Shards>0) { DrawShardRewardIcon(rect); return; }
            FrontEndTheme.Fill(rect,new Color(.035f,.045f,.062f,.72f));
        }

        private void DrawShardRewardIcon(Rect rect)
        {
            Color cyan=new(.10f,.88f,1f,1f);
            FrontEndTheme.Fill(rect,new Color(.025f,.045f,.065f,.96f));
            float w=rect.width*.34f,h=rect.height*.62f;
            FrontEndTheme.Fill(new Rect(rect.center.x-w*.5f,rect.center.y-h*.5f,w,h),new Color(cyan.r,cyan.g,cyan.b,.72f));
            FrontEndTheme.Fill(new Rect(rect.center.x-w*.18f,rect.y+rect.height*.10f,w*.36f,rect.height*.80f),cyan);
            FrontEndTheme.Fill(new Rect(rect.x+rect.width*.18f,rect.y+rect.height*.62f,rect.width*.18f,rect.height*.20f),new Color(.3f,.95f,1f,.8f));
            FrontEndTheme.Fill(new Rect(rect.x+rect.width*.68f,rect.y+rect.height*.22f,rect.width*.14f,rect.height*.22f),new Color(.3f,.95f,1f,.7f));
        }

        private string BattlePassRewardDescription(BattlePassReward reward)
        {
            if(reward.Headwear==UniversalHeroCosmetic.BetaCap)return "Exclusive BETA cap. Equip per hero in Inventory > Cosmetics > Hats. Works with wings.";
            if(reward.AvatarId==BattlePassProgress.BetaCrownAvatarId)return "Exclusive Beta Crown avatar.";
            if(reward.Item!=BattleItemType.None)return BattleItemInventory.ShortDescription(reward.Item);
            if(reward.Shards>0)return "Shard currency reward.";
            return "No reward on this track at this level.";
        }

        private void DrawBattleItemShop()
        {
            theme.Label(new Rect(Left,276,ContentWidth,36),"Battle Supply",theme.Heading);
            theme.Label(new Rect(Left,316,ContentWidth,28),"All Battle Items cost 100 shards. Buy as many as you want and equip one for the next match.",theme.Small,true);

            BattleItemType[] items=BattleItemInventory.All;
            float gap=14f;
            float cardW=(ContentWidth-gap)*.5f;
            float cardH=156f;
            for(int i=0;i<items.Length;i++)
            {
                BattleItemType item=items[i];
                int row=i/2,col=i%2;
                float x=Left+col*(cardW+gap);
                float y=350+row*(cardH+10);
                theme.Panel(new Rect(x,y,cardW,cardH));
                BattleItemIconRenderer.Draw(new Rect(x+14,y+18,78,78),item);
                theme.FitLabel(new Rect(x+106,y+12,cardW-120,30),BattleItemInventory.Name(item),theme.Heading);
                theme.Label(new Rect(x+106,y+42,cardW-120,42),BattleItemInventory.ShortDescription(item),theme.Small,true);
                theme.Label(new Rect(x+106,y+86,cardW-120,20),$"OWNED  {BattleItemInventory.Count(item)}",theme.Small,true);
                theme.Label(new Rect(x+14,y+116,104,28),$"{BattleItemInventory.ShardPrice} SHARDS",theme.Heading);

                bool canBuy=PlayerWallet.CanAfford(BattleItemInventory.ShardPrice);
                string action=canBuy?"BUY 1":$"NEED {BattleItemInventory.ShardPrice} SHARDS";
                if(ShardPurchaseAction(new Rect(x+128,y+110,cardW-142,38),action,BattleItemInventory.ShardPrice,true,enabled:canBuy||!PaidShardCommerce.Spending&&PlayerWallet.Balance<BattleItemInventory.ShardPrice))
                {
                    bool bought=BattleItemInventory.TryBuy(item);
                    shopMessage=bought
                        ?BattleItemInventory.Name(item)+" added to inventory."
                        :PaidShardCommerce.Spending?"Saving purchase…":"Purchase failed.";
                    if(PaidShardCommerce.Spending)shopPurchasePending=true;
                }
            }

            theme.Label(new Rect(Left,682,ContentWidth-180,30),
                shopMessage.Length>0?shopMessage:"Victory drops still remain available in addition to shop purchases.",theme.Small,true);
            if(theme.Action(new Rect(Left+ContentWidth-166,674,166,42),"OPEN INVENTORY"))SetPage(Page.Inventory);
        }

        private void DrawInventory()
        {
            Heading("Inventory","Your collection. A personal loadout for every hero.");
            collection.DrawInventoryTabs(theme,new Rect(Left,204,ContentWidth,52));
            collection.Draw(theme,new Rect(Left,270,ContentWidth,410),(HeroId)selectedHero,true,showcase,changeCollectionHero);
        }

        private string XpLabel() => PlayerExperience.Level>=PlayerExperience.MaxLevel ? "MAX LEVEL" : $"{PlayerExperience.XpIntoLevel} / {PlayerExperience.XpIntoLevel+PlayerExperience.XpToNextLevel} XP";
        private void DrawProfile()
        {
            Heading("Profile","Your identity and lifetime progress.");
            float identityWidth=ContentWidth*.54f;
            theme.Panel(new Rect(Left,220,identityWidth,450));
            AvatarBadgeRenderer.Draw(new Rect(Left+24,246,74,74),PlayerProfile.Avatar,Texture2D.whiteTexture,Time.unscaledTime);
            theme.FitLabel(new Rect(Left+120,244,identityWidth-148,34),PlayerProfile.PlayerName,theme.Heading);
            theme.Label(new Rect(Left+120,286,identityWidth-148,26),$"{PlayerProfile.DisplayTitle}  /  LEVEL {PlayerExperience.Level}",theme.Small,true);
            theme.Progress(new Rect(Left+24,348,identityWidth-48,6),PlayerExperience.LevelProgress);
            theme.Label(new Rect(Left+24,364,identityWidth-48,28),XpLabel(),theme.Small,true);
            theme.Label(new Rect(Left+24,412,identityWidth-48,24),"DISPLAY NAME",theme.Small,true);
            theme.FitLabel(new Rect(Left+24,446,identityWidth-224,54),PlayerProfile.PlayerName,theme.Body);
            // Player identity is assigned automatically; no editable names or reroll controls.
            theme.Label(new Rect(Left+24,510,identityWidth-48,58),profileMessage.Length>0?profileMessage:"Your Google Play Games name is used after your cloud account is connected.",theme.Small,true);
            int count=FounderEntitlement.Owned?3:2;
            for(int i=0;i<count;i++)
            {
                Rect avatar=new Rect(Left+24+i*60,592,52,54);
                int avatarId=i==2?6:i;
                if(theme.Action(avatar,"",selected:PlayerProfile.Avatar==avatarId)) PlayerProfile.Avatar=avatarId;
                AvatarBadgeRenderer.Draw(new Rect(avatar.x+5,avatar.y+5,42,44),avatarId,Texture2D.whiteTexture,Time.unscaledTime);
            }
            if (theme.Action(new Rect(Left+identityWidth-112,592,88,54),"MORE")){skinShop=shardShop=itemShop=weaponShop=mapShop=battlePassShop=heroShop=rouletteShop=false;SetPage(Page.Shop);}
            float x=Left+identityWidth+32,w=ContentWidth-identityWidth-32;
            ProfileStats stats=ProfileStatsSummary.Current;
            theme.Label(new Rect(x,230,w,36),"Lifetime record",theme.Heading);
            Stat(x,290,w,"MATCHES",stats.Matches.ToString());
            Stat(x,346,w,"WINS / WIN RATE",$"{stats.Wins} / {stats.WinRate:0}%");
            Stat(x,402,w,"KILLS",ProgressionSummary.Kills.ToString());
            Stat(x,458,w,"K/D",ProgressionSummary.KillDeathRatioLabel);
            Stat(x,514,w,"SHARDS",PlayerWallet.Balance.ToString());
            AccountLoginPanel.Draw(theme,new Rect(x,626,w,48));
        }
        private void DrawQuests()
        {
            Heading("Daily missions","Reward previews use your selected hero's wings. Resets at 00:00 Europe/Berlin.");
            float width=Mathf.Min(960,ContentWidth);
            float x=Left+(ContentWidth-width)*.5f;
            theme.Panel(new Rect(x,208,width,100));
            theme.Label(new Rect(x+18,216,width-316,24),"DAILY LOGIN STREAK",theme.Heading);
            int currentDay=LoginStreakProgress.CurrentDay;
            bool received=LoginStreakProgress.ReceivedToday;
            bool canClaim=LoginStreakProgress.CanClaimToday;
            bool clockBehind=LoginStreakProgress.ClockBehind;
            string loginStatus=clockBehind?"CHECK DEVICE DATE":received?$"NEXT: DAY {currentDay%LoginStreakProgress.CycleDays+1} TOMORROW":"CLAIM ONCE PER DAY";
            theme.Label(new Rect(x+width-298,216,280,24),loginStatus,theme.Small,true);
            float cellW=(width-36)/LoginStreakProgress.CycleDays;
            for(int day=1;day<=LoginStreakProgress.CycleDays;day++)
            {
                Rect cell=new Rect(x+18+(day-1)*cellW,246,cellW-6,52);
                bool current=currentDay==day;
                FrontEndTheme.Fill(cell,current?FrontEndTheme.Raised:FrontEndTheme.Surface);
                theme.Center(new Rect(cell.x,cell.y,cell.width,22),$"DAY {day}  •  {LoginStreakProgress.ShardRewardForDay(day)} SHARDS");
                if(current&&!received)
                {
                    if(theme.Action(new Rect(cell.x+4,cell.y+24,cell.width-8,26),"CLAIM",true,enabled:canClaim))
                        LoginStreakProgress.ClaimForToday();
                }
                else
                    theme.Center(new Rect(cell.x,cell.y+25,cell.width,20),current?"RECEIVED":day<currentDay?"DONE":"LOCKED");
            }
            Rect questViewport=new Rect(x,322,width,MenuHeight-330);
            float rowWidth=width-18;
            dailyQuestScroll=FrontEndTheme.BeginTouchScrollView(questViewport,dailyQuestScroll,
                new Rect(0,0,rowWidth,PlayerChallengeContent.Daily.Length*74),false,true);
            try
            {
            x=0;width=rowWidth;
            for(int i=0;i<PlayerChallengeContent.Daily.Length;i++)
            {
                ChallengeDef quest=PlayerChallengeContent.Daily[i];
                float y=i*74;
                theme.Panel(new Rect(x,y,width,68));
                theme.Label(new Rect(x+18,y+8,width-252,40),quest.Description,theme.Heading);
                int progress=DailyQuestProgress.Progress(i),target=DailyQuestProgress.Target(i);
                theme.Progress(new Rect(x+18,y+56,width-252,5),target>0?progress/(float)target:0);
                theme.Label(new Rect(x+width-213,y+8,190,22),$"{progress} / {target}  •  {DailyQuestProgress.ShardReward(i)} SHARDS",theme.Small,true);
                bool claimed=DailyQuestProgress.Claimed(i);
                if(theme.Action(new Rect(x+width-205,y+26,180,36),claimed?"CLAIMED":"CLAIM",true,enabled:!claimed&&target>0&&progress>=target))
                    DailyQuestProgress.Claim(i);
            }
            }
            finally { GUI.EndScrollView(); }
        }

        private void Stat(float x,float y,float w,string label,string value)
        {
            theme.Label(new Rect(x,y,w*.57f,40),label,theme.Small,true);
            theme.Label(new Rect(x+w*.6f,y,w*.4f,40),value,theme.Heading);
            FrontEndTheme.Fill(new Rect(x,y+47,w,1),FrontEndTheme.Raised);
        }
        private async void RerollPlayerName()
        {
            if(nameRerollBusy)return;
            nameRerollBusy=true;profileMessage="Saving your generated name…";
            string account=AccountProfilePrefs.Account;
            try
            {
                PlayerProfile.RerollName();
                var commerce=PaidShardCommerce.Instance;
                bool saved=commerce?.Ready==true&&await commerce.FlushProfileAsync();
                if(account!=AccountProfilePrefs.Account)return;
                profileMessage=saved?"Name saved.":"Name saved on this device. Account synchronization pending.";
                if(saved)SocialService.Instance?.Load("/social/state");
            }
            catch(Exception){if(account==AccountProfilePrefs.Account)profileMessage="Name synchronization pending. Try again.";}
            finally{nameRerollBusy=false;}
        }
        private void DrawLeaderboard()
        {
            DrawRankingTabs();
        }


        private void DrawSettings()
        {
            Heading(GameLanguage.Text("Settings"),GameLanguage.Text("Audio, language and hardware graphics adaptation."));
            float w=ContentWidth*.58f;
            theme.Panel(new Rect(Left,222,w,448));
            float previousMaster=master, previousMusic=music, previousSfx=sfx;
            DrawVolume(new Rect(Left+28,248,w-56,100),GameLanguage.Text("Master volume"),ref master);
            DrawVolume(new Rect(Left+28,378,w-56,100),GameLanguage.Text("Music"),ref music);
            DrawVolume(new Rect(Left+28,508,w-56,100),GameLanguage.Text("Sound effects"),ref sfx);
            if(previousMaster!=master||previousMusic!=music||previousSfx!=sfx)
                PlayerProfile.SetAudioVolumes(master,music,sfx,false);
            float x=Left+w+28,rw=ContentWidth-w-28;
            theme.Panel(new Rect(x,222,rw,448));
            theme.Label(new Rect(x+24,242,rw-48,34),GameLanguage.Text("Language"),theme.Heading);
            languagePicker.DrawControl(theme,new Rect(x+24,284,rw-48,50));

            theme.Label(new Rect(x+24,354,rw-48,32),GameLanguage.Text("Graphics & Hardware"),theme.Heading);
            theme.FitLabel(new Rect(x+24,386,rw-48,22),Alterverse.Performance.MobilePerformanceProfile.HardwareSummary,theme.Small,true);

            bool isAuto=Alterverse.Performance.MobilePerformanceProfile.AutoModeEnabled;
            var currentQ=Alterverse.Performance.MobilePerformanceProfile.Current;
            float btnW=(rw-48f-12f)*.5f;
            if(theme.Action(new Rect(x+24,418,btnW,44),GameLanguage.Text("AUTO (HARDWARE)"),selected:isAuto,primary:isAuto))
                Alterverse.Performance.MobilePerformanceProfile.EnableAutoHardwareProfile();
            if(theme.Action(new Rect(x+24+btnW+12f,418,btnW,44),GameLanguage.Text("LOW / SAVER"),selected:!isAuto&&currentQ==Alterverse.Performance.MobileQuality.Battery))
                Alterverse.Performance.MobilePerformanceProfile.Current=Alterverse.Performance.MobileQuality.Battery;
            if(theme.Action(new Rect(x+24,472,btnW,44),GameLanguage.Text("BALANCED"),selected:!isAuto&&currentQ==Alterverse.Performance.MobileQuality.Balanced))
                Alterverse.Performance.MobilePerformanceProfile.Current=Alterverse.Performance.MobileQuality.Balanced;
            if(theme.Action(new Rect(x+24+btnW+12f,472,btnW,44),GameLanguage.Text("HIGH / 60 FPS"),selected:!isAuto&&currentQ==Alterverse.Performance.MobileQuality.Performance))
                Alterverse.Performance.MobilePerformanceProfile.Current=Alterverse.Performance.MobileQuality.Performance;

            string activeProfileDesc = currentQ == Alterverse.Performance.MobileQuality.Battery
                ? "Optimized for older phones: 30 FPS, 65% render scale, reduced terrain & texture memory."
                : currentQ == Alterverse.Performance.MobileQuality.Balanced
                    ? "Balanced mobile profile: 60 FPS, 82% render scale, medium shadows & textures."
                    : "High performance profile: 60 FPS, 100% render scale, full lighting & details.";
            theme.Label(new Rect(x+24,528,rw-48,58),GameLanguage.Text(activeProfileDesc),theme.Small,true);
            theme.Label(new Rect(x+24,596,rw-48,48),GameLanguage.Text("Progress and settings are saved on this device."),theme.Small,true);
        }
        private void DrawVolume(Rect r,string label,ref float value)
        {
            theme.Label(new Rect(r.x,r.y,r.width-100,34),label,theme.Heading);
            theme.Label(new Rect(r.xMax-90,r.y,90,34),$"{Mathf.RoundToInt(value*100)}%",theme.Body);
            if (theme.Action(new Rect(r.x,r.y+46,64,54),"−")) { value=Mathf.Clamp01(value-.1f); audioDirty=true; }
            Rect track=new Rect(r.x+82,r.y+46,r.width-164,54);
            theme.Progress(new Rect(track.x,track.center.y-3,track.width,6),value);
            // A 54-unit drag target, independent of the narrow visible track.
            int id=GUIUtility.GetControlID(FocusType.Passive,track); Event e=Event.current;
            if (e.type==EventType.MouseDown && track.Contains(e.mousePosition)) { GUIUtility.hotControl=id; value=Mathf.Clamp01((e.mousePosition.x-track.x)/track.width); audioDirty=true; e.Use(); }
            if (GUIUtility.hotControl==id && (e.type==EventType.MouseDrag || e.type==EventType.MouseDown))
            { value=Mathf.Clamp01((e.mousePosition.x-track.x)/track.width); audioDirty=true; e.Use(); }
            if (GUIUtility.hotControl==id && e.type==EventType.MouseUp)
            { value=Mathf.Clamp01((e.mousePosition.x-track.x)/track.width); audioDirty=true; GUIUtility.hotControl=0; e.Use(); }
            FrontEndTheme.Fill(new Rect(track.x+track.width*value-7,track.center.y-13,14,26),FrontEndTheme.Text);
            if (theme.Action(new Rect(r.xMax-64,r.y+46,64,54),"+")) { value=Mathf.Clamp01(value+.1f); audioDirty=true; }
        }
        private void FlushAudio()
        {
            if (!audioDirty) return;
            PlayerProfile.SetAudioVolumes(master,music,sfx,true); audioDirty=false;
        }
        private bool PrepareSelectedMatch()
        {
            if(!AccountServerBootstrap.CloudProfileReady)
            {
                launchMessage="Sign in via PROFILE > GOOGLE ACCOUNT and wait for cloud synchronization.";
                return false;
            }
            // The arena visible in the PLAY slider is the arena that starts.
            // Previously the slider could browse Kryon/Noxara while an older persisted arena
            // (often Moon) remained selected, so START MATCH launched the wrong battlefield.
            if(!ArenaVariantRuntime.ShuffleEnabled&&
               playArenaBrowseIndex>=0&&playArenaBrowseIndex<ArenaShopCatalog.Items.Length)
            {
                ArenaShopItem browsed=ArenaShopCatalog.Items[playArenaBrowseIndex];
                if(!ArenaUnlockInventory.Owned(browsed.Variant))
                {
                    launchMessage=browsed.Name+" LOCKED  •  "+ArenaUnlockInventory.UnlockRequirement(browsed.Variant);
                    return false;
                }
                ArenaVariantRuntime.Select(browsed.Variant);
            }

            ArenaVariantRuntime.EnsureValidSelection();
            ArenaVariant selectedArena=ArenaVariantRuntime.Selected;
            if(!ArenaUnlockInventory.Owned(selectedArena))
            {
                launchMessage="Selected arena is locked.";
                return false;
            }
            HeroId requestedHero=(HeroId)selectedHero;
            if(!HeroUnlockCatalog.Released(requestedHero))
            {
                launchMessage=HeroIdentity.NameFor(requestedHero).ToUpperInvariant()+" COMING SOON";
                return false;
            }
            if(!HeroUnlockInventory.Owned(requestedHero))
            {
                launchMessage=HeroIdentity.NameFor(requestedHero).ToUpperInvariant()+
                    $" LOCKED  •  UNLOCK IN STORE FOR {HeroUnlockCatalog.Price(requestedHero):N0} SHARDS";
                return false;
            }
            if(!PlayerHeroSelection.Select(requestedHero))
            {
                launchMessage="Selected hero is unavailable.";
                return false;
            }
            return true;
        }

        private async System.Threading.Tasks.Task BeginOnlineMatchmakingAsync()
        {
            if (RankedService.Instance?.Searching == true || RankedService.Instance?.Busy == true) return;
            if (launching || choosingMatchMode || !PrepareSelectedMatch()) return;
            if (CoopLobbyService.Instance?.InLobby == true)
            { launchMessage="Leave the active lobby before opening a friend lobby."; return; }
            OnlinePartyOverlay.Show();
            launchMessage=OnlineServerMode.DedicatedServerEnabled
                ? "Create a friend party, enter an invite code or find a match."
                : "Host a lobby on this device or join a friend with an invite code.";
            await System.Threading.Tasks.Task.CompletedTask;
        }

        private async System.Threading.Tasks.Task BeginOfflineMatchAsync()
        {
            if (RankedService.Instance?.Searching == true || RankedService.Instance?.Busy == true) return;
            if(launching || choosingMatchMode || !PrepareSelectedMatch())
            {
                ResetSeamlessMatchmaking();
                return;
            }
            var online=OnlinePartyService.Instance;
            var coop=CoopLobbyService.Instance;
            if(OnlinePlanHandshake.Preparing || online!=null&&online.Busy || coop!=null&&coop.Busy ||
                EdgegapOnlineFlow.Instance!=null&&EdgegapOnlineFlow.Instance.Busy)
            {
                ResetSeamlessMatchmaking();
                return;
            }
            choosingMatchMode=true;
            try
            {
                if(OnlineServerMode.DedicatedServerEnabled && EdgegapOnlineFlow.Instance!=null)await EdgegapOnlineFlow.Instance.LeavePartyAsync();
                else if(online!=null&&online.InParty)await online.LeavePartyAsync();
                if(online!=null&&online.InParty)
                {ResetSeamlessMatchmaking();launchMessage="Could not leave the active lobby. Please try again.";return;}
                if(coop!=null&&coop.InLobby)await coop.LeaveLobbyAsync();
                if(coop!=null&&coop.InLobby)
                {ResetSeamlessMatchmaking();launchMessage="Could not leave the active lobby. Please try again.";return;}
                OnlinePartyOverlay.Hide();
                CoopAuthority.EndMatch();
                BeginLaunch();
            }
            catch(System.Exception ex)
            {
                ResetSeamlessMatchmaking();
                launchMessage="Match could not start. Please try again.";
                Debug.LogError("DIMENSIONS FRONT: match launch failed: "+ex.Message);
            }
            finally { choosingMatchMode=false; }
        }

        private void BeginLaunch()
        {
            if (launching || !PrepareSelectedMatch()) return;
            FlushAudio();
            launchMessage=""; launching=true; launchAt=Time.unscaledTime; GUI.FocusControl(null);
            showcase.Present((HeroId)selectedHero,false);
        }
        private void BeginCoopLaunch(CoopLobbyService coop)
        {
            if(coop==null||!coop.InLobby||!coop.IsLaunching||launching)return;
            if(!AccountServerBootstrap.CloudProfileReady)
            {
                launchMessage="Wait for your Google Play cloud profile before joining this match.";
                return;
            }
            CoopMatchPlan prepared=CoopAuthority.PreparedPlan;
            if(prepared==null)
            {
                if(!coop.TryBuildMatchPlan(out prepared))
                {
                    launchMessage="Co-op match plan unavailable.";
                    return;
                }
                CoopAuthority.Prepare(prepared);
            }
            if(!CoopAuthority.BeginPreparedMatch(coop.IsHost))
            {
                launchMessage="Co-op match could not initialize.";
                return;
            }

            int localSlot=CoopRosterBuilder.FindLocalHumanSlot(CoopAuthority.ActivePlan);
            if(localSlot<0)
            {
                CoopAuthority.EndMatch();
                launchMessage="Local co-op player slot missing.";
                return;
            }

            selectedHero=(int)CoopAuthority.ActivePlan.Session.Slots[localSlot].Hero;
            PlayerHeroSelection.Select((HeroId)selectedHero);
            FlushAudio();
            launchMessage="";
            coopLaunching=true;
            launching=true;
            launchAt=Time.unscaledTime;
            GUI.FocusControl(null);
            showcase.Present((HeroId)selectedHero,false);
        }

        private void DrawLaunch()
        {
            string mode=coopLaunching&&CoopAuthority.ActivePlan!=null
                ?$"PRIVATE CO-OP  •  {CoopAuthority.ActivePlan.HumanCount} PLAYERS  /  {ArenaShopCatalog.For(CoopAuthority.ActivePlan.Arena).Name}  /  ZERO TEAM"
                :ArenaVariantRuntime.ShuffleEnabled
                    ?"MATCH 4v4  /  RANDOM OWNED ARENA  /  ZERO TEAM"
                    : "MATCH 4v4  /  "+ArenaShopCatalog.For(ArenaVariantRuntime.Selected).Name+"  /  ZERO TEAM";
            MatchLoadingPresentation.Draw(theme, coopLaunching
                ? "SYNCHRONIZING BATTLEFIELD" : "PREPARING BATTLEFIELD", mode,
                HeroName+"  /  "+Roles[selectedHero]);
        }
        private void EnterMatch()
        {
            if(!coopLaunching)
            {
                ArenaVariantRuntime.EnsureValidSelection();
                if(!ArenaUnlockInventory.Owned(ArenaVariantRuntime.Selected))
                {
                    ArenaVariantRuntime.Select(ArenaVariant.Moon);
                    launching=false;page=Page.Play;launchMessage="Locked arena blocked. Moon restored.";return;
                }
            }
            else if(!CoopAuthority.Active||CoopAuthority.ActivePlan?.Session==null)
            {
                launching=false;coopLaunching=false;page=Page.Play;launchMessage="Co-op session was lost before launch.";return;
            }

            var bootstrap=FindAnyObjectByType<Alterverse.Prototype.PrototypeBootstrap>();
            if (bootstrap==null)
            {
                launching=false;
                page=coopLaunching?Page.Coop:Page.Play;
                coopLaunching=false;
                launchMessage="Match could not start. Please try again.";
                Debug.LogError("DIMENSIONS FRONT: match bootstrap unavailable.");
                return;
            }

            bool restarting=GameObject.Find("DF_MatchWorld")!=null;
            MatchEntryCurtain.Begin();
            Alterverse.Prototype.PrototypeBootstrap.PrepareTransitionFrame();
            launching=false;visible=false;ResetSeamlessMatchmaking();MatchClock.Set(PauseReason.Result,false);MatchClock.Set(PauseReason.Menu,false);
            // Hide before building: a failed build can synchronously restore this menu.
            // Hiding afterwards would overwrite that recovery and leave a black screen.
            gameObject.SetActive(false);
            if(restarting)bootstrap.StartCoroutine(bootstrap.RestartPrototype());
            else bootstrap.BuildPrototype();
        }
    }
}









