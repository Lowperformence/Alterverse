using System.Collections.Generic;
using Alterverse.Characters;
using Alterverse.Multiplayer;
using Alterverse.Profile;
using UnityEngine;

namespace Alterverse.UI
{
    /// <summary>
    /// Online 4v4 party surface. Friends assemble privately through the Unity lobby/Relay link.
    /// When everyone is ready, the leader starts Edgegap Group Up matchmaking. Edgegap assigns
    /// both teams and a dedicated server; the match launches automatically after server handshake.
    /// </summary>
    public sealed class OnlinePartyOverlay : MonoBehaviour
    {
        private static OnlinePartyOverlay instance;
        public static bool IsOpen => instance != null && instance.open && OnlinePartyService.Instance != null && MainMenuController.IsVisible;
        public static string LastError { get; private set; } = "";
        private FrontEndTheme theme;
        private bool open;
        private bool heroPickerOpen,invitePanelOpen,inviteInbox;
        private Vector2 invitationScroll;
        private float nextFriendPoll;
        private string consumedInvitation;
        private string friendInviteCode = "";
        private TouchScreenKeyboard inviteKeyboard;
        private bool phoneHostSearching;
        private bool phoneHostLaunchTriggered;
        private float phoneHostSearchStartedAt;
        private float phoneHostSearchDuration;
        private string phoneHostStatus = "";
        private const float ReferenceHeight = 720f;
        private const float ReferenceWidth = 1500f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (instance == null)
                new GameObject("DF_OnlinePartyOverlay").AddComponent<OnlinePartyOverlay>();
        }

        public static void Show()
        {
            LastError="";
            OnlinePartyService.EnsureAvailable();
            if (instance == null) AutoCreate();
            if (instance != null)
            {instance.heroPickerOpen=false;instance.invitePanelOpen=false;instance.ResetPhoneHostSearch();instance.open=true;}
        }

        public static void Hide()
        {
            if (instance != null)
            {
                instance.ResetPhoneHostSearch();
                instance.open = false;
            }
        }

        private void ResetPhoneHostSearch()
        {
            phoneHostSearching = false;
            phoneHostLaunchTriggered = false;
            phoneHostSearchStartedAt = 0f;
            phoneHostSearchDuration = 0f;
            phoneHostStatus = "";
        }

        private void BeginPhoneHostSearch()
        {
            OnlinePartyService online = OnlinePartyService.Instance;
            if (online == null || !online.InParty || !online.IsHost || !online.AllPresentPlayersReady || online.HasHeroConflict)
                return;
            phoneHostSearching = true;
            phoneHostLaunchTriggered = false;
            phoneHostSearchStartedAt = Time.unscaledTime;
            phoneHostSearchDuration = Random.Range(2.4f, 3.5f);
            phoneHostStatus = "SEARCHING FOR OPPONENTS...";
        }

        private async System.Threading.Tasks.Task LaunchPhoneHostMatchAsync()
        {
            try
            {
                phoneHostStatus = "MATCH FOUND • SYNCING SQUAD...";
                bool started = await OnlinePlanHandshake.StartOnlineMatchAsync();
                if (!started)
                {
                    phoneHostSearching = false;
                    phoneHostLaunchTriggered = false;
                    phoneHostStatus = OnlinePlanHandshake.Status;
                }
            }
            catch (System.Exception ex)
            {
                phoneHostSearching = false;
                phoneHostLaunchTriggered = false;
                phoneHostStatus = "COULD NOT START MATCH • TRY AGAIN";
                Debug.LogWarning("DIMENSIONS FRONT HOST LOBBY: launch failed: " + ex.Message);
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // The main menu draws the backdrop and lobby in one OnGUI callback, in that order.
        // A separate callback could be sorted behind the opaque menu background.
        public static void DrawFromMenu()
        {
            if (instance != null) instance.Draw();
        }

        private void Draw()
        {
            // Play Online opens this surface; a closed party must not draw over the menu.
            if (!MainMenuController.IsVisible || MainMenuController.ReviewPromptVisible || !open || OnlineMatchLoadingScreen.IsVisible) return;

            OnlinePartyService online = OnlinePartyService.Instance;
            if (online == null) return;
            EdgegapOnlineFlow edgegap = EdgegapOnlineFlow.Instance;
            bool coopActive = CoopLobbyService.Instance != null && CoopLobbyService.Instance.InLobby;
            if (coopActive && !online.InParty)
            {
                open = false;
                return;
            }

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            bool oldEnabled = GUI.enabled;
            int oldDepth = GUI.depth;
            try
            {
                GUI.depth = -6000;
                Rect safe = Screen.safeArea;
                if (safe.width <= 0f || safe.height <= 0f) return;

                float scale = Mathf.Min(safe.height / ReferenceHeight, safe.width / ReferenceWidth);
                float menuWidth = safe.width / scale;
                float y = Screen.height - safe.yMax + (safe.height - ReferenceHeight * scale) * .5f;
                GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, y, 0f), Quaternion.identity, Vector3.one * scale);
                GUI.color = Color.white;
                GUI.enabled = true;
                theme ??= new FrontEndTheme();

                GUI.enabled=!heroPickerOpen&&!invitePanelOpen&&PartyVoiceService.Instance?.NeedsConsent!=true;
                DrawOverlay(menuWidth, online, edgegap);
                GUI.enabled=true;
                GUI.enabled=PartyVoiceService.Instance?.NeedsConsent!=true;
                if(heroPickerOpen)DrawHeroPicker(menuWidth,online,edgegap);
                if(invitePanelOpen)DrawInvitations(menuWidth,online,edgegap);
                GUI.enabled=true;
                if(PartyVoiceService.Instance?.NeedsConsent==true)DrawVoiceConsent(menuWidth);
            }
            catch (System.Exception error) when (!(error is ExitGUIException))
            {
                // A broken/initializing lobby must never leave only the menu backdrop.
                LastError="Online lobby could not open. Please try again.";
                open=false;
                Debug.LogException(error);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
                GUI.enabled = oldEnabled;
                GUI.depth = oldDepth;
            }
        }

        private void DrawOverlay(float menuWidth, OnlinePartyService online, EdgegapOnlineFlow edgegap)
        {
            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            Texture2D pixel = FrontEndTheme.Pixel;

            // Deep obsidian FUI terminal backdrop + top compass heading tape
            FrontEndTheme.Fill(new Rect(0f, 0f, menuWidth, ReferenceHeight), new Color(0.012f, 0.024f, 0.044f, 0.82f));
            bool dedicatedMode = OnlineServerMode.DedicatedServerEnabled;
            bool searchingNow = dedicatedMode
                ? (edgegap != null && edgegap.IsSearching)
                : (phoneHostSearching || OnlinePlanHandshake.Preparing);
            DimensionUiMotif.DrawDropshipBayAtmosphere(new Rect(0f, 0f, menuWidth, ReferenceHeight), pixel, iceBlue, Time.unscaledTime, searchingNow);

            float width = Mathf.Min(1220f, menuWidth - 96f);
            float left = (menuWidth - width) * .5f;

            // Stepped FUI top command header bar
            Rect headerPanel = new(left, 36f, width, 84f);
            theme.Panel(headerPanel);
            DimensionUiMotif.DrawFuiModuleFrame(headerPanel, pixel, iceBlue, 184f);
            theme.Label(new Rect(left + 10f, 37f, 174f, 16f), "SYS // R35 TACTICAL FUI", theme.Small, false);
            theme.Label(new Rect(left + 28f, 52f, width - 620f, 34f),
                dedicatedMode ? "R35 DROPSHIP  //  MATCHMAKING" : "R35 DROPSHIP  //  HOST LOBBY", theme.Title);
            theme.Label(new Rect(left + 28f, 86f, width - 620f, 20f),
                dedicatedMode
                    ? "ULTRACENTER TELEMETRY  •  4v4 TACTICAL AIRLIFT TO THE FRONT & SQUAD LINK"
                    : "PLAY WITH FRIENDS  •  HOST ON THIS DEVICE  •  4v4 SQUAD MATCHMAKING",
                theme.Small, true);

            var voice=PartyVoiceService.Instance;
            if(online.InParty&&voice!=null&&theme.Action(new Rect(left+width-550f,59f,170f,38f),voice.Status,
                enabled:!voice.Busy))
            {if(voice.MicrophoneOn)voice.Mute();else voice.AskAgain();}
            theme.StatusBadge(new Rect(left + width - 368f, 59f, 200f, 38f),
                searchingNow ? "FINDING MATCH" : online.InParty ? "SQUAD STRAPPED IN" : (dedicatedMode ? "R35 BAY READY" : "HOST LOBBY READY"),
                searchingNow ? thermalOrange : iceBlue);

            if (theme.Action(new Rect(left + width - 154f, 57f, 128f, 42f), "CLOSE"))
            {
                ResetPhoneHostSearch();
                open = false;
                return;
            }

            if (!online.InParty)
            {
                if (dedicatedMode) DrawEntry(left, width, online, edgegap);
                else DrawPhoneHostEntry(left, width, online);
                return;
            }

            if (dedicatedMode) DrawParty(left, width, online, edgegap);
            else DrawPhoneHostParty(left, width, online);
        }

        private void DrawPhoneHostEntry(float left, float width, OnlinePartyService online)
        {
            Texture2D pixel = FrontEndTheme.Pixel;
            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            bool busy = online.Busy;
            float gap = 20f;
            float colWidth = (width - gap) * .5f;
            float cardY = 136f;
            float cardH = 472f;

            // LEFT CARD: HOST FRIEND LOBBY ON THIS DEVICE
            Rect hostCard = new(left, cardY, colWidth, cardH);
            HeroId selectedHero = PlayerHeroSelection.Selected;
            theme.Panel(hostCard);
            DimensionUiMotif.DrawFuiModuleFrame(hostCard, pixel, iceBlue, 164f);
            theme.Label(new Rect(hostCard.x + 10f, hostCard.y + 1f, 154f, 16f), "SQUAD // HOST DEVICE", theme.Small, false);

            theme.StatusBadge(new Rect(hostCard.x + 24f, hostCard.y + 26f, 224f, 24f),
                "DEVICE HOST  •  UP TO 4 FRIENDS", iceBlue);
            theme.Label(new Rect(hostCard.x + 24f, hostCard.y + 56f, hostCard.width - 136f, 34f),
                "HOST FRIEND LOBBY", theme.Heading);
            theme.Label(new Rect(hostCard.x + 24f, hostCard.y + 92f, hostCard.width - 136f, 24f),
                "Host a squad lobby directly on your phone and invite up to 3 friends onto your team.",
                theme.Small, true);

            DimensionUiMotif.DrawFuiRadarScope(new Rect(hostCard.xMax - 104f, hostCard.y + 28f, 80f, 80f), pixel, iceBlue, thermalOrange, Time.unscaledTime);

            Rect heroBox = new(hostCard.x + 24f, hostCard.y + 132f, hostCard.width - 48f, 172f);
            theme.Panel(heroBox);
            DimensionUiMotif.DrawFuiModuleFrame(heroBox, pixel, iceBlue, 144f);
            theme.Label(new Rect(heroBox.x + 8f, heroBox.y + 1f, 136f, 16f), "DECRYPTOR // UNIT", theme.Small, false);
            if (theme.Action(new Rect(heroBox.xMax - 190f, heroBox.yMax - 38f, 174f, 30f), "CHOOSE HERO", enabled: !busy))
                heroPickerOpen = true;

            Rect portraitRect = new(heroBox.x + 16f, heroBox.y + 22f, 108f, 136f);
            StylizedHeroCard.Draw(portraitRect, selectedHero, pixel, Time.unscaledTime);

            float infoX = portraitRect.xMax + 20f;
            float infoW = heroBox.xMax - infoX - 18f;
            theme.Label(new Rect(infoX, heroBox.y + 24f, infoW, 20f), "ACTIVE CHAMPION LOADOUT", theme.Small, true);
            theme.FitLabel(new Rect(infoX, heroBox.y + 46f, infoW, 34f),
                HeroIdentity.NameFor(selectedHero).ToUpperInvariant(), theme.Heading);
            theme.StatusBadge(new Rect(infoX, heroBox.y + 88f, Mathf.Min(184f, infoW), 24f),
                HeroIdentity.RoleFor(selectedHero).ToString().ToUpperInvariant(), thermalOrange);

            Rect hostInfo = new(hostCard.x + 24f, hostCard.y + 320f, hostCard.width - 48f, 50f);
            theme.Panel(hostInfo);
            theme.Label(new Rect(hostInfo.x + 16f, hostInfo.y + 13f, hostInfo.width - 32f, 24f),
                busy ? "CREATING HOST LOBBY  •  GENERATING INVITE CODE..." : "HOST ON THIS DEVICE  •  SHARE CODE WITH FRIENDS  •  4v4 MATCHMAKING",
                theme.Small, true);
            if (busy)
            {
                float pulse = 0.25f + 0.75f * Mathf.PingPong(Time.unscaledTime * 1.4f, 1f);
                theme.Progress(new Rect(hostInfo.x + 16f, hostInfo.yMax - 10f, hostInfo.width - 32f, 5f), pulse);
            }

            if (theme.Action(new Rect(hostCard.x + 24f, hostCard.y + 388f, hostCard.width - 48f, 60f),
                busy ? "CREATING LOBBY..." : "CREATE HOST LOBBY", true, enabled: !busy))
                _ = online.CreatePrivatePartyAsync();

            // RIGHT CARD: JOIN FRIEND LOBBY VIA CODE OR INVITATION
            Rect joinCard = new(left + colWidth + gap, cardY, colWidth, cardH);
            theme.Panel(joinCard);
            DimensionUiMotif.DrawFuiModuleFrame(joinCard, pixel, thermalOrange, 164f);
            theme.Label(new Rect(joinCard.x + 10f, joinCard.y + 1f, 154f, 16f), "COMMS // SQUAD LINK", theme.Small, false);

            theme.StatusBadge(new Rect(joinCard.x + 24f, joinCard.y + 26f, 200f, 24f),
                "JOIN BY INVITE CODE", thermalOrange);
            theme.Label(new Rect(joinCard.x + 24f, joinCard.y + 56f, joinCard.width - 48f, 34f),
                "JOIN FRIEND LOBBY", theme.Heading);
            theme.Label(new Rect(joinCard.x + 24f, joinCard.y + 92f, joinCard.width - 48f, 24f),
                "Enter your friend's lobby invite code or accept a received party invitation.",
                theme.Small, true);

            Rect joinBox = new(joinCard.x + 24f, joinCard.y + 132f, joinCard.width - 48f, 184f);
            theme.Panel(joinBox);
            theme.Label(new Rect(joinBox.x + 18f, joinBox.y + 16f, joinBox.width - 36f, 24f),
                "HAVE A LOBBY CODE?", theme.Body);
            theme.Label(new Rect(joinBox.x + 18f, joinBox.y + 42f, joinBox.width - 36f, 20f),
                "Enter your squad leader's invite code below to join their lobby directly.",
                theme.Small, true);

            float fieldWidth = joinBox.width - 142f;
            Rect inviteField = new(joinBox.x + 18f, joinBox.y + 72f, fieldWidth, 42f);
            Event currentEvent = Event.current;
            if (Application.isMobilePlatform && currentEvent != null &&
                currentEvent.type == EventType.MouseDown && inviteField.Contains(currentEvent.mousePosition))
            {
                inviteKeyboard = TouchScreenKeyboard.Open(friendInviteCode ?? "",
                    TouchScreenKeyboardType.Default, false, false, false, false);
            }

            friendInviteCode = GUI.TextField(inviteField, friendInviteCode ?? "", 64, theme.Field);
            if (inviteKeyboard != null)
            {
                if (inviteKeyboard.status != TouchScreenKeyboard.Status.Canceled)
                    friendInviteCode = inviteKeyboard.text ?? friendInviteCode;
                if (inviteKeyboard.status == TouchScreenKeyboard.Status.Done ||
                    inviteKeyboard.status == TouchScreenKeyboard.Status.Canceled)
                    inviteKeyboard = null;
            }

            if (theme.Action(new Rect(inviteField.xMax + 8f, joinBox.y + 72f, 98f, 42f), "PASTE",
                enabled: !busy && !string.IsNullOrEmpty(GUIUtility.systemCopyBuffer)))
            {
                friendInviteCode = GUIUtility.systemCopyBuffer ?? "";
                inviteKeyboard = null;
                GUI.FocusControl(null);
            }

            if (theme.Action(new Rect(joinBox.x + 18f, joinBox.y + 126f, joinBox.width - 36f, 44f), "JOIN LOBBY",
                true, enabled: !busy && OnlinePartyService.NormalizeJoinCode(friendInviteCode).Length >= 4))
                _ = online.JoinByCodeAsync(OnlinePartyService.NormalizeJoinCode(friendInviteCode));

            int inviteCount = SocialService.Instance?.Friends?.partyInvites?.Length ?? 0;
            Rect inboxBox = new(joinCard.x + 24f, joinCard.y + 332f, joinCard.width - 48f, 116f);
            theme.Panel(inboxBox);
            theme.Label(new Rect(inboxBox.x + 18f, inboxBox.y + 14f, inboxBox.width - 36f, 24f),
                "FRIEND INVITATIONS", theme.Body);
            theme.Label(new Rect(inboxBox.x + 18f, inboxBox.y + 38f, inboxBox.width - 36f, 20f),
                inviteCount > 0 ? $"{inviteCount} pending squad invitation(s) waiting in your inbox." : "Check invitations sent by friends or share the game link.",
                theme.Small, true);
            if (theme.Action(new Rect(inboxBox.x + 18f, inboxBox.y + 66f, inboxBox.width - 36f, 38f),
                inviteCount > 0 ? $"INVITATIONS ({inviteCount})" : "RECEIVED INVITATIONS", inviteCount > 0))
            {
                invitePanelOpen = true;
                inviteInbox = true;
            }

            // BOTTOM STATUS BAR
            Rect footerBar = new(left, 622f, width, 54f);
            theme.Panel(footerBar);
            string state = !string.IsNullOrEmpty(online.LastError) ? online.LastError :
                GameInviteShare.Status.Length > 0 ? GameInviteShare.Status : online.Status;
            theme.FitLabel(new Rect(footerBar.x + 24f, footerBar.y + 14f, footerBar.width - 270f, 26f),
                string.IsNullOrEmpty(state) ? "HOST LOBBY READY  •  CREATE A LOBBY OR JOIN WITH A FRIEND'S CODE" : state,
                theme.Small, true);
            if (theme.Action(new Rect(left + width - 230, 630, 208, 36), "INVITE TO GAME", enabled: !GameInviteShare.Busy))
                _ = GameInviteShare.ShareAsync();
        }

        private void DrawPhoneHostParty(float left, float width, OnlinePartyService online)
        {
            Texture2D pixel = FrontEndTheme.Pixel;
            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            bool isSearching = phoneHostSearching || OnlinePlanHandshake.Preparing;
            bool matchFound = phoneHostLaunchTriggered || OnlinePlanHandshake.Preparing;
            bool busy = online.Busy || OnlinePlanHandshake.Preparing;

            // TOP SQUAD STATUS BAR
            Rect statusDeck = new(left, 132f, width, 78f);
            theme.Panel(statusDeck);
            DimensionUiMotif.DrawFuiModuleFrame(statusDeck, pixel, matchFound ? thermalOrange : iceBlue, 174f);

            theme.Label(new Rect(left + 26f, 146f, 440f, 18f), "HOST LOBBY  •  4v4 HOT ZONE", theme.Small, true);
            theme.Label(new Rect(left + 26f, 164f, 440f, 34f),
                matchFound ? "MATCH FOUND  •  LAUNCHING" : isSearching ? "SEARCHING FOR PLAYERS" : "PREPARE YOUR SQUAD", theme.Heading);

            theme.Label(new Rect(left + 490f, 146f, 240f, 24f),
                $"SQUAD SLOTS  {online.PartyPlayerCount} / {online.PartyCapacity}", theme.Body);
            theme.Label(new Rect(left + 490f, 172f, 240f, 20f),
                "4v4  •  STANDARD MATCHMAKING", theme.Small, true);
            theme.StatusBadge(new Rect(left + width - 388f, 154f, 196f, 34f),
                matchFound ? "MATCH FOUND" : isSearching ? "FINDING MATCH" : "HOST LOBBY",
                matchFound ? thermalOrange : iceBlue);

            if (theme.Action(new Rect(left + width - 178f, 149f, 154f, 44f),
                "LEAVE PARTY", enabled: !online.Busy && !OnlinePlanHandshake.Preparing))
            {
                ResetPhoneHostSearch();
                _ = online.LeavePartyAsync();
            }

            if (isSearching)
            {
                float pulse = 0.2f + 0.8f * Mathf.PingPong(Time.unscaledTime * 1.35f, 1f);
                theme.Progress(new Rect(statusDeck.x + 24f, statusDeck.yMax - 8f, statusDeck.width - 48f, 4f), matchFound ? 1f : pulse);
            }

            // 4-PLAYER SQUAD ROSTER CARDS
            const int slots = OnlinePartyService.MaxPartyPlayers;
            const float playerGap = 14f;
            float playerW = (width - playerGap * (slots - 1)) / slots;
            IReadOnlyList<OnlinePartyService.MemberView> members = online.Members;

            for (int slot = 0; slot < slots; slot++)
            {
                float x = left + slot * (playerW + playerGap);
                Rect cardRect = new(x, 222f, playerW, 252f);
                theme.Panel(cardRect);
                DimensionUiMotif.DrawFuiModuleFrame(cardRect, pixel, iceBlue, 134f);

                if (slot >= members.Count)
                {
                    theme.Label(new Rect(x + 18f, 242f, playerW - 36f, 20f), $"R35 JUMP SEAT 0{slot + 1}", theme.Small, true);
                    Rect openBadge = new(x + 24f, 316f, playerW - 48f, 38f);
                    theme.StatusBadge(openBadge, isSearching ? "MATCHING" : "OPEN SLOT",
                        isSearching ? iceBlue : FrontEndTheme.Muted);
                    theme.Center(new Rect(x + 14f, 368f, playerW - 28f, 24f),
                        isSearching ? "FINDING TEAMMATE" : "WAITING FOR FRIENDS");
                    theme.Center(new Rect(x + 14f, 396f, playerW - 28f, 20f),
                        isSearching ? "AUTO SQUAD FILL" : "SHARE INVITE CODE BELOW");
                    continue;
                }

                OnlinePartyService.MemberView member = members[slot];
                if (member.IsLocal)
                    theme.Frame(cardRect, true);

                string role = member.IsHost ? "PARTY LEADER" : $"SQUAD MEMBER 0{slot + 1}";
                if (member.IsLocal) role += "  •  YOU";
                theme.FitLabel(new Rect(x + 16f, 240f, playerW - 32f, 20f), role, theme.Small, true);

                Rect miniHero = new(x + 16f, 262f, 84f, 102f);
                StylizedHeroCard.Draw(miniHero, member.Hero, pixel, Time.unscaledTime + slot * .4f);

                float textX = miniHero.xMax + 14f;
                float textW = playerW - (textX - x) - 14f;
                theme.FitLabel(new Rect(textX, 264f, textW, 28f), member.DisplayName, theme.Heading);
                theme.FitLabel(new Rect(textX, 296f, textW, 24f),
                    HeroIdentity.NameFor(member.Hero).ToUpperInvariant(), theme.Body);
                theme.StatusBadge(new Rect(textX, 326f, Mathf.Min(156f, textW), 24f),
                    HeroIdentity.RoleFor(member.Hero).ToString().ToUpperInvariant(), thermalOrange);

                theme.StatusBadge(new Rect(x + 16f, 376f, playerW - 32f, 28f),
                    member.Ready ? "READY" : "NOT READY",
                    member.Ready ? iceBlue : thermalOrange);

                if (member.IsLocal)
                {
                    bool editable = online.CanEditParty && !isSearching;
                    if (theme.Action(new Rect(x + 16f, 414f, playerW * .48f - 20f, 44f), "CHOOSE HERO", enabled: editable))
                        heroPickerOpen = true;
                    float readyX = x + playerW * .48f;
                    float readyW = playerW * .52f - 16f;
                    string readyText = online.LocalReady ? "UNREADY" : "READY";
                    if (theme.Action(new Rect(readyX, 414f, readyW, 44f), readyText, true,
                        enabled: editable && (online.LocalReady || !online.HasHeroConflict)))
                        _ = online.SetLocalReadyAsync(!online.LocalReady);
                }
                else
                {
                    theme.Center(new Rect(x + 16f, 422f, playerW - 32f, 26f),
                        member.Ready ? "LOCKED IN FOR DEPLOYMENT" : "SELECTING LOADOUT...");
                }
            }

            // MATCH LAUNCH COMMAND BAR
            Rect commandDeck = new(left, 488f, width, 102f);
            theme.Panel(commandDeck);
            DimensionUiMotif.DrawFuiModuleFrame(commandDeck, pixel, iceBlue, 184f);

            bool linkReady = online.PlayerCount <= 1 || CoopNetworkBootstrap.IsLinkReadyForPlayers(online.PlayerCount);
            string searchText;
            bool searchEnabled;
            if (!online.IsHost)
            {
                searchText = OnlinePlanHandshake.Preparing ? "SYNCING MATCH" : "WAITING FOR LEADER";
                searchEnabled = false;
            }
            else if (isSearching)
            {
                searchText = matchFound ? "LAUNCHING..." : "CANCEL SEARCH";
                searchEnabled = !matchFound && !OnlinePlanHandshake.Preparing;
            }
            else if (online.HasHeroConflict)
            {
                searchText = "HERO CONFLICT";
                searchEnabled = false;
            }
            else if (!online.AllPresentPlayersReady)
            {
                searchText = "WAITING READY";
                searchEnabled = false;
            }
            else if (!linkReady)
            {
                searchText = "CONNECTING FRIENDS";
                searchEnabled = false;
            }
            else
            {
                searchText = "FIND MATCH";
                searchEnabled = !busy;
            }

            float actionY = 511f;
            float searchX = left + width - 488f;
            float startX = left + width - 246f;
            if (theme.Action(new Rect(searchX, actionY, 226f, 56f), searchText, true,
                selected: isSearching, enabled: searchEnabled))
            {
                if (isSearching) ResetPhoneHostSearch();
                else BeginPhoneHostSearch();
            }

            float searchSeconds = phoneHostSearching ? Mathf.Max(0f, Time.unscaledTime - phoneHostSearchStartedAt) : 0f;
            int totalSec = Mathf.FloorToInt(searchSeconds);
            string elapsedClock = $"{totalSec / 60:00}:{totalSec % 60:00}";
            string badgeText = matchFound
                ? "MATCH FOUND"
                : isSearching
                    ? $"QUEUE  •  {elapsedClock}"
                    : "4v4 MATCH";
            theme.StatusBadge(new Rect(startX, actionY + 11f, 220f, 34f),
                badgeText, isSearching ? FrontEndTheme.Positive : FrontEndTheme.Zero);

            string partyState = online.HasHeroConflict
                ? "CHOOSE DIFFERENT HEROES"
                : matchFound
                    ? "MATCH FOUND  •  SYNCHRONIZING SQUAD"
                    : isSearching
                        ? $"FINDING OPPONENTS  •  {elapsedClock}"
                        : !linkReady
                            ? "CONNECTING FRIENDS TO HOST..."
                            : online.AllPresentPlayersReady
                                ? "ALL FRIENDS READY  •  START MATCHMAKING"
                                : "HOST LOBBY  •  READY UP";
            theme.Label(new Rect(left + 26f, 502f, width - 530f, 28f), partyState, theme.Heading);
            string subLine = $"SQUAD {online.PartyPlayerCount}/{online.PartyCapacity}  •  ALL FRIENDS ON TEAM ZERO  •  4v4 HOT ZONE";
            theme.FitLabel(new Rect(left + 26f, 532f, width - 530f, 22f), subLine, theme.Small, true);
            string statusLine = !string.IsNullOrEmpty(phoneHostStatus)
                ? phoneHostStatus
                : OnlinePlanHandshake.Preparing
                    ? OnlinePlanHandshake.Status
                    : "HOST READY  •  SHARE INVITE CODE OR PRESS FIND MATCH";
            theme.FitLabel(new Rect(left + 26f, 556f, width - 530f, 20f), statusLine, theme.Small, true);

            // INVITE CODE BAR
            Rect inviteBar = new(left, 602f, width, 74f);
            theme.Panel(inviteBar);

            string codeValue = online.JoinCode.Length > 0 ? online.JoinCode : "WAITING";
            theme.Label(new Rect(left + 26f, 616f, 200f, 24f), "FRIEND INVITE CODE", theme.Small, true);
            theme.StatusBadge(new Rect(left + 220f, 612f, 196f, 32f), codeValue,
                online.JoinCode.Length > 0 ? FrontEndTheme.Accent : FrontEndTheme.Muted);

            if (theme.Action(new Rect(left + width - 234f, 610f, 208f, 38f),
                "INVITE FRIENDS", enabled: online.JoinCode.Length > 0 && !isSearching))
            { invitePanelOpen = true; inviteInbox = false; }

            if (theme.Action(new Rect(left + width - 456f, 610f, 210f, 38f), "INVITE TO GAME", enabled: !GameInviteShare.Busy))
                _ = GameInviteShare.ShareAsync();

            string state = !string.IsNullOrEmpty(online.LastError)
                ? online.LastError
                : GameInviteShare.Status.Length > 0
                    ? GameInviteShare.Status
                    : "SHARE YOUR INVITE CODE WITH UP TO 3 FRIENDS TO PLAY TOGETHER ON THE SAME TEAM";
            theme.FitLabel(new Rect(left + 26f, 646f, width - 280f, 22f), state, theme.Small, true);
        }

        private void DrawEntry(float left, float width, OnlinePartyService online, EdgegapOnlineFlow edgegap)
        {
            Texture2D pixel = FrontEndTheme.Pixel;
            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            bool busy = online.Busy || (edgegap != null && edgegap.Busy);
            bool searching = edgegap != null && edgegap.IsSearching;
            float gap = 20f;
            float colWidth = (width - gap) * .5f;
            float cardY = 136f;
            float cardH = 472f;

            // LEFT CARD: 4v4 QUICK MATCH DEPLOYMENT
            Rect quickCard = new(left, cardY, colWidth, cardH);
            HeroId selectedHero = PlayerHeroSelection.Selected;
            theme.Panel(quickCard);
            DimensionUiMotif.DrawFuiModuleFrame(quickCard, pixel, iceBlue, 164f);
            theme.Label(new Rect(quickCard.x + 10f, quickCard.y + 1f, 154f, 16f), "ULTRACENTER // QUEUE", theme.Small, false);

            theme.StatusBadge(new Rect(quickCard.x + 24f, quickCard.y + 26f, 200f, 24f),
                "SOLO / INSTANT QUEUE", iceBlue);
            theme.Label(new Rect(quickCard.x + 24f, quickCard.y + 56f, quickCard.width - 136f, 34f),
                "QUICK MATCH 4v4", theme.Heading);
            theme.Label(new Rect(quickCard.x + 24f, quickCard.y + 92f, quickCard.width - 136f, 24f),
                "Board an R35 transport immediately and fly straight to an active 4v4 Hot Zone front.",
                theme.Small, true);

            // Top-down spacecraft FUI radar scope in top-right corner of Quick Match card
            DimensionUiMotif.DrawFuiRadarScope(new Rect(quickCard.xMax - 104f, quickCard.y + 28f, 80f, 80f), pixel, iceBlue, thermalOrange, Time.unscaledTime);

            // Active Hero Loadout Preview Card
            Rect heroBox = new(quickCard.x + 24f, quickCard.y + 132f, quickCard.width - 48f, 172f);
            theme.Panel(heroBox);
            DimensionUiMotif.DrawFuiModuleFrame(heroBox, pixel, iceBlue, 144f);
            theme.Label(new Rect(heroBox.x + 8f, heroBox.y + 1f, 136f, 16f), "DECRYPTOR // UNIT", theme.Small, false);
            if(theme.Action(new Rect(heroBox.xMax-190f,heroBox.yMax-38f,174f,30f),"CHOOSE HERO",enabled:!busy))heroPickerOpen=true;

            Rect portraitRect = new(heroBox.x + 16f, heroBox.y + 22f, 108f, 136f);
            StylizedHeroCard.Draw(portraitRect, selectedHero, pixel, Time.unscaledTime);

            float infoX = portraitRect.xMax + 20f;
            float infoW = heroBox.xMax - infoX - 18f;
            theme.Label(new Rect(infoX, heroBox.y + 24f, infoW, 20f), "ACTIVE CHAMPION LOADOUT", theme.Small, true);
            theme.FitLabel(new Rect(infoX, heroBox.y + 46f, infoW, 34f),
                HeroIdentity.NameFor(selectedHero).ToUpperInvariant(), theme.Heading);
            theme.StatusBadge(new Rect(infoX, heroBox.y + 88f, Mathf.Min(184f, infoW), 24f),
                HeroIdentity.RoleFor(selectedHero).ToString().ToUpperInvariant(), thermalOrange);


            // Matchmaking status strip
            Rect queueInfo = new(quickCard.x + 24f, quickCard.y + 320f, quickCard.width - 48f, 50f);
            theme.Panel(queueInfo);
            theme.Label(new Rect(queueInfo.x + 16f, queueInfo.y + 13f, queueInfo.width - 32f, 24f),
                busy ? "R35 AIRBORNE  •  FLYING TO THE FRONT & LOCKING DROP ZONE..." : "R35 TRANSPORT STANDBY  •  TWIN TURBINES READY  •  AUTO SQUAD FILL",
                theme.Small, true);
            if (busy || searching)
            {
                float pulse = 0.25f + 0.75f * Mathf.PingPong(Time.unscaledTime * 1.4f, 1f);
                theme.Progress(new Rect(queueInfo.x + 16f, queueInfo.yMax - 10f, queueInfo.width - 32f, 5f), pulse);
            }

            if (theme.Action(new Rect(quickCard.x + 24f, quickCard.y + 388f, quickCard.width - 48f, 60f),
                busy ? "SEARCHING..." : "FIND MATCH", true,
                enabled: !busy && edgegap != null))
                _ = edgegap.QuickSearchAsync();

            // RIGHT CARD: FRIEND SQUAD & INVITE CODE LINK
            Rect partyCard = new(left + colWidth + gap, cardY, colWidth, cardH);
            theme.Panel(partyCard);
            DimensionUiMotif.DrawFuiModuleFrame(partyCard, pixel, iceBlue, 164f);
            theme.Label(new Rect(partyCard.x + 10f, partyCard.y + 1f, 154f, 16f), "COMMS // SQUAD LINK", theme.Small, false);

            theme.StatusBadge(new Rect(partyCard.x + 24f, partyCard.y + 26f, 200f, 24f),
                "CO-OP SQUAD LINK", thermalOrange);
            theme.Label(new Rect(partyCard.x + 24f, partyCard.y + 56f, partyCard.width - 48f, 34f),
                "PLAY WITH FRIENDS", theme.Heading);
            theme.Label(new Rect(partyCard.x + 24f, partyCard.y + 92f, partyCard.width - 48f, 24f),
                "Create a private 4-player squad on one team or join via code.",
                theme.Small, true);

            // Create Party Sub-Panel
            Rect createBox = new(partyCard.x + 24f, partyCard.y + 132f, partyCard.width - 48f, 138f);
            theme.Panel(createBox);
            theme.Label(new Rect(createBox.x + 18f, createBox.y + 14f, createBox.width - 36f, 24f),
                "HOST A PRIVATE 4-PLAYER SQUAD", theme.Body);
            theme.Label(new Rect(createBox.x + 18f, createBox.y + 40f, createBox.width - 36f, 22f),
                "Generate an invite code, lock heroes with friends, and queue together.",
                theme.Small, true);
            if (theme.Action(new Rect(createBox.x + 18f, createBox.y + 74f, createBox.width - 36f, 48f),
                "CREATE FRIEND PARTY", true, enabled: !busy))
                _ = online.CreatePrivatePartyAsync();

            // Join By Invite Code Sub-Panel
            Rect joinBox = new(partyCard.x + 24f, partyCard.y + 286f, partyCard.width - 48f, 162f);
            theme.Panel(joinBox);
            theme.Label(new Rect(joinBox.x + 18f, joinBox.y + 14f, joinBox.width - 36f, 24f),
                "HAVE AN INVITE CODE?", theme.Body);
            theme.Label(new Rect(joinBox.x + 18f, joinBox.y + 38f, joinBox.width - 36f, 20f),
                "Enter your squad leader's invite code below to link directly.",
                theme.Small, true);

            float fieldWidth = joinBox.width - 142f;
            Rect inviteField = new(joinBox.x + 18f, joinBox.y + 64f, fieldWidth, 40f);
            Event currentEvent = Event.current;
            if (Application.isMobilePlatform && currentEvent != null &&
                currentEvent.type == EventType.MouseDown && inviteField.Contains(currentEvent.mousePosition))
            {
                inviteKeyboard = TouchScreenKeyboard.Open(friendInviteCode ?? "",
                    TouchScreenKeyboardType.Default, false, false, false, false);
            }

            friendInviteCode = GUI.TextField(inviteField, friendInviteCode ?? "", 64, theme.Field);
            if (inviteKeyboard != null)
            {
                if (inviteKeyboard.status != TouchScreenKeyboard.Status.Canceled)
                    friendInviteCode = inviteKeyboard.text ?? friendInviteCode;
                if (inviteKeyboard.status == TouchScreenKeyboard.Status.Done ||
                    inviteKeyboard.status == TouchScreenKeyboard.Status.Canceled)
                    inviteKeyboard = null;
            }

            if (theme.Action(new Rect(inviteField.xMax + 8f, joinBox.y + 64f, 98f, 40f), "PASTE",
                enabled: !busy && !string.IsNullOrEmpty(GUIUtility.systemCopyBuffer)))
            {
                friendInviteCode = GUIUtility.systemCopyBuffer ?? "";
                inviteKeyboard = null;
                GUI.FocusControl(null);
            }

            if (theme.Action(new Rect(joinBox.x + 18f, joinBox.y + 112f, joinBox.width - 36f, 40f), "JOIN PARTY",
                true, enabled: !busy && OnlinePartyService.NormalizeJoinCode(friendInviteCode).Length >= 4))
                _ = online.JoinByCodeAsync(OnlinePartyService.NormalizeJoinCode(friendInviteCode));

            // BOTTOM STATUS BAR
            Rect footerBar = new(left, 622f, width, 54f);
            theme.Panel(footerBar);
            string state = !string.IsNullOrEmpty(online.LastError) ? online.LastError :
                edgegap != null && !string.IsNullOrEmpty(edgegap.LastError) ?
                edgegap.LastError : GameInviteShare.Status.Length>0?GameInviteShare.Status:online.Status;
            theme.FitLabel(new Rect(footerBar.x + 24f, footerBar.y + 14f, footerBar.width - 500f, 26f),
                string.IsNullOrEmpty(state) ? "ONLINE SERVICES READY  •  SELECT QUICK MATCH OR CREATE A FRIEND PARTY" : state,
                theme.Small, true);
            if(theme.Action(new Rect(left+width-230,630,208,36),"INVITE TO GAME",enabled:!GameInviteShare.Busy))_=GameInviteShare.ShareAsync();
            int inviteCount=SocialService.Instance?.Friends?.partyInvites?.Length??0;
            if(inviteCount>0&&theme.Action(new Rect(left+width-450,630,208,36),"INVITATIONS ("+inviteCount+")",true))
            {invitePanelOpen=true;inviteInbox=true;}
        }

        private void DrawParty(float left, float width, OnlinePartyService online, EdgegapOnlineFlow edgegap)
        {
            Texture2D pixel = FrontEndTheme.Pixel;
            Color iceBlue = DimensionUiMotif.FuiIceBlue;
            Color thermalOrange = DimensionUiMotif.FuiThermalOrange;
            bool edgegapSearching = edgegap != null && edgegap.IsSearching;
            bool matchFound = edgegapSearching && EdgegapMatchmakerClient.Instance?.HasAssignment == true;
            bool busy = online.Busy || (edgegap != null && edgegap.Busy);

            // TOP SQUAD STATUS BAR
            Rect statusDeck = new(left, 132f, width, 78f);
            theme.Panel(statusDeck);
            DimensionUiMotif.DrawFuiModuleFrame(statusDeck, pixel, iceBlue, 174f);

            theme.Label(new Rect(left + 26f, 146f, 440f, 18f), "SQUAD LOBBY  •  4v4 HOT ZONE", theme.Small, true);
            theme.Label(new Rect(left + 26f, 164f, 440f, 34f),
                matchFound ? "CONNECTING TO MATCH" : edgegapSearching ? "SEARCHING FOR PLAYERS" : "PREPARE YOUR SQUAD", theme.Heading);

            theme.Label(new Rect(left + 490f, 146f, 240f, 24f),
                $"SQUAD SLOTS  {online.PartyPlayerCount} / {online.PartyCapacity}", theme.Body);
            theme.Label(new Rect(left + 490f, 172f, 240f, 20f),
                "4v4  •  AUTO TEAM FILL", theme.Small, true);
            theme.StatusBadge(new Rect(left + width - 388f, 154f, 196f, 34f),
                matchFound ? "MATCH FOUND" : edgegapSearching ? "FINDING MATCH" : "MATCH LOBBY",
                matchFound ? thermalOrange : iceBlue);

            if (theme.Action(new Rect(left + width - 178f, 149f, 154f, 44f),
                "LEAVE PARTY", enabled: !online.Busy))
            {
                if (edgegap != null) _ = edgegap.LeavePartyAsync();
                else _ = online.LeavePartyAsync();
            }

            if (edgegapSearching)
            {
                float pulse = 0.2f + 0.8f * Mathf.PingPong(Time.unscaledTime * 1.35f, 1f);
                theme.Progress(new Rect(statusDeck.x + 24f, statusDeck.yMax - 8f, statusDeck.width - 48f, 4f), pulse);
            }

            // 4-PLAYER SQUAD ROSTER CARDS
            const int slots = OnlinePartyService.MaxPartyPlayers;
            const float playerGap = 14f;
            float playerW = (width - playerGap * (slots - 1)) / slots;
            IReadOnlyList<OnlinePartyService.MemberView> members = online.Members;

            for (int slot = 0; slot < slots; slot++)
            {
                float x = left + slot * (playerW + playerGap);
                Rect cardRect = new(x, 222f, playerW, 252f);
                theme.Panel(cardRect);
                DimensionUiMotif.DrawFuiModuleFrame(cardRect, pixel, iceBlue, 134f);

                if (slot >= members.Count)
                {
                    theme.Label(new Rect(x + 18f, 242f, playerW - 36f, 20f), $"R35 JUMP SEAT 0{slot + 1}", theme.Small, true);
                    Rect openBadge = new(x + 24f, 316f, playerW - 48f, 38f);
                    theme.StatusBadge(openBadge, edgegapSearching ? "RESERVED" : "OPEN SLOT",
                        edgegapSearching ? iceBlue : FrontEndTheme.Muted);
                    theme.Center(new Rect(x + 14f, 368f, playerW - 28f, 24f),
                        edgegapSearching ? "FINDING A MATCH" : "WAITING FOR PLAYERS");
                    theme.Center(new Rect(x + 14f, 396f, playerW - 28f, 20f),
                        edgegapSearching ? "AUTO-FILL TEAMMATE" : "SHARE INVITE CODE BELOW");
                    continue;
                }

                OnlinePartyService.MemberView member = members[slot];
                if (member.IsLocal)
                    theme.Frame(cardRect, true);

                string role = member.IsHost ? "PARTY LEADER" : $"SQUAD MEMBER 0{slot + 1}";
                if (member.IsLocal) role += "  •  YOU";
                theme.FitLabel(new Rect(x + 16f, 240f, playerW - 32f, 20f), role, theme.Small, true);

                // Large 3D Hero Mini-Portrait + Clean Player Identity Stack
                Rect miniHero = new(x + 16f, 262f, 84f, 102f);
                StylizedHeroCard.Draw(miniHero, member.Hero, pixel, Time.unscaledTime + slot * .4f);

                float textX = miniHero.xMax + 14f;
                float textW = playerW - (textX - x) - 14f;
                theme.FitLabel(new Rect(textX, 264f, textW, 28f), member.DisplayName, theme.Heading);
                theme.FitLabel(new Rect(textX, 296f, textW, 24f),
                    HeroIdentity.NameFor(member.Hero).ToUpperInvariant(), theme.Body);
                theme.StatusBadge(new Rect(textX, 326f, Mathf.Min(156f, textW), 24f),
                    HeroIdentity.RoleFor(member.Hero).ToString().ToUpperInvariant(), thermalOrange);

                theme.StatusBadge(new Rect(x + 16f, 376f, playerW - 32f, 28f),
                    member.Ready ? "READY" : "NOT READY",
                    member.Ready ? iceBlue : thermalOrange);

                if (member.IsLocal)
                {
                    bool editable = online.CanEditParty && !edgegapSearching;
                    if(theme.Action(new Rect(x+16f,414f,playerW*.48f-20f,44f),"CHOOSE HERO",enabled:editable))heroPickerOpen=true;
                    float readyX = x + playerW*.48f;
                    float readyW = playerW*.52f-16f;
                    string readyText = online.LocalReady ? "UNREADY" : "READY";
                    if (theme.Action(new Rect(readyX, 414f, readyW, 44f), readyText, true,
                        enabled: editable && (online.LocalReady || !online.HasHeroConflict)))
                        _ = online.SetLocalReadyAsync(!online.LocalReady);
                }
                else
                {
                    theme.Center(new Rect(x + 16f, 422f, playerW - 32f, 26f),
                        member.Ready ? "LOCKED IN FOR DEPLOYMENT" : "SELECTING LOADOUT...");
                }
            }

            // MATCH LAUNCH & INVITE CODE COMMAND BAR
            Rect commandDeck = new(left, 488f, width, 102f);
            theme.Panel(commandDeck);
            DimensionUiMotif.DrawFuiModuleFrame(commandDeck, pixel, iceBlue, 184f);

            string searchText;
            bool searchEnabled;
            if (!online.IsHost)
            {
                searchText = edgegapSearching ? "LEADER IS SEARCHING" : "WAITING FOR LEADER";
                searchEnabled = false;
            }
            else if (edgegapSearching)
            {
                searchText = "CANCEL SEARCH";
                searchEnabled = edgegap.CanCancelSearch;
            }
            else if (online.HasHeroConflict)
            {
                searchText = "HERO CONFLICT";
                searchEnabled = false;
            }
            else if (!online.AllPresentPlayersReady)
            {
                searchText = "WAITING READY";
                searchEnabled = false;
            }
            else
            {
                searchText = "FIND MATCH";
                searchEnabled = !busy && edgegap != null;
            }

            float actionY = 511f;
            float searchX = left + width - 488f;
            float startX = left + width - 246f;
            if (theme.Action(new Rect(searchX, actionY, 226f, 56f), searchText, true,
                selected: edgegapSearching, enabled: searchEnabled))
            {
                if (edgegapSearching) _ = edgegap.CancelSearchAsync();
                else _ = edgegap.BeginSearchAsync();
            }

            bool canAiFill = edgegapSearching && !matchFound && edgegap != null && edgegap.CanDeployImmediateAiFill;
            float searchSeconds = edgegap != null ? edgegap.SearchElapsedSeconds : 0f;
            int totalSec = Mathf.FloorToInt(searchSeconds);
            string elapsedClock = $"{totalSec / 60:00}:{totalSec % 60:00}";

            if (canAiFill)
            {
                if (theme.Action(new Rect(startX, actionY, 226f, 56f), "DEPLOY NOW (AI FILL)", true,
                    enabled: !online.Busy))
                    MainMenuController.LaunchImmediateTacticalAiMatch();
            }
            else
            {
                string autoText = matchFound
                    ? "SERVER LOCKED"
                    : edgegapSearching
                        ? $"QUEUE  •  {elapsedClock}"
                        : "4v4 ONLINE";
                theme.StatusBadge(new Rect(startX, actionY + 11f, 220f, 34f),
                    autoText, edgegapSearching ? FrontEndTheme.Positive : FrontEndTheme.Zero);
            }

            string partyState = online.HasHeroConflict
                ? "CHOOSE DIFFERENT HEROES"
                : matchFound
                    ? "CONNECTING TO GAME SERVER"
                    : canAiFill
                        ? $"SEARCHING ({elapsedClock})  •  INSTANT AI SQUAD READY"
                        : edgegapSearching
                            ? $"FINDING OPPONENTS  •  {elapsedClock}"
                            : online.AllPresentPlayersReady
                                ? "ALL FRIENDS READY  •  START MATCHMAKING"
                                : "MATCH LOBBY  •  READY UP";
            theme.Label(new Rect(left + 26f, 502f, width - 530f, 28f), partyState, theme.Heading);
            string subLine = canAiFill
                ? "PRESS 'DEPLOY NOW (AI FILL)' TO LAUNCH IMMEDIATELY VIA R35 DROPSHIP WITH AI SQUADS"
                : edgegapSearching && !matchFound
                    ? $"PARTY {online.PartyPlayerCount}/{online.PartyCapacity}  •  INSTANT AI FILL UNLOCKS IN {Mathf.CeilToInt(Mathf.Max(1f, EdgegapOnlineFlow.TacticalAiFillThresholdSeconds - searchSeconds))}S"
                    : $"PARTY {online.PartyPlayerCount}/{online.PartyCapacity}  •  TWO TEAMS OF FOUR  •  HOT ZONE";
            theme.FitLabel(new Rect(left + 26f, 532f, width - 530f, 22f),
                subLine, theme.Small, true);
            theme.FitLabel(new Rect(left + 26f, 556f, width - 530f, 20f),
                edgegap != null ? edgegap.Status : "CONNECTING TO MATCHMAKING...", theme.Small, true);

            // INVITE CODE BAR
            Rect inviteBar = new(left, 602f, width, 74f);
            theme.Panel(inviteBar);

            string codeValue = online.JoinCode.Length > 0 ? online.JoinCode : "WAITING";
            theme.Label(new Rect(left + 26f, 616f, 200f, 24f), "FRIEND INVITE CODE", theme.Small, true);
            theme.StatusBadge(new Rect(left + 220f, 612f, 196f, 32f), codeValue,
                online.JoinCode.Length > 0 ? FrontEndTheme.Accent : FrontEndTheme.Muted);

            if (theme.Action(new Rect(left + width - 234f, 610f, 208f, 38f),
                "INVITE FRIENDS", enabled: online.JoinCode.Length > 0 && !online.MatchmakingLocked))
                {invitePanelOpen=true;inviteInbox=false;}

            if(theme.Action(new Rect(left+width-456f,610f,210f,38f),"INVITE TO GAME",enabled:!GameInviteShare.Busy))
                _=GameInviteShare.ShareAsync();
            string state;
            if (edgegap != null && !string.IsNullOrEmpty(edgegap.LastError)) state = edgegap.LastError;
            else if (!string.IsNullOrEmpty(online.LastError)) state = online.LastError;
            else state = GameInviteShare.Status.Length>0?GameInviteShare.Status:DedicatedOnlineMatchHandshake.Status;
            theme.FitLabel(new Rect(left + 26f, 646f, width - 280f, 22f),
                string.IsNullOrEmpty(state) ? "SHARE YOUR INVITE CODE WITH UP TO 3 FRIENDS TO LOCK IN ON THE SAME TEAM" : state,
                theme.Small, true);
        }

        private void DrawHeroPicker(float menuWidth,OnlinePartyService online,EdgegapOnlineFlow edgegap)
        {
            FrontEndTheme.Fill(new Rect(0,0,menuWidth,ReferenceHeight),new Color(0,0,0,.84f));
            float width=Mathf.Min(1180,menuWidth-80),left=(menuWidth-width)/2;
            Rect panel=new(left,210,width,290);theme.Panel(panel);
            theme.Label(new Rect(left+24,230,width-48,32),"CHOOSE HERO",theme.Heading);
            theme.Label(new Rect(left+24,267,width-48,24),"One hero per team. Locked and taken heroes cannot be selected.",theme.Small,true);
            HeroId selected=online.InParty?online.LocalHero:PlayerHeroSelection.Selected;
            bool editable=!online.Busy&&(OnlineServerMode.DedicatedServerEnabled?edgegap?.IsSearching!=true:(!phoneHostSearching&&!OnlinePlanHandshake.Preparing))&&(!online.InParty||online.CanEditParty);
            LobbyHeroPicker.Draw(theme,new Rect(left+24,305,width-48,125),selected,editable,
                hero=>!online.InParty||!online.HeroBlockedForLocal(hero),hero=>_=PickHeroAsync(online,hero));
            if(theme.Action(new Rect(left+width-190,447,166,36),"CLOSE"))heroPickerOpen=false;
        }
        private async System.Threading.Tasks.Task PickHeroAsync(OnlinePartyService online,HeroId hero)
        {
            if(online.InParty&&!await online.SetLocalHeroAsync(hero))return;
            MainMenuController.SelectLobbyHero(hero);heroPickerOpen=false;
        }

        private void Update()
        {
            if (!open || !MainMenuController.IsVisible || OnlineMatchLoadingScreen.IsVisible)
            {
                if (phoneHostSearching) ResetPhoneHostSearch();
                return;
            }

            if (!OnlineServerMode.DedicatedServerEnabled && phoneHostSearching)
            {
                OnlinePartyService online = OnlinePartyService.Instance;
                if (online == null || !online.InParty || !online.IsHost || online.HasHeroConflict || !online.AllPresentPlayersReady)
                {
                    ResetPhoneHostSearch();
                }
                else
                {
                    float elapsed = Mathf.Max(0f, Time.unscaledTime - phoneHostSearchStartedAt);
                    if (elapsed >= phoneHostSearchDuration * 0.55f && !phoneHostLaunchTriggered)
                        phoneHostStatus = "LOCKING OPPONENT SQUAD...";
                    if (elapsed >= phoneHostSearchDuration && !phoneHostLaunchTriggered)
                    {
                        phoneHostLaunchTriggered = true;
                        Alterverse.Audio.UiSoundRouter.Confirm();
                        _ = LaunchPhoneHostMatchAsync();
                    }
                }
            }

            var social=SocialService.Instance;
            if(social==null||social.Busy||!social.Connected||Alterverse.Shop.PaidShardCommerce.Instance?.Ready!=true)return;
            if(consumedInvitation!=null)
            {social.Load("/social/party/decline",new SocialService.Request{inviteId=consumedInvitation});consumedInvitation=null;return;}
            if(Time.unscaledTime>=nextFriendPoll)
            {nextFriendPoll=Time.unscaledTime+8f;social.Load("/social/friend/state");}
        }
        private void DrawInvitations(float menuWidth,OnlinePartyService online,EdgegapOnlineFlow edgegap)
        {
            FrontEndTheme.Fill(new Rect(0,0,menuWidth,ReferenceHeight),new Color(0,0,0,.88f));
            float width=Mathf.Min(900,menuWidth-80),left=(menuWidth-width)/2;
            theme.Panel(new Rect(left,160,width,440));
            if(theme.Action(new Rect(left+20,180,250,40),"INVITE FRIENDS",selected:!inviteInbox))inviteInbox=false;
            if(theme.Action(new Rect(left+282,180,250,40),"RECEIVED INVITATIONS",selected:inviteInbox))inviteInbox=true;
            if(theme.Action(new Rect(left+width-140,180,120,40),"CLOSE"))invitePanelOpen=false;
            var social=SocialService.Instance;
            bool enabled=social!=null&&social.Connected&&!social.Busy&&!online.Busy&&(OnlineServerMode.DedicatedServerEnabled?edgegap?.IsSearching!=true:(!phoneHostSearching&&!OnlinePlanHandshake.Preparing));
            var friends=social?.Friends?.friends??System.Array.Empty<SocialService.Player>();
            var incoming=social?.Friends?.partyInvites??System.Array.Empty<SocialService.PartyInvitation>();
            int count=inviteInbox?incoming.Length:friends.Length;
            Rect viewport=new(left+20,240,width-40,275);
            invitationScroll=FrontEndTheme.BeginTouchScrollView(viewport,invitationScroll,new Rect(0,0,viewport.width-20,Mathf.Max(275,count*66)));
            if(count==0)theme.Label(new Rect(12,15,viewport.width-40,55),inviteInbox?"NO INVITATIONS":"NO ACCEPTED FRIENDS YET",theme.Body,true);
            for(int i=0;i<count;i++)
            {
                float y=i*66;theme.Panel(new Rect(0,y,viewport.width-20,58));
                if(inviteInbox)
                {
                    var invite=incoming[i];
                    theme.FitLabel(new Rect(12,y+12,viewport.width-330,30),invite.senderName,theme.Body);
                    bool fresh=invite.expiresAtUnix>System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if(theme.Action(new Rect(viewport.width-306,y+9,132,40),"JOIN PARTY",true,enabled:enabled&&fresh))_=AcceptInvitation(online,invite);
                    if(theme.Action(new Rect(viewport.width-164,y+9,132,40),"DECLINE",enabled:enabled))
                        social.Load("/social/party/decline",new SocialService.Request{inviteId=invite.inviteId});
                }
                else
                {
                    var friend=friends[i];theme.FitLabel(new Rect(12,y+12,viewport.width-200,30),friend.name,theme.Body);
                    if(theme.Action(new Rect(viewport.width-174,y+9,142,40),"INVITE",true,
                        enabled:enabled&&online.InParty&&online.IsHost&&!online.IsPartyFull&&!online.MatchmakingLocked))
                        social.Load("/social/party/invite",new SocialService.Request{playerId=friend.playerId,partyCode=online.JoinCode,partySessionId=online.VoiceRoomId});
                }
            }
            GUI.EndScrollView();
            theme.Label(new Rect(left+24,530,width-48,48),!inviteInbox&&!online.InParty?"CREATE A PARTY FIRST":social?.Status??"Sign in to load friends and clans.",theme.Small,true);
        }
        private async System.Threading.Tasks.Task AcceptInvitation(OnlinePartyService online,SocialService.PartyInvitation invite)
        {
            if(await online.JoinByCodeAsync(invite.partyCode))
            {consumedInvitation=invite.inviteId;invitePanelOpen=false;}
        }

        private void DrawVoiceConsent(float menuWidth)
        {
            var voice=PartyVoiceService.Instance;
            FrontEndTheme.Fill(new Rect(0,0,menuWidth,ReferenceHeight),new Color(0,0,0,.88f));
            float width=Mathf.Min(760,menuWidth-80),left=(menuWidth-width)/2;
            theme.Panel(new Rect(left,220,width,265));
            theme.Label(new Rect(left+24,242,width-48,36),"USE AN OPEN MICROPHONE?",theme.Heading);
            theme.Label(new Rect(left+24,292,width-48,75),
                "Your party can hear you while the microphone is on. You can mute it at any time. Playing without voice is always possible.",theme.Body,true);
            if(theme.Action(new Rect(left+24,394,(width-60)/2,58),"WITHOUT MICROPHONE"))voice.Decline();
            if(theme.Action(new Rect(left+36+(width-60)/2,394,(width-60)/2,58),"ENABLE MICROPHONE",true))_=voice.EnableAsync();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
