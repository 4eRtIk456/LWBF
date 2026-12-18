using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PurificationUI : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Sprite _frame;
    private Canvas _canvas;
    private RectTransform _root;
    private RectTransform _fill;
    private TMP_Text _percentage;
    private TMP_Text _phase;
    private TMP_Text _objectiveTitle;
    private string _lastObjective;
    private TMP_Text _ghostTimer;
    private TMP_Text _ivyLine;
    private Coroutine _lineRoutine;
    private Image _hit;
    private Coroutine _hitRoutine;

    public void Build()
    {
        _canvas = new GameObject("PurificationHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        _canvas.transform.SetParent(transform, false);
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 30;
        CanvasScaler scaler = _canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _root = (RectTransform)_canvas.transform;

        Image frame = MakeImage("Ivy health frame", _root, new Vector2(1f, 1f), new Vector2(-309f, -80f), new Vector2(468f, 120f), _frame, Color.white);
        Image fill = MakeImage("Remaining corruption", frame.rectTransform, new Vector2(0f, 1f), new Vector2(120f, -60f), new Vector2(336f, 24f), null, new Color(0.065f, 0.035f, 0.10f));
        _fill = fill.rectTransform;
        _fill.pivot = new Vector2(0f, 0.5f);
        _fill.anchoredPosition = new Vector2(120f, -60f);
        _percentage = MakeText("Purification", _root, new Vector2(1f, 1f), new Vector2(-249f, -28f), new Vector2(420f, 38f), 28f, new Color(0.94f, 0.91f, 0.96f));
        Image objective = MakeImage("Objective panel", _root, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(660f, 88f), null, new Color(0.19f, 0.12f, 0.10f, 0.94f));
        MakeImage("Objective border", objective.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 88f), null, new Color(0.83f, 0.65f, 0.40f, 0.95f));
        Image inner = MakeImage("Objective background", objective.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(654f, 82f), null, new Color(0.16f, 0.095f, 0.075f, 0.98f));
        MakeImage("Objective divider", inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(618f, 1.5f), null, new Color(0.65f, 0.43f, 0.24f, 0.65f));
        _objectiveTitle = MakeText("Objective heading", inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-107f, 21f), new Vector2(404f, 26f), 23f, new Color(0.92f, 0.72f, 0.43f));
        _objectiveTitle.alignment = TextAlignmentOptions.MidlineLeft;
        _phase = MakeText("Objective instruction", inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -19f), new Vector2(618f, 32f), 27f, new Color(1f, 0.93f, 0.79f));
        _phase.enableAutoSizing = true;
        _phase.fontSizeMin = 20f;
        _phase.fontSizeMax = 27f;
        _ghostTimer = MakeText("Ghost timer", inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(220f, 21f), new Vector2(178f, 28f), 24f, new Color(0.98f, 0.8f, 0.47f));
        _ghostTimer.alignment = TextAlignmentOptions.MidlineRight;

        _ivyLine = MakeText("Ivy battle line", _root, new Vector2(0.5f, 1f), new Vector2(0f, -49f), new Vector2(680f, 72f), 29f, new Color(0.95f, 0.81f, 1f));
        _ivyLine.text = string.Empty;
        _ivyLine.outlineWidth = 0.18f;

        _hit = MakeImage("HitOverlay", _root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, null, new Color(0.7f, 0.06f, 0.15f, 0f));
        _hit.rectTransform.anchorMin = Vector2.zero;
        _hit.rectTransform.anchorMax = Vector2.one;
        _hit.rectTransform.offsetMin = Vector2.zero;
        _hit.rectTransform.offsetMax = Vector2.zero;
        _hit.transform.SetAsFirstSibling();
        SetPurification(0);
        SetGhostTimer(-1f);
    }

    public void SetPurification(int percentage)
    {
        _percentage.text = "IVY   |   PURIFICATION " + percentage + "%";
        _fill.sizeDelta = new Vector2(336f * (1f - Mathf.Clamp01(percentage / 100f)), 24f);
    }

    public void SetPhase(string text)
    {
        if (_lastObjective == text)
            return;
        _lastObjective = text;
        string[] parts = text.Split(new[] { "  |  " }, 2, System.StringSplitOptions.None);
        _objectiveTitle.text = parts.Length > 1 ? parts[0] : "OBJECTIVE";
        _phase.text = parts.Length > 1 ? parts[1] : text;
    }

    public void SetGhostTimer(float seconds)
    {
        if (_ghostTimer == null)
            return;
        if (seconds < 0f)
        {
            _ghostTimer.text = string.Empty;
        }
        else
        {
            _ghostTimer.text = Mathf.CeilToInt(seconds) + "s left";
            _ghostTimer.color = seconds <= 3f ? new Color(1f, 0.42f, 0.42f) : new Color(0.98f, 0.8f, 0.47f);
        }
    }

    public void ShowIvyLine(string line)
    {
        if (_lineRoutine != null)
            StopCoroutine(_lineRoutine);
        _lineRoutine = StartCoroutine(IvyLineRoutine(line));
    }

    private IEnumerator IvyLineRoutine(string line)
    {
        _ivyLine.text = "Ivy: " + line;
        Color color = new Color(0.95f, 0.81f, 1f, 1f);
        _ivyLine.color = color;
        yield return new WaitForSeconds(2.3f);
        float elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            color.a = 1f - Mathf.Clamp01(elapsed / 0.5f);
            _ivyLine.color = color;
            yield return null;
        }
        _ivyLine.text = string.Empty;
        _lineRoutine = null;
    }

    public void Hide()
    {
        if (_canvas != null)
            _canvas.gameObject.SetActive(false);
    }

    public void Feedback(Vector3 worldPosition, float amount, Camera camera)
    {
        if (!_canvas.gameObject.activeSelf)
            return;
        Color color = amount < 0f ? new Color(1f, 0.34f, 0.4f) : new Color(1f, 0.89f, 0.46f);
        TMP_Text text = MakeText("Floating value", _root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 65f), 42f, color);
        text.text = (amount > 0f ? "+" : "") + Mathf.RoundToInt(amount);
        StartCoroutine(FloatRoutine(text, worldPosition, camera));
        if (amount < 0f)
        {
            if (_hitRoutine != null)
                StopCoroutine(_hitRoutine);
            _hitRoutine = StartCoroutine(HitRoutine());
        }
    }

    public void FlashHit()
    {
        if (_hitRoutine != null) StopCoroutine(_hitRoutine);
        _hitRoutine = StartCoroutine(HitRoutine());
    }

    private IEnumerator FloatRoutine(TMP_Text text, Vector3 world, Camera camera)
    {
        float elapsed = 0f;
        Color color = text.color;
        while (elapsed < 0.75f && text != null)
        {
            elapsed += Time.deltaTime;
            Vector2 screen = camera.WorldToScreenPoint(world + Vector3.up * (0.7f + elapsed * 1.5f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local);
            text.rectTransform.anchoredPosition = local;
            color.a = 1f - Mathf.Clamp01(elapsed / 0.75f);
            text.color = color;
            yield return null;
        }
        if (text != null)
            Destroy(text.gameObject);
    }

    private IEnumerator HitRoutine()
    {
        float elapsed = 0f;
        while (elapsed < 0.35f)
        {
            elapsed += Time.deltaTime;
            _hit.color = new Color(0.7f, 0.06f, 0.15f, 0.24f * (1f - Mathf.Clamp01(elapsed / 0.35f)));
            yield return null;
        }
        _hit.color = Color.clear;
        _hitRoutine = null;
    }

    public static Image MakeImage(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        if (_font != null)
            text.font = _font;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}
