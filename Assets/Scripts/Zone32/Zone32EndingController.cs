using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public class Zone32EndingController : MonoBehaviour
{
    [SerializeField] private Zone32PlayerSetup _player;
    [SerializeField] private Zone32AudioDirector _audio;
    [SerializeField] private SpriteRenderer _evil;
    [SerializeField] private SpriteRenderer _purified;
    [SerializeField] private SpriteRenderer _purifiedOutline;
    [SerializeField] private Light2D _ivyLight;
    [SerializeField] private float _purifiedGroundIntensity = 0.27f;
    [SerializeField] private float _purifiedGroundRadius = 3.0f;
    [SerializeField] private Image _ivyDialogueImage;
    [SerializeField] private Sprite _evilPortrait;
    [SerializeField] private Sprite _normalPortrait;
    [SerializeField] private Sprite _phoebeHappy;
    [SerializeField] private Sprite _phoebeWorried;
    [SerializeField] private Sprite _darknessLeft;
    [SerializeField] private Sprite _darknessRight;
    [SerializeField] private Sprite _goodEndingArt;
    [SerializeField] private Sprite _hugSprite;
    [SerializeField] private Sprite[] _hugFrames;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Camera _camera;
    private Canvas _canvas;
    private RectTransform _root;
    private Image _fade;
    private GameObject _panel;
    private bool _portraitMode;

    public Vector3 IvyPosition => _purified.transform.position;
    public SpriteRenderer PurifiedRenderer => _purified;

    public void Build()
    {
        _canvas = new GameObject("EndingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        _canvas.transform.SetParent(transform, false);
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 500;
        CanvasScaler scaler = _canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _root = (RectTransform)_canvas.transform;
        _fade = PurificationUI.MakeImage("Fade", _root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, null, Color.black);
        Stretch(_fade.rectTransform);
        _fade.raycastTarget = false;
    }

    public IEnumerator Fade(float from, float to, float seconds)
    {
        _fade.transform.SetAsLastSibling();
        _fade.gameObject.SetActive(true);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            _fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds)));
            yield return null;
        }
        _fade.color = new Color(0f, 0f, 0f, to);
        _fade.gameObject.SetActive(to > 0f);
    }

    public IEnumerator Intro()
    {
        yield return Fade(1f, 0f, 1.2f);
        BeginDialogue(_evilPortrait);
        yield return Line("Ivy", "Now you remember.");
        yield return Line("Ivy", "The light you carry... It only brings pain.");
        yield return Line("Phoebe", "No, Ivy. I remember you. The real you.", PhoebeExpression.Serious);
        yield return Line("Ivy", "Then let me show you what remains of her.");
        yield return Line("Phoebe", "I'm not leaving without you.", PhoebeExpression.Serious);
        EndDialogue();
    }

    public IEnumerator TransformIvy()
    {
        _audio.PlayTransform();
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        Vector3 origin = _evil.transform.localPosition;
        Vector3 originalScale = _evil.transform.localScale;
        Color color = _evil.color;
        Vector3 cameraOrigin = _camera.transform.position;
        float originalSize = _camera.orthographicSize;
        Vector3 focus = new Vector3(IvyPosition.x, IvyPosition.y - 0.70f, cameraOrigin.z);
        float elapsed = 0f;
        bool burst = false;
        const float transformTime = 1.15f;
        while (elapsed < transformTime)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / transformTime);
            float smooth = Mathf.SmoothStep(0f, 1f, p);
            float dissolve = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 1f, p));
            _camera.orthographicSize = Mathf.Lerp(originalSize, 4.1f, smooth);
            _camera.transform.position = Vector3.Lerp(cameraOrigin, focus, smooth);
            _evil.transform.localPosition = origin + new Vector3(Mathf.Sin(elapsed * 29f), Mathf.Cos(elapsed * 23f), 0f) * (0.09f * (1f - dissolve));
            _evil.transform.localScale = originalScale * Mathf.Lerp(1f, 0.38f, dissolve);
            Color tint = Color.Lerp(color, new Color(0.93f, 0.78f, 1f, 1f), Mathf.Clamp01(p * 1.7f));
            tint.a = 1f - dissolve;
            _evil.color = tint;
            if (!burst && p >= 0.40f)
            {
                burst = true;
                if (effects != null)
                    effects.BurstCorruption(_evil);
            }
            yield return null;
        }
        _evil.transform.localPosition = origin;
        _evil.transform.localScale = originalScale;
        _evil.gameObject.SetActive(false);
        _purified.gameObject.SetActive(true);
        Color purifiedColor = new Color(0.85f, 0.82f, 0.81f, 1f);
        _purified.color = new Color(purifiedColor.r, purifiedColor.g, purifiedColor.b, 0f);
        Vector3 purifiedScale = _purified.transform.localScale;
        _purified.transform.localScale = purifiedScale * 0.76f;
        if (_ivyLight != null)
        {
            _ivyLight.intensity = 0f;
            _ivyLight.color = new Color(1f, 0.88f, 0.64f);
            _ivyLight.pointLightInnerRadius = 0.18f;
            _ivyLight.pointLightOuterRadius = _purifiedGroundRadius;
            _ivyLight.enabled = true;
        }
        _audio.PlayGood();
        if (effects != null)
            effects.BeginFireflies(IvyPosition);
        Color glow = _purifiedOutline != null ? _purifiedOutline.color : Color.white;
        float targetAlpha = glow.a;
        float glowTime = 0f;
        while (glowTime < 0.52f)
        {
            float factor = Mathf.SmoothStep(0f, 1f, glowTime / 0.52f);
            purifiedColor.a = factor;
            _purified.color = purifiedColor;
            _purified.transform.localScale = purifiedScale * Mathf.Lerp(0.76f, 1f, factor);
            if (_purifiedOutline != null)
            {
                glow.a = targetAlpha * factor;
                _purifiedOutline.color = glow;
            }
            if (_ivyLight != null)
                _ivyLight.intensity = _purifiedGroundIntensity * factor;
            glowTime += Time.deltaTime;
            yield return null;
        }
        purifiedColor.a = 1f;
        _purified.color = purifiedColor;
        _purified.transform.localScale = purifiedScale;
        if (_purifiedOutline != null)
        {
            glow.a = targetAlpha;
            _purifiedOutline.color = glow;
        }
        if (_ivyLight != null)
            _ivyLight.intensity = _purifiedGroundIntensity;
        yield return new WaitForSeconds(0.30f);
        elapsed = 0f;
        Vector3 from = _camera.transform.position;
        float fromSize = _camera.orthographicSize;
        while (elapsed < 0.75f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.75f));
            _camera.transform.position = Vector3.Lerp(from, cameraOrigin, t);
            _camera.orthographicSize = Mathf.Lerp(fromSize, originalSize, t);
            yield return null;
        }
        _camera.transform.position = cameraOrigin;
        _camera.orthographicSize = originalSize;
    }

    public IEnumerator Good()
    {
        _player.Lock();
        _player.Player.TryPutAwayLantern();
        yield return new WaitForSeconds(0.9f);
        _player.FaceUp(false);
        Vector2 from = _player.Player.transform.position;
        Vector2 to = (Vector2)IvyPosition + Vector2.down * 0.62f;
        float startSize = _camera.orthographicSize;
        Vector3 cameraStart = _camera.transform.position;
        Vector3 cameraEnd = new Vector3(IvyPosition.x, IvyPosition.y - 0.4f, cameraStart.z);
        float elapsed = 0f;
        while (elapsed < 1.25f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.25f));
            _player.SetPosition(Vector2.Lerp(from, to, t));
            _camera.orthographicSize = Mathf.Lerp(startSize, 2.95f, t);
            _camera.transform.position = Vector3.Lerp(cameraStart, cameraEnd, t);
            yield return null;
        }
        if (_hugFrames != null && _hugFrames.Length > 0 && _hugFrames[0] != null)
            yield return AnimateEmbrace();
        else if (_hugSprite != null)
        {
            if (_purifiedOutline != null)
                _purifiedOutline.enabled = false;
            _purified.sprite = _hugSprite;
            foreach (SpriteRenderer renderer in _player.Player.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.enabled = false;
        }
        yield return new WaitForSeconds(0.65f);
        BeginDialogue(_normalPortrait);
        yield return Line("Phoebe", "Ivy...? Is that really you?", PhoebeExpression.Worried);
        yield return Line("Ivy", "Phoebe... After everything I've done, you still came back for me?");
        yield return Line("Phoebe", "Of course I did. I never wanted to lose you.", PhoebeExpression.Neutral);
        yield return Line("Ivy", "I was so afraid of the light... I had forgotten how warm it could be.");
        yield return Line("Phoebe", "You don't have to be afraid anymore. Let's go home.", PhoebeExpression.Happy);
        yield return Line("Ivy", "...Together?");
        yield return Line("Phoebe", "Together.", PhoebeExpression.Happy);
        EndDialogue();
        yield return Fade(0f, 1f, 1.2f);
        ShowGoodPanel();
        yield return Fade(1f, 0f, 1.45f);
    }

    private IEnumerator AnimateEmbrace()
    {
        Vector3 center = IvyPosition + Vector3.down * 0.25f;
        Material material = _purified.sharedMaterial;
        int layer = _purified.sortingLayerID;
        int order = _purified.sortingOrder + 5;
        GameObject hug = new GameObject("Phoebe and Ivy - embrace", typeof(SpriteRenderer));
        hug.transform.SetParent(transform, false);
        hug.transform.position = center;
        SpriteRenderer visual = hug.GetComponent<SpriteRenderer>();
        visual.sharedMaterial = material;
        visual.sortingLayerID = layer;
        visual.sortingOrder = order;
        SetEmbraceSprite(visual, _hugFrames[0]);
        visual.color = new Color(0.91f, 0.88f, 0.86f, 1f);
        _purified.gameObject.SetActive(false);
        foreach (SpriteRenderer renderer in _player.Player.GetComponentsInChildren<SpriteRenderer>(true))
            renderer.enabled = false;
        for (int i = 0; i < _hugFrames.Length; i++)
        {
            if (_hugFrames[i] != null)
                SetEmbraceSprite(visual, _hugFrames[i]);
            yield return new WaitForSeconds(i == 0 ? 0.28f : 0.18f);
        }
        if (_hugFrames.Length >= 4 && _hugFrames[2] != null && _hugFrames[3] != null)
            StartCoroutine(EmbraceBreathing(visual));
    }

    private void SetEmbraceSprite(SpriteRenderer visual, Sprite sprite)
    {
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        if (effects != null && effects.Pixel != null)
            effects.AssignSprite(visual, sprite);
        else
            visual.sprite = sprite;
    }

    private IEnumerator EmbraceBreathing(SpriteRenderer visual)
    {
        while (visual != null && visual.gameObject.activeInHierarchy)
        {
            SetEmbraceSprite(visual, _hugFrames[2]);
            yield return new WaitForSeconds(0.72f);
            if (visual == null)
                yield break;
            SetEmbraceSprite(visual, _hugFrames[3]);
            yield return new WaitForSeconds(0.72f);
        }
    }

    public IEnumerator Bad()
    {
        _player.Extinguish();
        _audio.PlayBad();
        if (_ivyLight != null)
            _ivyLight.intensity = 0.5f;
        BeginDialogue(_evilPortrait);
        yield return Line("Phoebe", "No... My lantern...", PhoebeExpression.Shocked);
        yield return Line("Ivy", "Your light is gone, Phoebe... and the dark never gives back what it claims.");
        yield return Line("Ivy", "Now let the forest fold around you, root and shadow, until even your name is swallowed.");
        yield return Line("Ivy", "No dawn will reach this place. Only silence, and the night that keeps us.");
        yield return Line("Phoebe", "Ivy... please...", PhoebeExpression.Worried);
        EndDialogue();
        yield return Fade(0f, 1f, 0.6f);
        Transform panel = MakePanel(new Color(0.055f, 0.037f, 0.08f));
        Image portrait = PurificationUI.MakeImage("Phoebe", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(760f, 840f), _phoebeWorried, Color.white);
        portrait.preserveAspect = true;
        Image left = PurificationUI.MakeImage("Dark tendrils left", panel, new Vector2(0f, 0.5f), new Vector2(-650f, 0f), new Vector2(1150f, 1080f), _darknessLeft, Color.white);
        Image right = PurificationUI.MakeImage("Dark tendrils right", panel, new Vector2(1f, 0.5f), new Vector2(650f, 0f), new Vector2(1150f, 1080f), _darknessRight, Color.white);
        yield return Fade(1f, 0f, 0.65f);
        float elapsed = 0f;
        while (elapsed < 2.5f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 2.5f));
            left.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-650f, 575f, t), 0f);
            right.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(650f, -575f, t), 0f);
            portrait.color = Color.Lerp(Color.white, new Color(0.18f, 0.13f, 0.24f), t);
            yield return null;
        }
        ShowTitle(panel, "LOST IN THE DARKNESS", "BAD ENDING", "The forest remembers every light it has swallowed.");
        MakeButton(panel, "Try Again", new Vector2(-190f, 95f), Retry);
        MakeButton(panel, "Main Menu", new Vector2(190f, 95f), MainMenu);
    }

    private void ShowGoodPanel()
    {
        Transform panel = MakePanel(new Color(0.07f, 0.13f, 0.12f));
        if (_goodEndingArt != null)
        {
            Image art = PurificationUI.MakeImage("Good ending illustration", panel, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _goodEndingArt, Color.white);
            Stretch(art.rectTransform);
            art.preserveAspect = true;
        }
        else
        {
            Image phoebe = PurificationUI.MakeImage("Phoebe", panel, new Vector2(0.5f, 0.5f), new Vector2(-240f, 55f), new Vector2(670f, 760f), _phoebeHappy, Color.white);
            phoebe.preserveAspect = true;
            Image ivy = PurificationUI.MakeImage("Ivy", panel, new Vector2(0.5f, 0.5f), new Vector2(240f, 55f), new Vector2(670f, 760f), _normalPortrait, Color.white);
            ivy.preserveAspect = true;
        }
        ShowTitle(panel, "A LIGHT IN THE DARKNESS", "GOOD ENDING", "Even in the darkest forest, a little light was enough to bring them home.");
        MakeButton(panel, "Main Menu", new Vector2(0f, 95f), MainMenu);
    }

    private void BeginDialogue(Sprite ivy)
    {
        DialogueManager dialogue = DialogueManager.Instance;
        if (dialogue == null)
            return;
        if (_ivyDialogueImage != null)
            _ivyDialogueImage.sprite = ivy;
        _portraitMode = dialogue.BeginCutscenePortraits();
    }

    private IEnumerator Line(string speaker, string text, PhoebeExpression expression = PhoebeExpression.Neutral)
    {
        DialogueManager dialogue = DialogueManager.Instance;
        if (dialogue == null)
        {
            Debug.LogError("Zone32: missing DialogueManager");
            yield break;
        }
        dialogue.ShowDialogue(speaker, text, expression);
        yield return new WaitUntil(() => dialogue == null || (_portraitMode ? dialogue.CutsceneLineAcknowledged : !dialogue.IsOpen));
    }

    private void EndDialogue()
    {
        DialogueManager dialogue = DialogueManager.Instance;
        if (dialogue != null)
            dialogue.CloseDialogue();
        _portraitMode = false;
    }

    private Transform MakePanel(Color background)
    {
        Image image = PurificationUI.MakeImage("Ending panel", _root, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, null, background);
        Stretch(image.rectTransform);
        _panel = image.gameObject;
        image.raycastTarget = true;
        return image.transform;
    }

    private void ShowTitle(Transform panel, string title, string ending, string caption)
    {
        Image shade = PurificationUI.MakeImage("Caption background", panel, new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(1920f, 320f), null, new Color(0.025f, 0.025f, 0.035f, 0.86f));
        shade.rectTransform.anchorMin = new Vector2(0f, 0f);
        shade.rectTransform.anchorMax = new Vector2(1f, 0f);
        shade.rectTransform.sizeDelta = new Vector2(0f, 320f);
        Text(panel, title, new Vector2(0f, 265f), new Vector2(1600f, 64f), 49f);
        Text(panel, ending, new Vector2(0f, 208f), new Vector2(1200f, 48f), 32f);
        Text(panel, caption, new Vector2(0f, 156f), new Vector2(1600f, 60f), 27f);
    }

    private TMP_Text Text(Transform parent, string value, Vector2 position, Vector2 size, float fontSize)
    {
        TextMeshProUGUI text = new GameObject(value, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        if (_font != null)
            text.font = _font;
        text.fontSize = fontSize;
        text.color = new Color(0.95f, 0.89f, 0.78f);
        text.text = value;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction callback)
    {
        Image image = PurificationUI.MakeImage(label, parent, new Vector2(0.5f, 0f), pos, new Vector2(310f, 65f), null, new Color(0.2f, 0.16f, 0.24f));
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        TMP_Text text = Text(image.transform, label, Vector2.zero, new Vector2(310f, 65f), 32f);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    }

    private void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
