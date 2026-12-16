using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DaySkipObject : MonoBehaviour
{
    [Header("インタラクト")]
    [SerializeField] private PlayerMove player;
    [SerializeField] private DayManager dayManager;
    [SerializeField, Min(0.1f)] private float interactDistance = 2.5f;
    [SerializeField, Min(0f)] private float morningHour = 6f;

    [Header("画面フェード")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.8f;
    [SerializeField, Min(0f)] private float blackScreenDuration = 0.5f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.8f;
    [SerializeField] private CanvasGroup fadeCanvasGroup;

    private GameObject createdFadeCanvas;
    private bool isSkipping;

    private void Awake()
    {
        if (player == null) player = FindObjectOfType<PlayerMove>();
        if (dayManager == null) dayManager = FindObjectOfType<DayManager>();
        if (fadeCanvasGroup == null) CreateFadeCanvas();
        if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = 0f;
    }

    private void Update()
    {
        bool isCloseEnough = player != null && dayManager != null &&
            Vector3.Distance(player.transform.position, transform.position) <= interactDistance;

        if (isCloseEnough && !isSkipping)
            GuideText.Show(this, "Eキーで一日を越す");
        else
            GuideText.Hide(this);

        if (!isSkipping && isCloseEnough && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Interact();
    }

    public void Interact()
    {
        if (isSkipping || dayManager == null) return;
        GuideText.Hide(this);
        StartCoroutine(SkipDayRoutine());
    }

    private void OnDisable()
    {
        GuideText.Hide(this);
    }

    private IEnumerator SkipDayRoutine()
    {
        isSkipping = true;
        yield return Fade(0f, 1f, fadeOutDuration);
        dayManager.SkipToNextDay(morningHour);

        if (blackScreenDuration > 0f)
            yield return new WaitForSecondsRealtime(blackScreenDuration);

        yield return Fade(1f, 0f, fadeInDuration);
        isSkipping = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeCanvasGroup == null) yield break;

        if (duration <= 0f)
        {
            fadeCanvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        fadeCanvasGroup.alpha = to;
    }

    private void CreateFadeCanvas()
    {
        createdFadeCanvas = new GameObject("Day Skip Fade Canvas");
        Canvas canvas = createdFadeCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 10000;

        CanvasScaler scaler = createdFadeCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        createdFadeCanvas.AddComponent<GraphicRaycaster>();

        fadeCanvasGroup = createdFadeCanvas.AddComponent<CanvasGroup>();
        fadeCanvasGroup.interactable = false;
        fadeCanvasGroup.blocksRaycasts = false;

        GameObject imageObject = new GameObject("Black Fade");
        imageObject.transform.SetParent(createdFadeCanvas.transform, false);
        Image image = imageObject.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        GuideText.Hide(this);
        if (createdFadeCanvas != null)
            Destroy(createdFadeCanvas);
    }
}
