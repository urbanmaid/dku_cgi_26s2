using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WitchCourier
{
    [RequireComponent(typeof(DeliveryQuestManager))]
    public sealed class WitchDeliveryResults : MonoBehaviour
    {
        [SerializeField] private string menuScene = "MenuScene";

        private static readonly Color Cream = new Color(1f, 0.94f, 0.85f);
        private static readonly Color Gold = new Color(1f, 0.76f, 0.38f);
        private DeliveryQuestManager quest;
        private GameObject overlay;
        private Button exploreButton;
        private Button menuButton;
        private Font font;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        private bool showing;
        private bool leaving;

        private void Awake() => quest = GetComponent<DeliveryQuestManager>();

        private void OnEnable() => quest.OnMissionComplete += Show;

        private void OnDisable()
        {
            quest.OnMissionComplete -= Show;
            Close();
        }

        private void OnDestroy()
        {
            if (font != null) Destroy(font);
        }

        private void Show(float clearSeconds)
        {
            if (overlay != null) return;

            BuildOverlay(clearSeconds);
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            showing = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EventSystem.current?.SetSelectedGameObject(exploreButton.gameObject);
        }

        private void Close()
        {
            if (!showing) return;

            showing = false;
            overlay.SetActive(false);
            Time.timeScale = previousTimeScale;
            if (leaving) return;

            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }

        private void ReturnToMenu()
        {
            if (leaving || !Application.CanStreamedLevelBeLoaded(menuScene)) return;

            leaving = true;
            exploreButton.interactable = false;
            menuButton.interactable = false;
            SceneManager.LoadSceneAsync(menuScene);
        }

        private void BuildOverlay(float clearSeconds)
        {
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 28);
            overlay = new GameObject("Delivery Results", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backdrop = AddRect(overlay.transform, "Backdrop", Vector2.zero, Vector2.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.02f, 0.07f, 0.77f);

            var panel = AddRect(backdrop, "Result Panel", Vector2.zero, new Vector2(620f, 410f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.13f, 0.075f, 0.20f);
            var border = panel.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.55f, 0.36f, 0.65f);
            border.effectDistance = new Vector2(2f, 2f);

            AddLabel(panel, "배달 완료", new Vector2(0f, 142f), new Vector2(490f, 56f), 43, Gold);
            int tenths = Mathf.Max(0, Mathf.FloorToInt(clearSeconds * 10f));
            string clearTime = $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
            AddLabel(panel, $"클리어 시간  {clearTime}", new Vector2(0f, 65f), new Vector2(490f, 48f), 30, Cream);
            AddLabel(panel, $"모은 편지  {quest.CollectedCount}/{quest.TotalCount}통",
                new Vector2(0f, 13f), new Vector2(490f, 44f), 28, Cream);

            exploreButton = AddButton(panel, "게임으로 돌아가기 (맵 탐험하기)", -68f,
                new Color(0.37f, 0.22f, 0.50f), Close);
            menuButton = AddButton(panel, "메뉴로 돌아가기", -139f,
                new Color(0.23f, 0.15f, 0.32f), ReturnToMenu);

            if (EventSystem.current == null)
            {
                var eventObject = new GameObject("Delivery Results Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventObject.transform.SetParent(overlay.transform, false);
            }
        }

        private Button AddButton(Transform parent, string title, float y, Color color, UnityAction action)
        {
            var rect = AddRect(parent, title, new Vector2(0f, y), new Vector2(480f, 58f));
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Cream, 0.20f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(color, Cream, 0.12f);
            button.colors = colors;
            button.onClick.AddListener(action);
            AddLabel(rect, title, Vector2.zero, rect.sizeDelta, 25, Cream);
            return button;
        }

        private void AddLabel(Transform parent, string text, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var rect = AddRect(parent, "Label", position, size);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
        }

        private static RectTransform AddRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
