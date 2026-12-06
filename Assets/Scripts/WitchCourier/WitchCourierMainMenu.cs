using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WitchCourier
{
    public class WitchCourierMainMenu : MonoBehaviour
    {
        [SerializeField] private Texture2D background;
        [SerializeField] private Texture2D selectionArrow;

        private const float MenuScale = 1.8f;
        private static readonly Color PanelColor = new Color(0.10f, 0.065f, 0.16f, 0.96f);
        private static readonly Color TextColor = new Color(1f, 0.92f, 0.78f);
        private static readonly Color OutlineColor = new Color(0.40f, 0.23f, 0.59f);
        private Font font;
        private EventSystem events;
        private RectTransform arrow;
        private Button hoveredButton;
        private Button lastFocusedButton;
        private Button defaultButton;
        private ScrollRect levelScroll;
        private GameObject lastSelectedObject;

        protected virtual IReadOnlyList<(string Caption, Action Start)> GetLevelEntries()
        {
            return new (string Caption, Action Start)[]
            {
                ("1-1", () =>
                {
                    events.gameObject.SetActive(false);
                    SceneManager.LoadSceneAsync("WitchCourier_Acropolis");
                }),
                ("테스트 레벨 A", null),
                ("테스트 레벨 B", null),
                ("테스트 레벨 C", null)
            };
        }

        protected void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 26);

            var canvasObject = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backdrop = CreateRect(canvasObject.transform, "Background", Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            backdrop.pivot = Vector2.one * 0.5f;
            var image = backdrop.gameObject.AddComponent<RawImage>();
            image.texture = background;
            image.raycastTarget = false;
            var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = background != null ? (float)background.width / background.height : 16f / 9f;

            var menu = CreateRect(canvasObject.transform, "Main Menu", Vector2.zero, new Vector2(48f, 60f), new Vector2(300f, 188f));
            menu.localScale = Vector3.one * MenuScale;
            var settings = CreateRect(canvasObject.transform, "Settings", new Vector2(1f, 0.5f),
                new Vector2(-48f, 0f), new Vector2(400f, 252f));
            settings.pivot = new Vector2(1f, 0.5f);
            settings.localScale = Vector3.one * MenuScale;
            settings.gameObject.AddComponent<Image>().color = new Color(PanelColor.r, PanelColor.g, PanelColor.b);
            var play = AddButton(menu, "게임플레이", 128f, 300f, arrowStyle: true);
            defaultButton = play;
            var openSettings = AddButton(menu, "설정", 64f, 300f, arrowStyle: true);
            var quit = AddButton(menu, "게임종료", 0f, 300f, arrowStyle: true);
            var back = AddButton(settings, "뒤로", 16f, 360f, 20f);

            var levels = CreateRect(canvasObject.transform, "Level Selection", new Vector2(1f, 0.5f),
                new Vector2(-48f, 0f), new Vector2(520f, 372f));
            levels.pivot = new Vector2(1f, 0.5f);
            levels.localScale = Vector3.one * MenuScale;
            levels.gameObject.AddComponent<Image>().color = new Color(PanelColor.r, PanelColor.g, PanelColor.b);
            AddLabel(levels, "레벨 선택", new Vector2(32f, 286f), new Vector2(456f, 60f));

            var bgmQuieter = AddVolumeRow(settings, "배경음악", WitchAudioSettings.BgmKey, 172f);
            AddVolumeRow(settings, "효과음 (SFX)", WitchAudioSettings.SfxKey, 96f);

            var eventObject = new GameObject("Menu Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(transform, false);
            events = eventObject.GetComponent<EventSystem>();
            events.firstSelectedGameObject = play.gameObject;
            if (selectionArrow != null)
            {
                arrow = CreateRect(canvasObject.transform, "Selection Arrow", new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(36f, 22f));
                arrow.pivot = new Vector2(1f, 0.5f);
                var marker = arrow.gameObject.AddComponent<RawImage>();
                marker.texture = selectionArrow;
                // Trim the transparent padding of the supplied PNG in UV space.
                marker.uvRect = new Rect(436f / 1774f, 162f / 887f, 924f / 1774f, 572f / 887f);
                marker.raycastTarget = false;
            }
            settings.gameObject.SetActive(false);
            play.onClick.AddListener(() => settings.gameObject.SetActive(false));
            WireLevelPanel(levels, play);
            openSettings.onClick.AddListener(() =>
            {
                lastFocusedButton = openSettings;
                levels.gameObject.SetActive(false);
                settings.gameObject.SetActive(true);
                events.SetSelectedGameObject(bgmQuieter.gameObject);
            });
            back.onClick.AddListener(() =>
            {
                settings.gameObject.SetActive(false);
                events.SetSelectedGameObject(openSettings.gameObject);
            });
            quit.onClick.AddListener(Quit);
        }

        private void WireLevelPanel(RectTransform panel, Button play)
        {
            const float listWidth = 456f;
            const float listHeight = 144f;
            const float rowHeight = 84f;
            var entries = GetLevelEntries();
            int rowCount = (entries.Count + 1) / 2;
            float contentHeight = Mathf.Max(listHeight, rowCount * rowHeight - 24f);

            var viewport = CreateRect(panel, "Level List", Vector2.zero,
                new Vector2(32f, 128f), new Vector2(listWidth, listHeight));
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateRect(viewport, "Content", Vector2.up, Vector2.zero, new Vector2(listWidth, contentHeight));
            content.pivot = Vector2.up;
            levelScroll = viewport.gameObject.AddComponent<ScrollRect>();
            levelScroll.viewport = viewport;
            levelScroll.content = content;
            levelScroll.horizontal = false;
            levelScroll.movementType = ScrollRect.MovementType.Clamped;
            levelScroll.scrollSensitivity = 32f;

            var close = AddButton(panel, "뒤로", 32f, 216f, 32f);
            var start = AddButton(panel, "시작", 32f, 216f, 272f);
            var buttons = new Button[entries.Count];
            int firstPlayable = -1;
            int selectedIndex = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                float y = contentHeight - 60f - i / 2 * rowHeight;
                var button = AddButton(content, entries[i].Caption, y, 216f, i % 2 * 240f);
                var label = button.GetComponentInChildren<Text>();
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = label.fontSize;
                buttons[i] = button;
                button.onClick.AddListener(() => SetSelection(index));
                if (firstPlayable < 0 && entries[i].Start != null) firstPlayable = i;
            }

            if (entries.Count == 0)
                AddLabel(content, "선택할 수 있는 레벨이 없습니다", new Vector2(0f, 84f), new Vector2(listWidth, 60f));

            play.onClick.AddListener(() =>
            {
                lastFocusedButton = play;
                panel.gameObject.SetActive(true);
                levelScroll.StopMovement();
                content.anchoredPosition = Vector2.zero;
                SetSelection(firstPlayable);
                var focus = firstPlayable >= 0 ? buttons[firstPlayable] : close;
                events.SetSelectedGameObject(focus.gameObject);
                RevealFocusedLevel(focus.transform);
            });
            close.onClick.AddListener(() =>
            {
                panel.gameObject.SetActive(false);
                events.SetSelectedGameObject(play.gameObject);
            });
            start.onClick.AddListener(() =>
            {
                if (selectedIndex >= 0) entries[selectedIndex].Start?.Invoke();
            });
            panel.gameObject.SetActive(false);

            void SetSelection(int index)
            {
                if (selectedIndex >= 0) SetLevelHighlight(buttons[selectedIndex], false);
                selectedIndex = index;
                if (selectedIndex >= 0) SetLevelHighlight(buttons[selectedIndex], true);
                start.interactable = selectedIndex >= 0 && entries[selectedIndex].Start != null;
            }
        }

        private static void SetLevelHighlight(Button button, bool selected)
        {
            var colors = button.colors;
            colors.normalColor = selected ? new Color(0.47f, 0.27f, 0.39f) : PanelColor;
            button.colors = colors;
        }

        protected void LateUpdate()
        {
            if (events == null) return;

            var selection = events.currentSelectedGameObject;
            if (selection != lastSelectedObject)
            {
                lastSelectedObject = selection;
                if (selection != null) RevealFocusedLevel(selection.transform);
            }

            if (arrow == null) return;

            var focused = selection?.GetComponent<Button>();
            if (IsAvailable(focused) && focused.transform.parent == defaultButton.transform.parent)
                lastFocusedButton = focused;

            var target = IsAvailable(hoveredButton) ? hoveredButton : lastFocusedButton;
            if (!IsAvailable(target)) target = defaultButton;
            if (arrow.parent == target.transform) return;

            var label = target.GetComponentInChildren<Text>();
            float buttonWidth = ((RectTransform)target.transform).rect.width;
            arrow.SetParent(target.transform, false);
            arrow.anchoredPosition = new Vector2((buttonWidth - label.preferredWidth) * 0.5f - 5f, 0f);
        }

        private void RevealFocusedLevel(Transform selection)
        {
            var content = levelScroll.content;
            if (selection.parent != content) return;

            var viewport = levelScroll.viewport;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selection);
            var position = content.anchoredPosition;
            if (bounds.max.y > viewport.rect.yMax) position.y -= bounds.max.y - viewport.rect.yMax;
            else if (bounds.min.y < viewport.rect.yMin) position.y += viewport.rect.yMin - bounds.min.y;
            position.y = Mathf.Clamp(position.y, 0f, content.rect.height - viewport.rect.height);
            content.anchoredPosition = position;
        }

        private static bool IsAvailable(Button button) => button != null && button.isActiveAndEnabled && button.interactable;

        protected void OnDestroy()
        {
            if (font != null) Destroy(font);
        }

        private Button AddVolumeRow(RectTransform parent, string caption, string key, float y)
        {
            var quieter = AddButton(parent, "−", y, 60f, 20f);
            var louder = AddButton(parent, "+", y, 60f, 320f);
            var label = AddLabel(parent, "", new Vector2(80f, y), new Vector2(240f, 60f));
            UpdateLabel(WitchAudioSettings.ReadVolume(key));
            quieter.onClick.AddListener(() => ChangeVolume(-1));
            louder.onClick.AddListener(() => ChangeVolume(1));
            return quieter;

            void UpdateLabel(float volume) => label.text = $"{caption}  {Mathf.RoundToInt(volume * 100f)}%";

            void ChangeVolume(int delta)
            {
                WitchAudioSettings.AdjustVolume(key, delta);
                UpdateLabel(WitchAudioSettings.ReadVolume(key));
            }
        }

        private Button AddButton(RectTransform parent, string caption, float y, float width, float x = 0f, bool arrowStyle = false)
        {
            var rect = CreateRect(parent, caption, Vector2.zero, new Vector2(x, y), new Vector2(width, 60f));
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            var label = AddLabel(rect, caption, Vector2.zero, rect.sizeDelta);
            if (!arrowStyle)
            {
                button.targetGraphic = image;
                var boxColors = button.colors;
                boxColors.normalColor = PanelColor;
                boxColors.highlightedColor = new Color(0.37f, 0.22f, 0.33f);
                boxColors.selectedColor = boxColors.highlightedColor;
                boxColors.pressedColor = new Color(0.48f, 0.27f, 0.37f);
                button.colors = boxColors;
                return button;
            }

            image.color = Color.clear;
            image.canvasRenderer.cullTransparentMesh = false;
            label.color = new Color(1f, 0.87f, 0.35f);
            label.fontStyle = FontStyle.Bold;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.08f, 0.25f, 0.9f);
            shadow.effectDistance = new Vector2(2f, -3f);
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = new Vector2(1.25f, -1.25f);
            button.targetGraphic = label;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            button.colors = colors;

            var pointer = rect.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => hoveredButton = button);
            pointer.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                if (hoveredButton == button) hoveredButton = null;
            });
            pointer.triggers.Add(exit);
            var select = new EventTrigger.Entry { eventID = EventTriggerType.Select };
            select.callback.AddListener(_ => hoveredButton = null);
            pointer.triggers.Add(select);
            return button;
        }

        private Text AddLabel(RectTransform parent, string caption, Vector2 position, Vector2 size)
        {
            var labelRect = CreateRect(parent, "Label", Vector2.zero, position, size);
            var label = labelRect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = 26;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = TextColor;
            label.raycastTarget = false;
            label.text = caption;
            return label;
        }

        private static RectTransform CreateRect(Transform parent, string objectName, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
