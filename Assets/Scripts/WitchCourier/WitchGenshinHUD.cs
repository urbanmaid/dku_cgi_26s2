using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WitchCourier
{
    /// <summary>
    /// Commercial-grade Genshin Impact x Wuthering Waves glassmorphic uGUI Canvas HUD:
    /// - Procedural high-DPI anti-aliased 9-sliced rounded glass cards, stadium pills, circular 360-radial medallions & golden diamonds
    /// - Top-Center live scrolling exploration compass ribbon with sliding quest bearing diamond
    /// - Live 3D screen-space floating objective diamond + altitude arrow (clamped smoothly to screen edge)
    /// - Properly centered glowing segmented Arcane Stamina pill (auto-dims gently when full)
    /// - Circular radial-cooldown action medallions ([Q] Gale, [Shift] Dash, [F] Broom) with active cyan glow halo
    /// - Toggleable compact controls hint bar ([H]) for clean cinematic exploration
    /// </summary>
    public sealed class WitchGenshinHUD : MonoBehaviour
    {
        public WitchCourierController Player;
        public DeliveryQuestManager QuestManager;
        public WitchAudioDirector AudioDirector;

        // UI references
        private Text questTitleText;
        private Text questTargetText;
        private Text questCountText;
        private Image questProgressFill;
        private Text stateBadgeText;
        private Image stateAccentDot;
        private Text speedText;
        private Text altText;
        private Text bgmText;
        private GameObject toastPanelGo;
        private Text toastText;
        private CanvasGroup staminaGroup;
        private Image staminaFill;
        private Text staminaPctText;

        private Image galeRadialCd;
        private Text galeCenterText;
        private Image dashRadialCd;
        private Text dashCenterText;
        private Image broomRingGlow;
        private Image broomFlightGauge;
        private Text broomCenterText;

        // Compass & 3D screen-space waypoint
        private Text[] compassLabels;
        private float[] compassAngles;
        private RectTransform compassQuestMarker;
        private RectTransform screenWaypointRoot;
        private Text screenWaypointDist;
        private Image screenWaypointDiamond;

        private GameObject controlsHintBar;
        private bool showControlsHint = true;

        // Procedural anti-aliased vector sprites (cached for zero per-frame allocations)
        private Sprite sprGlassCard;
        private Sprite sprPill;
        private Sprite sprCircleGlass;
        private Sprite sprCircleFill;
        private Sprite sprCircleRing;
        private Sprite sprDiamond;

        // Refined midnight-glass x champagne-gold x arcane-cyan palette
        private static readonly Color ColGlassBg = new Color(0.055f, 0.075f, 0.130f, 0.78f);
        private static readonly Color ColGlassDeep = new Color(0.035f, 0.050f, 0.095f, 0.86f);
        private static readonly Color ColChampagne = new Color(0.95f, 0.84f, 0.60f, 1.0f);
        private static readonly Color ColGoldBright = new Color(1.00f, 0.88f, 0.54f, 1.0f);
        private static readonly Color ColArcaneCyan = new Color(0.38f, 0.90f, 1.00f, 1.0f);
        private static readonly Color ColSoftWhite = new Color(0.94f, 0.96f, 0.99f, 0.95f);
        private static readonly Color ColMuted = new Color(0.72f, 0.77f, 0.86f, 0.85f);
        private static readonly Color ColLowWarn = new Color(1.00f, 0.40f, 0.34f, 1.0f);

        private Font uiFont;

        private void Start()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GenerateProceduralSprites();
            BuildCanvasHUD();
        }

        private void GenerateProceduralSprites()
        {
            sprGlassCard = CreateRoundedCardSprite(96, 96, 18, new Color(0.06f, 0.08f, 0.14f, 0.84f),
                new Color(0.03f, 0.045f, 0.09f, 0.90f), new Color(0.92f, 0.78f, 0.50f, 0.48f), 2.0f);
            sprPill = CreateRoundedCardSprite(96, 36, 17, Color.white, Color.white, new Color(1f, 1f, 1f, 0f), 0f);
            sprCircleGlass = CreateCircleSprite(128, new Color(0.05f, 0.07f, 0.13f, 0.84f),
                new Color(0.92f, 0.78f, 0.52f, 0.62f), 3.0f);
            sprCircleFill = CreateCircleSprite(128, Color.white, Color.clear, 0f);
            sprCircleRing = CreateCircleRingSprite(128, 5.5f);
            sprDiamond = CreateDiamondSprite(64);
        }

        private void BuildCanvasHUD()
        {
            var canvasObj = new GameObject("WitchGenshinHUD_Canvas");
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // =========================================================================
            // 0. LIVE 3D SCREEN-SPACE OBJECTIVE WAYPOINT DIAMOND (drawn underneath HUD panels)
            // =========================================================================
            screenWaypointRoot = CreateRect(canvasObj.transform, "ScreenWaypoint3D", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 64));
            var wpIconRt = CreateRect(screenWaypointRoot, "Diamond", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(28, 28));
            screenWaypointDiamond = wpIconRt.gameObject.AddComponent<Image>();
            screenWaypointDiamond.sprite = sprDiamond;
            screenWaypointDiamond.color = ColGoldBright;
            screenWaypointDist = CreateText(screenWaypointRoot, "Dist", "24m", 15, FontStyle.Bold, ColChampagne,
                TextAnchor.MiddleCenter, new Vector2(0, -14), new Vector2(96, 22), new Vector2(0.5f, 0.5f));
            screenWaypointRoot.gameObject.SetActive(false);

            // =========================================================================
            // 1. TOP-CENTER: SLEEK EXPLORATION COMPASS RIBBON (WuWa / Genshin Style)
            // =========================================================================
            var compassPanel = CreateGlassPanel(canvasObj.transform, "CompassBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -18), new Vector2(520, 38));
            compassPanel.pivot = new Vector2(0.5f, 1f);
            compassPanel.gameObject.AddComponent<RectMask2D>();

            // Center hairline tick
            var centerTick = CreateRect(compassPanel, "CenterTick", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(2, 10)).gameObject.AddComponent<Image>();
            centerTick.color = ColGoldBright;

            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            compassLabels = new Text[dirs.Length];
            compassAngles = new float[dirs.Length];
            for (int i = 0; i < dirs.Length; i++)
            {
                compassAngles[i] = i * 45f;
                bool cardinal = (i % 2 == 0);
                compassLabels[i] = CreateText(compassPanel, $"Dir_{dirs[i]}", dirs[i], cardinal ? 16 : 13,
                    cardinal ? FontStyle.Bold : FontStyle.Normal,
                    dirs[i] == "N" ? ColGoldBright : (cardinal ? ColSoftWhite : ColMuted),
                    TextAnchor.MiddleCenter, new Vector2(0, -2), new Vector2(36, 26), new Vector2(0.5f, 0.5f));
            }
            compassQuestMarker = CreateRect(compassPanel, "CompassQuestDiamond", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(18, 18));
            var cqmImg = compassQuestMarker.gameObject.AddComponent<Image>();
            cqmImg.sprite = sprDiamond;
            cqmImg.color = ColArcaneCyan;

            // =========================================================================
            // 2. TOP-LEFT: SLEEK GLASSMORPHIC QUEST TRACKER WITH PROGRESS BAR
            // =========================================================================
            var qPanel = CreateGlassPanel(canvasObj.transform, "QuestTracker", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28, -22), new Vector2(400, 118));
            qPanel.pivot = new Vector2(0f, 1f);
            qPanel.gameObject.SetActive(QuestManager != null);

            // Vertical champagne-gold luminous accent bar
            var accentRt = CreateRect(qPanel, "AccentBar", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(4, 82));
            var accentImg = accentRt.gameObject.AddComponent<Image>();
            accentImg.sprite = sprPill;
            accentImg.type = Image.Type.Sliced;
            accentImg.color = ColGoldBright;

            // Small golden diamond quest icon
            var qIconRt = CreateRect(qPanel, "QuestIcon", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34, -24), new Vector2(18, 18));
            var qIconImg = qIconRt.gameObject.AddComponent<Image>();
            qIconImg.sprite = sprDiamond;
            qIconImg.color = ColGoldBright;

            string questTitle = QuestManager != null ? $"{QuestManager.DistrictName} 야간 특급 배달" : "야간 특급 배달";
            questTitleText = CreateText(qPanel, "QuestTitle", questTitle, 19, FontStyle.Bold, ColChampagne,
                TextAnchor.MiddleLeft, new Vector2(48, -14), new Vector2(260, 26), new Vector2(0f, 1f));
            questCountText = CreateText(qPanel, "QuestCount", "0 / 10", 17, FontStyle.Bold, ColArcaneCyan,
                TextAnchor.MiddleRight, new Vector2(-18, -14), new Vector2(88, 26), new Vector2(1f, 1f));

            // Mini sleek progress bar track + fill
            var progTrackRt = CreateRect(qPanel, "ProgressTrack", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28, -48), new Vector2(354, 6));
            progTrackRt.pivot = new Vector2(0f, 0.5f);
            var progTrackImg = progTrackRt.gameObject.AddComponent<Image>();
            progTrackImg.sprite = sprPill;
            progTrackImg.type = Image.Type.Sliced;
            progTrackImg.color = new Color(1f, 1f, 1f, 0.14f);

            var progFillRt = CreateRect(progTrackRt, "ProgressFill", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            questProgressFill = progFillRt.gameObject.AddComponent<Image>();
            questProgressFill.sprite = sprPill;
            questProgressFill.type = Image.Type.Filled;
            questProgressFill.fillMethod = Image.FillMethod.Horizontal;
            questProgressFill.fillAmount = 0f;
            questProgressFill.color = ColGoldBright;

            questTargetText = CreateText(qPanel, "QuestTarget", "다음 목표 탐색 중...", 16, FontStyle.Normal, ColSoftWhite,
                TextAnchor.UpperLeft, new Vector2(28, -58), new Vector2(356, 48), new Vector2(0f, 1f));

            // =========================================================================
            // 3. TOP-RIGHT: COMPACT TELEMETRY GLASS PILL (MODE · SPEED · ALT · BGM)
            // =========================================================================
            var rPanel = CreateGlassPanel(canvasObj.transform, "TelemetryPanel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28, -22), new Vector2(310, 102));
            rPanel.pivot = new Vector2(1f, 1f);

            var dotRt = CreateRect(rPanel, "StateDot", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20, -23), new Vector2(10, 10));
            stateAccentDot = dotRt.gameObject.AddComponent<Image>();
            stateAccentDot.sprite = sprCircleFill;
            stateAccentDot.color = ColArcaneCyan;

            stateBadgeText = CreateText(rPanel, "StateBadge", "EXPLORING", 15, FontStyle.Bold, ColArcaneCyan,
                TextAnchor.MiddleLeft, new Vector2(36, -13), new Vector2(180, 22), new Vector2(0f, 1f));
            altText = CreateText(rPanel, "AltText", "ALT +0.0m", 14, FontStyle.Bold, ColMuted,
                TextAnchor.MiddleRight, new Vector2(-18, -13), new Vector2(110, 22), new Vector2(1f, 1f));

            speedText = CreateText(rPanel, "SpeedText", "0.0 km/h", 26, FontStyle.Bold, ColSoftWhite,
                TextAnchor.MiddleRight, new Vector2(-18, -38), new Vector2(270, 32), new Vector2(1f, 1f));

            bgmText = CreateText(rPanel, "BgmText", "♪ [M] Swan Lake Waltz", 13, FontStyle.Normal, ColChampagne,
                TextAnchor.MiddleRight, new Vector2(-18, -74), new Vector2(274, 20), new Vector2(1f, 1f));

            // =========================================================================
            // 4. TOP-CENTER TOAST NOTIFICATION (below compass)
            // =========================================================================
            var tPanel = CreateGlassPanel(canvasObj.transform, "ToastBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0, -68), new Vector2(560, 46));
            tPanel.pivot = new Vector2(0.5f, 1f);
            toastPanelGo = tPanel.gameObject;
            toastText = CreateText(tPanel, "ToastText", "", 18, FontStyle.Bold, ColGoldBright,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(530, 40), new Vector2(0.5f, 0.5f));
            toastPanelGo.SetActive(false);

            // =========================================================================
            // 5. BOTTOM-CENTER: PROPERLY CENTERED SLEEK ARCANE STAMINA PILL (ZERO OVERFLOW!)
            // =========================================================================
            var stamRoot = CreateRect(canvasObj.transform, "StaminaRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 52), new Vector2(360, 40));
            stamRoot.pivot = new Vector2(0.5f, 0f);
            staminaGroup = stamRoot.gameObject.AddComponent<CanvasGroup>();

            CreateText(stamRoot, "StaminaTitle", "ARCANE STAMINA", 11, FontStyle.Bold, ColChampagne,
                TextAnchor.MiddleLeft, new Vector2(8, 22), new Vector2(160, 16), new Vector2(0f, 0f));
            staminaPctText = CreateText(stamRoot, "StaminaPct", "100%", 11, FontStyle.Bold, ColArcaneCyan,
                TextAnchor.MiddleRight, new Vector2(-8, 22), new Vector2(80, 16), new Vector2(1f, 0f));

            // Sleek centered dark pill track
            var trackRt = CreateRect(stamRoot, "StaminaTrack", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 4), new Vector2(356, 12));
            trackRt.pivot = new Vector2(0.5f, 0f);
            var trackImg = trackRt.gameObject.AddComponent<Image>();
            trackImg.sprite = sprPill;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = ColGlassDeep;

            // Fill strictly inside the track using stretch anchors + Image.Type.Filled (NEVER sticks out!)
            var fillRt = CreateRect(trackRt, "StaminaFill", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-4, -4));
            staminaFill = fillRt.gameObject.AddComponent<Image>();
            staminaFill.sprite = sprPill;
            staminaFill.type = Image.Type.Filled;
            staminaFill.fillMethod = Image.FillMethod.Horizontal;
            staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            staminaFill.fillAmount = 1f;
            staminaFill.color = ColArcaneCyan;

            // Subtle translucent controls strip cleanly spaced below stamina (toggle with [H])
            var hintPanel = CreateGlassPanel(canvasObj.transform, "ControlsHintBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 12), new Vector2(940, 30));
            hintPanel.pivot = new Vector2(0.5f, 0f);
            hintPanel.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.78f);
            CreateText(hintPanel, "HintText",
                "[WASD] 이동   ·   빗자루에 다가가 획득 → [F] 탑승 (Space 상승 / Ctrl 하강)   ·   [Shift/우클릭] 대시   ·   [H] 안내 숨김",
                14, FontStyle.Normal, ColSoftWhite, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(920, 26), new Vector2(0.5f, 0.5f));
            controlsHintBar = hintPanel.gameObject;

            // =========================================================================
            // 6. BOTTOM-RIGHT: MODERN CIRCULAR ANIME SKILL MEDALLIONS ([Shift] Dash & [F] Broom)
            // =========================================================================
            var skillRow = CreateRect(canvasObj.transform, "SkillMedallions", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-34, 58), new Vector2(216, 114));
            skillRow.pivot = new Vector2(1f, 0f);

            CreateCircularSkillMedallion(skillRow, "Medallion_Dash", new Vector2(-108, 10), "SHIFT", "아케인 대시", out dashRadialCd, out dashCenterText, out _);
            CreateCircularSkillMedallion(skillRow, "Medallion_Broom", new Vector2(0, 10), "F", "빗자루 비행", out broomFlightGauge, out broomCenterText, out broomRingGlow);
        }

        private void CreateCircularSkillMedallion(Transform parent, string name, Vector2 pos, string keyCap, string label,
            out Image radialCd, out Text centerTxt, out Image activeRing)
        {
            var root = CreateRect(parent, name, new Vector2(1f, 0f), new Vector2(1f, 0f), pos, new Vector2(86, 86));
            root.pivot = new Vector2(1f, 0f);

            // Outer circular glass body
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = sprCircleGlass;
            bg.color = Color.white;

            // Active luminous outer ring glow (lights up cyan when broom flying!)
            var ringRt = CreateRect(root, "ActiveRing", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92, 92));
            activeRing = ringRt.gameObject.AddComponent<Image>();
            activeRing.sprite = sprCircleRing;
            activeRing.color = new Color(ColArcaneCyan.r, ColArcaneCyan.g, ColArcaneCyan.b, 0f);

            // Radial 360-degree cooldown wipe overlay
            var cdRt = CreateRect(root, "RadialCD", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
            radialCd = cdRt.gameObject.AddComponent<Image>();
            radialCd.sprite = sprCircleFill;
            radialCd.type = Image.Type.Filled;
            radialCd.fillMethod = Image.FillMethod.Radial360;
            radialCd.fillOrigin = (int)Image.Origin360.Top;
            radialCd.fillClockwise = false;
            radialCd.fillAmount = 0f;
            radialCd.color = new Color(0.02f, 0.03f, 0.07f, 0.72f);

            // Center state text (READY / 2.4s / FLY)
            centerTxt = CreateText(root, "CenterState", "READY", 15, FontStyle.Bold, ColSoftWhite,
                TextAnchor.MiddleCenter, new Vector2(0, 5), new Vector2(76, 28), new Vector2(0.5f, 0.5f));

            // Sleek pill keycap overlapping bottom edge of circle
            var capRt = CreateRect(root, "KeyCapPill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, -4), new Vector2(keyCap.Length > 2 ? 56 : 30, 22));
            var capImg = capRt.gameObject.AddComponent<Image>();
            capImg.sprite = sprPill;
            capImg.type = Image.Type.Sliced;
            capImg.color = ColGlassDeep;
            CreateText(capRt, "KeyCapTxt", keyCap, 11, FontStyle.Bold, ColGoldBright,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(54, 20), new Vector2(0.5f, 0.5f));

            // Label cleanly underneath with generous breathing room below keycap pill!
            CreateText(root, "SkillName", label, 13, FontStyle.Bold, ColChampagne,
                TextAnchor.UpperCenter, new Vector2(0, -24), new Vector2(102, 20), new Vector2(0.5f, 0f));
        }

        private void Update()
        {
            if (Player == null) return;

            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && controlsHintBar != null)
            {
                showControlsHint = !showControlsHint;
                controlsHintBar.SetActive(showControlsHint);
            }

            // 1. Telemetry (State, Speed, Altitude, BGM)
            float kmh = Player.HorizontalSpeed * 3.6f;
            if (speedText != null) speedText.text = $"{kmh:F1} <size=14>km/h</size>";
            if (altText != null)
            {
                float y = Player.transform.position.y;
                altText.text = $"ALT {(y >= 0f ? "+" : "")}{y:F1}m";
            }
            if (stateBadgeText != null)
            {
                string st = Player.State switch
                {
                    WitchMoveState.BroomFly => "MAGIC BROOM",
                    WitchMoveState.BroomGlide => "BROOM GLIDE",
                    WitchMoveState.WallClimb => "WALL CLIMB",
                    WitchMoveState.WallRun => "WALL RUN",
                    WitchMoveState.Dash => "ARCANE DASH",
                    WitchMoveState.Sprint => "SPRINT",
                    WitchMoveState.Slide => "SLIDE",
                    WitchMoveState.Jump => "AIRBORNE",
                    WitchMoveState.Fall => "AIRBORNE",
                    _ => "EXPLORING"
                };
                Color badgeCol = (Player.IsOnBroom || Player.IsDashing || Player.IsWallRunning || Player.IsWallClimbing) ? ColArcaneCyan : ColChampagne;
                stateBadgeText.text = st;
                stateBadgeText.color = badgeCol;
                if (stateAccentDot != null) stateAccentDot.color = badgeCol;
            }
            if (bgmText != null && AudioDirector != null)
                bgmText.text = $"♪ [M] {AudioDirector.CurrentTrackLabel}";

            // 2. Centered Segmented Stamina Bar (gently dims to 0.55 alpha when full & walking, 1.0 when active!)
            float stamRatio = Mathf.Clamp01(Player.CurrentStamina / Mathf.Max(1f, Player.MaxStamina));
            if (staminaFill != null)
            {
                staminaFill.fillAmount = stamRatio;
                staminaFill.color = stamRatio < 0.25f ? ColLowWarn : (Player.IsOnBroom ? ColArcaneCyan : ColGoldBright);
            }
            if (staminaPctText != null) staminaPctText.text = $"{Mathf.RoundToInt(stamRatio * 100f)}%";
            if (staminaGroup != null)
            {
                float targetAlpha = (stamRatio > 0.99f && !Player.IsOnBroom && !Player.IsDashing) ? 0.58f : 1.0f;
                staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, Time.deltaTime * 3.5f);
            }

            // 3. Circular Skill Medallions (Radial 360 Cooldowns + Active Broom Ring Glow)
            if (galeRadialCd != null && galeCenterText != null)
            {
                float rem = Player.ArcaneGaleRemainingCooldown;
                galeRadialCd.fillAmount = Mathf.Clamp01(rem / Mathf.Max(0.1f, Player.ArcaneGaleCooldown));
                galeCenterText.text = rem > 0.05f ? $"{rem:F1}s" : "READY";
                galeCenterText.color = rem > 0.05f ? ColMuted : ColSoftWhite;
            }
            if (dashRadialCd != null && dashCenterText != null)
            {
                float rem = Player.DashRemainingCooldown;
                dashRadialCd.fillAmount = Mathf.Clamp01(rem / 0.65f);
                dashCenterText.text = rem > 0.05f ? $"{rem:F1}s" : "READY";
                dashCenterText.color = rem > 0.05f ? ColMuted : ColSoftWhite;
            }
            if (broomCenterText != null)
            {
                float remaining = Player.FlightSecondsRemaining;
                broomCenterText.text = Player.HasBroom ? $"{remaining:F1}s" : "획득 필요";
                broomCenterText.color = Player.IsOnBroom ? ColArcaneCyan : ColChampagne;
                broomFlightGauge.fillAmount = Player.HasBroom ? remaining / WitchCourierController.MaxFlightSeconds : 0f;
                broomFlightGauge.color = remaining < 3f ? new Color(1f, 0.38f, 0.2f, 0.35f) : new Color(0.2f, 0.72f, 1f, 0.35f);
            }
            if (broomRingGlow != null)
            {
                float pulse = Player.IsOnBroom ? (0.68f + 0.28f * Mathf.Sin(Time.time * 4.5f)) : 0f;
                broomRingGlow.color = new Color(ColArcaneCyan.r, ColArcaneCyan.g, ColArcaneCyan.b, pulse);
            }

            // 4. Quest Tracker, Compass Ribbon & 3D Floating Screen-Space Objective Diamond
            Vector3? activeTargetWorld = null;
            if (QuestManager != null)
            {
                if (questCountText != null) questCountText.text = $"{QuestManager.CollectedCount} / {QuestManager.TotalCount}";
                if (questProgressFill != null && QuestManager.TotalCount > 0)
                    questProgressFill.fillAmount = Mathf.Clamp01((float)QuestManager.CollectedCount / QuestManager.TotalCount);

                if (QuestManager.MissionCompleted)
                {
                    if (questTitleText != null)
                        questTitleText.text = QuestManager.FinalGoalBeacon != null ? "야간 특급 배달 완료!" : "우편물 수거 완료!";
                    if (questTargetText != null)
                        questTargetText.text = QuestManager.FinalGoalBeacon != null
                            ? $"완료 기록 {QuestManager.ElapsedSeconds:F1}s · 자유롭게 비행하세요"
                            : $"완료 기록 {QuestManager.ElapsedSeconds:F1}s";
                }
                else if (QuestManager.AllParcelsCollected && QuestManager.FinalGoalBeacon != null)
                {
                    activeTargetWorld = QuestManager.FinalGoalBeacon.position + Vector3.up * 2.0f;
                    float d = Vector3.Distance(Player.transform.position, QuestManager.FinalGoalBeacon.position);
                    if (questTargetText != null)
                        questTargetText.text = QuestManager.RequiresMailboxClick && QuestManager.IsAtDeliveryGoal
                            ? "우편함을 향해 마우스 왼쪽 버튼으로 배달"
                            : $"{QuestManager.FinalGoalName} 배달 지점 · {d:F0}m";
                }
                else
                {
                    var nearest = QuestManager.GetNearestUncollectedParcel(Player.transform.position, out float d);
                    if (nearest != null)
                    {
                        activeTargetWorld = nearest.transform.position + Vector3.up * 2.0f;
                        float dy = nearest.transform.position.y - Player.transform.position.y;
                        string elevHint = dy > 2.2f ? "▲ 위층" : (dy < -2.2f ? "▼ 아래층" : "● 동일 높이");
                        if (questTargetText != null)
                            questTargetText.text = $"{nearest.LandmarkName}\n<color=#6CE0FF>{d:F0}m</color>  ·  {elevHint}  ·  {QuestManager.ElapsedSeconds:F0}s";
                    }
                }

                bool showToast = QuestManager.ToastTimer > 0f && !string.IsNullOrEmpty(QuestManager.LatestToast);
                if (toastPanelGo != null) toastPanelGo.SetActive(showToast);
                if (showToast && toastText != null) toastText.text = QuestManager.LatestToast;
            }

            UpdateCompassAndWaypoint(activeTargetWorld);
        }

        private void UpdateCompassAndWaypoint(Vector3? targetWorld)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            float camYaw = cam.transform.eulerAngles.y;
            const float pixelsPerDeg = 3.2f; // 160 deg visible across 520px compass ribbon!

            if (compassLabels != null)
            {
                for (int i = 0; i < compassLabels.Length; i++)
                {
                    float delta = Mathf.DeltaAngle(camYaw, compassAngles[i]);
                    var rt = compassLabels[i].rectTransform;
                    rt.anchoredPosition = new Vector2(delta * pixelsPerDeg, -2f);
                    float edgeFade = Mathf.Clamp01(1f - Mathf.InverseLerp(58f, 80f, Mathf.Abs(delta)));
                    Color c = compassLabels[i].color;
                    c.a = edgeFade * 0.92f;
                    compassLabels[i].color = c;
                }
            }

            if (targetWorld.HasValue)
            {
                Vector3 toTgt = targetWorld.Value - cam.transform.position;
                float bearing = Mathf.Atan2(toTgt.x, toTgt.z) * Mathf.Rad2Deg;
                float relDeg = Mathf.DeltaAngle(camYaw, bearing);

                if (compassQuestMarker != null)
                {
                    compassQuestMarker.gameObject.SetActive(true);
                    float clampedX = Mathf.Clamp(relDeg * pixelsPerDeg, -242f, 242f);
                    compassQuestMarker.anchoredPosition = new Vector2(clampedX, 0f);
                }

                // Project target cleanly to 3D screen space (with soft screen-edge clamp when offscreen!)
                if (screenWaypointRoot != null)
                {
                    float distM = Vector3.Distance(Player.transform.position, targetWorld.Value);
                    Vector3 vp = cam.WorldToViewportPoint(targetWorld.Value);
                    bool behind = vp.z < 0f;
                    if (behind) { vp.x = 1f - vp.x; vp.y = 1f - vp.y; }

                    // Keep diamond gently inside screen margins (0.06..0.94 X, 0.14..0.84 Y)
                    float cx = Mathf.Clamp(vp.x, 0.06f, 0.94f);
                    float cy = behind ? 0.14f : Mathf.Clamp(vp.y, 0.14f, 0.84f);

                    screenWaypointRoot.gameObject.SetActive(distM > 5.0f);
                    screenWaypointRoot.anchorMin = new Vector2(cx, cy);
                    screenWaypointRoot.anchorMax = new Vector2(cx, cy);
                    screenWaypointRoot.anchoredPosition = Vector2.zero;

                    if (screenWaypointDist != null) screenWaypointDist.text = $"{distM:F0}m";
                    if (screenWaypointDiamond != null)
                    {
                        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 4.2f);
                        screenWaypointDiamond.transform.localScale = Vector3.one * pulse;
                    }
                }
            }
            else
            {
                if (compassQuestMarker != null) compassQuestMarker.gameObject.SetActive(false);
                if (screenWaypointRoot != null) screenWaypointRoot.gameObject.SetActive(false);
            }
        }

        // =========================================================================
        // PROCEDURAL HIGH-DPI VECTOR SPRITE GENERATORS (ROUNDED GLASS / PILL / CIRCLE / DIAMOND)
        // =========================================================================
        private static Sprite CreateRoundedCardSprite(int w, int h, int radius, Color topCol, Color botCol, Color borderCol, float borderPx)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r = radius;
            for (int y = 0; y < h; y++)
            {
                float fy = y / (float)(h - 1);
                Color grad = Color.Lerp(botCol, topCol, fy);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r; // <= 0 inside
                    float alphaMask = Mathf.Clamp01(0.5f - dist);
                    if (alphaMask <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    Color c = grad;
                    // Subtle top edge glass sheen
                    if (fy > 0.86f && borderPx > 0.1f)
                        c = Color.Lerp(c, new Color(1f, 0.96f, 0.88f, c.a), (fy - 0.86f) * 0.45f);
                    // Crisp anti-aliased champagne-gold hairline border
                    if (borderPx > 0.1f)
                    {
                        float borderT = Mathf.Clamp01((dist + borderPx) / Mathf.Max(0.8f, borderPx * 0.65f));
                        c = Color.Lerp(c, new Color(borderCol.r, borderCol.g, borderCol.b, Mathf.Max(c.a, borderCol.a)), borderT * borderCol.a);
                    }
                    c.a *= alphaMask;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Vector4 border = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateCircleSprite(int size, Color fillCol, Color borderCol, float borderPx)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color c = fillCol;
                    if (borderPx > 0.1f && borderCol.a > 0.01f)
                    {
                        float b = Mathf.Clamp01((d + borderPx) / 1.4f);
                        c = Color.Lerp(c, borderCol, b * borderCol.a);
                    }
                    c.a *= a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCircleRingSprite(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            float rOuter = half - 2.0f;
            float rInner = rOuter - thickness;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float aOut = Mathf.Clamp01(0.5f - (dist - rOuter));
                    float aIn = Mathf.Clamp01(0.5f + (dist - rInner));
                    float a = aOut * aIn;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            float r = half * 0.78f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half);
                    float dy = Mathf.Abs(y - half);
                    float manh = dx + dy;
                    float outer = Mathf.Clamp01((r - manh) * 0.85f);
                    float innerHole = Mathf.Clamp01((manh - r * 0.44f) * 0.85f);
                    float coreDot = Mathf.Clamp01((r * 0.24f - manh) * 1.1f);
                    float a = Mathf.Clamp01(outer * innerHole + coreDot);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private RectTransform CreateGlassPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size)
        {
            var rt = CreateRect(parent, name, anchorMin, anchorMax, anchoredPos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprGlassCard;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return rt;
        }

        private RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style,
            Color color, TextAnchor align, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var rt = CreateRect(parent, name, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return txt;
        }
    }
}
