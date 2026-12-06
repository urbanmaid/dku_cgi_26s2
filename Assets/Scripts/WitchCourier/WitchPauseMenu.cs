using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WitchCourier
{
    [DefaultExecutionOrder(-100)]
    public sealed class WitchPauseMenu : MonoBehaviour
    {
        [SerializeField] private string menuScene = "Menu_WitchCourier";
        [SerializeField] private Sprite bgSprite;
        private GameObject overlay;
        private GameObject actions;
        private GameObject settings;
        private GameObject ownedEventSystem;
        private Button resumeButton;
        private Button settingsButton;
        private Font font;
        private bool paused;
        private bool leaving;
        private float previousTimeScale;
        private CursorLockMode previousLock;
        private bool previousCursorVisibility;

        public bool IsPaused => paused;

        private void Update()
        {
            if (leaving || Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (!paused && Time.timeScale <= 0f) return;

            if (!paused) Pause();
            else if (settings.activeSelf) ShowSettings(false);
            else Resume();
        }

        private void Pause()
        {
            if (overlay == null) BuildOverlay();
            previousTimeScale = Time.timeScale;
            previousLock = Cursor.lockState;
            previousCursorVisibility = Cursor.visible;
            paused = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            overlay.SetActive(true);
            if (ownedEventSystem != null) ownedEventSystem.SetActive(true);
            ShowSettings(false);
            EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }

        private void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursorVisibility;
            overlay.SetActive(false);
            if (ownedEventSystem != null) ownedEventSystem.SetActive(false);
        }

        private void OnDisable() => Resume();

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
        }

        private void ReturnToMenu()
        {
            if (leaving) return;
            leaving = true;
            SceneManager.LoadSceneAsync(menuScene);
        }

        private void ShowSettings(bool show)
        {
            actions.SetActive(!show);
            settings.SetActive(show);
            EventSystem.current?.SetSelectedGameObject(show
                ? settings.GetComponentInChildren<Button>().gameObject
                : settingsButton.gameObject);
        }

        private void BuildOverlay()
        {
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 28);
            overlay = new GameObject("Pause Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var panel = NewRect(overlay.transform, "Pause Panel");
            panel.sizeDelta = new Vector2(540f, 378f);
            AddBackground(panel);
            actions = BuildPage(panel, "일시정지");
            resumeButton = AddButton(actions.transform, "게임으로 돌아가기", 44f);
            resumeButton.onClick.AddListener(Resume);
            settingsButton = AddButton(actions.transform, "설정", -34f);
            settingsButton.onClick.AddListener(() => ShowSettings(true));
            AddButton(actions.transform, "메뉴로 돌아가기", -112f).onClick.AddListener(ReturnToMenu);

            settings = BuildPage(panel, "설정");
            AddVolumeRow(settings.transform, "배경음악", WitchAudioSettings.BgmKey, 44f);
            AddVolumeRow(settings.transform, "효과음 (SFX)", WitchAudioSettings.SfxKey, -34f);
            AddButton(settings.transform, "뒤로", -112f).onClick.AddListener(() => ShowSettings(false));

            if (EventSystem.current == null)
            {
                ownedEventSystem = new GameObject("Pause Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                ownedEventSystem.transform.SetParent(transform, false);
            }
        }

        private GameObject BuildPage(RectTransform panel, string title)
        {
            var page = NewRect(panel, title);
            AddLabel(page, title, new Vector2(0f, 130f), new Vector2(440f, 60f)).fontSize = 36;
            return page.gameObject;
        }

        private void AddVolumeRow(Transform parent, string caption, string key, float y)
        {
            var label = AddLabel(parent, "", new Vector2(0f, y), new Vector2(290f, 64f));
            var lower = AddButton(parent, "−", y, -190f, 64f);
            var raise = AddButton(parent, "+", y, 190f, 64f);
            UpdateLabel();
            lower.onClick.AddListener(() => Adjust(-1));
            raise.onClick.AddListener(() => Adjust(1));

            void UpdateLabel() => label.text = $"{caption}  {Mathf.RoundToInt(WitchAudioSettings.ReadVolume(key) * 100f)}%";

            void Adjust(int delta)
            {
                WitchAudioSettings.AdjustVolume(key, delta);
                //GetComponent<WitchAudioDirector>()?.RefreshVolumes();
                UpdateLabel();
            }
        }

        private Button AddButton(Transform parent, string caption, float y, float x = 0f, float width = 444f)
        {
            var rect = NewRect(parent, caption);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, 64f);
            var image = AddBackground(rect);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.2f, 1.15f, 1.05f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.75f, 0.80f, 0.90f);
            button.colors = colors;
            AddLabel(rect, caption, Vector2.zero, rect.sizeDelta);
            return button;
        }

        private Image AddBackground(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = bgSprite;
            image.type = bgSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = bgSprite != null ? Color.white : new Color(0.23f, 0.12f, 0.34f);
            return image;
        }

        private Text AddLabel(Transform parent, string caption, Vector2 position, Vector2 size)
        {
            var rect = NewRect(parent, "Label");
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = rect.gameObject.AddComponent<Text>();
            label.text = caption;
            label.font = font;
            label.fontSize = 28;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.94f, 0.85f);
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform NewRect(Transform parent, string objectName)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
