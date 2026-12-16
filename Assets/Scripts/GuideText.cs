using UnityEngine;
using UnityEngine.UI;

public class GuideText : MonoBehaviour
{
    private static GuideText instance;

    private CanvasGroup canvasGroup;
    private Text guideLabel;
    private Object currentRequester;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        CreateUI();
    }

    public static void Show(Object requester, string message)
    {
        if (requester == null || string.IsNullOrEmpty(message)) return;
        GuideText guide = GetOrCreateInstance();
        if (guide == null) return;

        guide.currentRequester = requester;
        guide.guideLabel.text = message;
        guide.canvasGroup.alpha = 1f;
    }

    public static void Hide(Object requester)
    {
        if (instance == null || requester == null || instance.currentRequester != requester) return;

        instance.currentRequester = null;
        instance.canvasGroup.alpha = 0f;
    }

    private static GuideText GetOrCreateInstance()
    {
        if (instance != null) return instance;

        GameObject guideObject = new GameObject("Guide Text UI");
        return guideObject.AddComponent<GuideText>();
    }

    private void CreateUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject backgroundObject = new GameObject("Guide Background");
        backgroundObject.transform.SetParent(transform, false);
        Image background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.75f);
        background.raycastTarget = false;

        RectTransform backgroundRect = background.rectTransform;
        backgroundRect.anchorMin = new Vector2(0.5f, 0f);
        backgroundRect.anchorMax = new Vector2(0.5f, 0f);
        backgroundRect.pivot = new Vector2(0.5f, 0f);
        backgroundRect.anchoredPosition = new Vector2(0f, 48f);
        backgroundRect.sizeDelta = new Vector2(520f, 72f);

        GameObject textObject = new GameObject("Guide Label");
        textObject.transform.SetParent(backgroundObject.transform, false);
        guideLabel = textObject.AddComponent<Text>();
        guideLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        guideLabel.fontSize = 28;
        guideLabel.color = Color.white;
        guideLabel.alignment = TextAnchor.MiddleCenter;
        guideLabel.raycastTarget = false;

        RectTransform labelRect = guideLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 6f);
        labelRect.offsetMax = new Vector2(-12f, -6f);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
