using UnityEngine;
using UnityEngine.UI;

namespace WitchCourier
{
    /// <summary>
    /// Sleek Genshin Impact x Wuthering Waves stylized uGUI Canvas HUD
    /// using the Art Design Document's Dieselpunk palette (#181B20 charcoal, #B08D57 antique brass,
    /// #642E32 deep burgundy, #FFE1A8 warm gold, #6CE0FF arcane cyan).
    /// Zero ugly default OnGUI boxes!
    /// </summary>
    public sealed class WitchGenshinHUD : MonoBehaviour
    {
        public WitchCourierController Player;
        public DeliveryQuestManager QuestManager;
        public WitchAudioDirector AudioDirector;

        private Text questTitleText;
        private Text questSubText;
        private Text stateBadgeText;
        private Text speedText;
        private Text bgmText;
        private Text toastText;
        private Image toastBg;
        private Image staminaFill;
        private Image staminaContainerBg;
        private Text staminaLabel;
        private Image galeCooldownMask;
        private Text galeCdText;
        private Image dashCooldownMask;
        private Text glideActiveBadge;

        private static readonly Color ColCharcoal = new Color(0.09f, 0.105f, 0.135f, 0.80f);
        private static readonly Color ColBrass = new Color(0.69f, 0.553f, 0.341f, 0.95f);
        private static readonly Color ColGold = new Color(1.0f, 0.88f, 0.62f, 1.0f);
        private static readonly Color ColArcane = new Color(0.42f, 0.88f, 1.0f, 1.0f);
        private static readonly Color ColBurgundy = new Color(0.48f, 0.18f, 0.22f, 0.92f);

        private Font uiFont;

        private void Start()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvasHUD();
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

            // 1. TOP-LEFT: Genshin Quest Tracker Panel
            var qPanel = CreatePanel(canvasObj.transform, "QuestTracker", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(36, -32), new Vector2(470, 128), ColCharcoal, ColBrass);
            // Gold accent vertical stripe
            var stripe = CreateRect(qPanel, "GoldStripe", new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(6, 0), new Vector2(6, 96)).gameObject.AddComponent<Image>();
            stripe.color = ColGold;

            questTitleText = CreateText(qPanel, "QuestTitle", "✦ 아크로폴리스 야간 특급 마법 배달", 23, FontStyle.Bold, ColGold,
                TextAnchor.UpperLeft, new Vector2(24, -18), new Vector2(430, 36), new Vector2(0, 1));
            questSubText = CreateText(qPanel, "QuestSub", "우편물 0 / 6 수거 · 가장 가까운 표식 탐색 중", 18, FontStyle.Normal, Color.white,
                TextAnchor.UpperLeft, new Vector2(24, -56), new Vector2(430, 62), new Vector2(0, 1));

            // 2. TOP-RIGHT: Speedometer, Action State & Orchestra BGM Switcher
            var rPanel = CreatePanel(canvasObj.transform, "StatusPanel", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-36, -32), new Vector2(360, 114), ColCharcoal, ColBrass);
            stateBadgeText = CreateText(rPanel, "StateBadge", "IDLE · WITCH COURIER", 18, FontStyle.Bold, ColArcane,
                TextAnchor.UpperRight, new Vector2(-20, -14), new Vector2(320, 28), new Vector2(1, 1));
            speedText = CreateText(rPanel, "SpeedText", "0.0 km/h", 26, FontStyle.Bold, ColGold,
                TextAnchor.MiddleRight, new Vector2(-20, -44), new Vector2(320, 34), new Vector2(1, 1));
            bgmText = CreateText(rPanel, "BgmText", "♪ [M] Swan Lake Magic Waltz", 15, FontStyle.Normal, new Color(0.84f, 0.80f, 0.72f),
                TextAnchor.LowerRight, new Vector2(-20, -82), new Vector2(320, 24), new Vector2(1, 1));

            // 3. TOP-CENTER: Cinematic Notification Banner (Toast)
            var tPanel = CreatePanel(canvasObj.transform, "ToastBanner", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -34), new Vector2(680, 56), new Color(0.11f, 0.08f, 0.10f, 0.86f), ColGold);
            toastBg = tPanel.GetComponent<Image>();
            toastText = CreateText(tPanel, "ToastText", "", 20, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(650, 48), new Vector2(0.5f, 0.5f));

            // 4. BOTTOM-CENTER: Sleek Genshin-style Stamina Bar & Action Hint Strip
            var stamRoot = CreatePanel(canvasObj.transform, "StaminaPanel", new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(0, 44), new Vector2(420, 38), ColCharcoal, ColBrass);
            staminaContainerBg = stamRoot.GetComponent<Image>();
            var fillBg = CreateRect(stamRoot, "FillTrack", new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(12, 0), new Vector2(396, 14)).gameObject.AddComponent<Image>();
            fillBg.color = new Color(0.18f, 0.20f, 0.24f, 0.9f);

            var fillRect = CreateRect(fillBg.transform, "StaminaFill", new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(0, 0), new Vector2(396, 14));
            fillRect.pivot = new Vector2(0f, 0.5f);
            staminaFill = fillRect.gameObject.AddComponent<Image>();
            staminaFill.color = ColArcane;

            staminaLabel = CreateText(stamRoot, "StaminaLabel", "ARCANE STAMINA", 13, FontStyle.Bold, ColGold,
                TextAnchor.MiddleCenter, new Vector2(0, 26), new Vector2(300, 22), new Vector2(0.5f, 0.5f));

            // Controls hint bar right below stamina
            CreateText(canvasObj.transform, "ControlsHint",
                "[WASD] 이동   [F] 빗자루 탑승/자유비행 (Space 상승·Ctrl 하강)   [Space] 점프/활강   [Shift/우클릭] 대시   [Q] 상승기류   [C] 슬라이드   [M] BGM   [Tab] 커서",
                14, FontStyle.Normal, new Color(0.92f, 0.89f, 0.82f, 0.88f),
                TextAnchor.MiddleCenter, new Vector2(0, 14), new Vector2(1420, 24), new Vector2(0.5f, 0f));

            // 5. BOTTOM-RIGHT: Wuthering Waves / Genshin Skill Badges ([F] Broom Fly, [Shift] Dash, [Q] Arcane Gale)
            var skillRow = CreateRect(canvasObj.transform, "SkillBadges", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-42, 62), new Vector2(340, 108));
            skillRow.pivot = new Vector2(1f, 0f);

            // Skill 1: [Q] Arcane Gale
            var galeBox = CreateSkillBadge(skillRow, "GaleSkill", new Vector2(-230, 0), "Q", "상승기류", ColBurgundy, out galeCooldownMask, out galeCdText);
            // Skill 2: [Shift] Arcane Dash
            var dashBox = CreateSkillBadge(skillRow, "DashSkill", new Vector2(-115, 0), "SHIFT", "마법대시", ColCharcoal, out dashCooldownMask, out _);
            // Skill 3: [F] Magic Broom Flight / Glide
            var glideBox = CreateSkillBadge(skillRow, "GlideSkill", new Vector2(0, 0), "F / SPACE", "빗자루비행", ColCharcoal, out _, out glideActiveBadge);
        }

        private RectTransform CreateSkillBadge(Transform parent, string name, Vector2 pos, string keyCap, string label,
            Color bgCol, out Image cdMask, out Text centerText)
        {
            var panel = CreatePanel(parent, name, new Vector2(1, 0), new Vector2(1, 0), pos, new Vector2(98, 98), bgCol, ColBrass);
            panel.pivot = new Vector2(1f, 0f);

            CreateText(panel, "KeyCap", keyCap, 14, FontStyle.Bold, ColGold,
                TextAnchor.UpperCenter, new Vector2(0, -10), new Vector2(88, 22), new Vector2(0.5f, 1f));
            centerText = CreateText(panel, "CenterVal", "READY", 17, FontStyle.Bold, ColArcane,
                TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(88, 30), new Vector2(0.5f, 0.5f));
            CreateText(panel, "SubLbl", label, 13, FontStyle.Normal, Color.white,
                TextAnchor.LowerCenter, new Vector2(0, 10), new Vector2(92, 22), new Vector2(0.5f, 0f));

            var maskRt = CreateRect(panel, "CdMask", new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(94, 0));
            maskRt.pivot = new Vector2(0.5f, 0f);
            cdMask = maskRt.gameObject.AddComponent<Image>();
            cdMask.color = new Color(0.05f, 0.06f, 0.08f, 0.65f);
            return panel;
        }

        private void Update()
        {
            if (Player == null) return;

            // Speed & State
            float kmh = Player.HorizontalSpeed * 3.6f;
            if (speedText != null) speedText.text = $"{kmh:F1} km/h";
            if (stateBadgeText != null)
            {
                string st = Player.State switch
                {
                    WitchMoveState.BroomFly => "✦ MAGIC BROOM FLIGHT",
                    WitchMoveState.BroomGlide => "✦ BROOM GLIDING",
                    WitchMoveState.WallRun => "✦ WALL RUN",
                    WitchMoveState.Dash => "✦ ARCANE DASH",
                    WitchMoveState.Sprint => "SPRINTING",
                    WitchMoveState.Slide => "STEAM SLIDE",
                    WitchMoveState.Jump => "AIRBORNE",
                    WitchMoveState.Fall => "AIRBORNE",
                    _ => "ACROPOLIS COURIER"
                };
                stateBadgeText.text = st;
                stateBadgeText.color = Player.IsOnBroom || Player.IsWallRunning ? ColArcane : ColGold;
            }

            if (bgmText != null && AudioDirector != null)
                bgmText.text = $"♪ [M] {AudioDirector.CurrentTrackLabel}";

            // Stamina Bar
            if (staminaFill != null)
            {
                float ratio = Mathf.Clamp01(Player.CurrentStamina / Mathf.Max(1f, Player.MaxStamina));
                staminaFill.rectTransform.sizeDelta = new Vector2(396f * ratio, 14f);
                staminaFill.color = ratio < 0.25f ? new Color(1f, 0.42f, 0.32f) : (Player.IsOnBroom ? ColArcane : ColGold);
            }

            // Skill Cooldowns
            if (galeCooldownMask != null && galeCdText != null)
            {
                float rem = Player.ArcaneGaleRemainingCooldown;
                float r = Mathf.Clamp01(rem / Mathf.Max(0.1f, Player.ArcaneGaleCooldown));
                galeCooldownMask.rectTransform.sizeDelta = new Vector2(94f, 94f * r);
                galeCdText.text = rem > 0.05f ? $"{rem:F1}s" : "READY";
                galeCdText.color = rem > 0.05f ? new Color(0.85f, 0.78f, 0.70f) : ColArcane;
            }
            if (dashCooldownMask != null)
            {
                float r = Mathf.Clamp01(Player.DashRemainingCooldown / 0.65f);
                dashCooldownMask.rectTransform.sizeDelta = new Vector2(94f, 94f * r);
            }
            if (glideActiveBadge != null)
            {
                glideActiveBadge.text = Player.IsBroomFlying ? "FLYING" : (Player.IsBroomGliding ? "GLIDE" : "MOUNT");
                glideActiveBadge.color = Player.IsOnBroom ? ColArcane : ColGold;
            }

            // Quest Tracker & Distance
            if (QuestManager != null && questSubText != null)
            {
                if (QuestManager.MissionCompleted)
                {
                    questTitleText.text = "✦ 아크로폴리스 야간 특급 배달 완료!";
                    questSubText.text = $"모든 마법 우편물 배달 성공! ({QuestManager.ElapsedSeconds:F1}초)\n자유롭게 마을과 지붕 위를 비행해 보세요.";
                }
                else if (QuestManager.AllParcelsCollected && QuestManager.FinalGoalBeacon != null)
                {
                    float d = Vector3.Distance(Player.transform.position, QuestManager.FinalGoalBeacon.position);
                    questSubText.text = $"우편물 {QuestManager.CollectedCount} / {QuestManager.TotalCount} 완료!\n분수대 광장 최종 배달 지점까지 {d:F0}m";
                }
                else
                {
                    var nearest = QuestManager.GetNearestUncollectedParcel(Player.transform.position, out float d);
                    string targetName = nearest != null ? $"{nearest.LandmarkName} ({d:F0}m)" : "탐색 중";
                    questSubText.text = $"마법 우편물 수거: {QuestManager.CollectedCount} / {QuestManager.TotalCount}   ·   경과 {QuestManager.ElapsedSeconds:F0}s\n다음 목표: {targetName}";
                }

                // Toast visibility
                bool showToast = QuestManager.ToastTimer > 0f && !string.IsNullOrEmpty(QuestManager.LatestToast);
                if (toastBg != null) toastBg.gameObject.SetActive(showToast);
                if (showToast && toastText != null) toastText.text = QuestManager.LatestToast;
            }
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color bgColor, Color borderColor)
        {
            var rt = CreateRect(parent, name, anchorMin, anchorMax, anchoredPos, size);
            rt.pivot = new Vector2(anchorMin.x, anchorMax.y);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bgColor;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);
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
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }
    }
}
