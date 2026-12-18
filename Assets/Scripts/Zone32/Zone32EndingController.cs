using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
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
    [SerializeField] private Sprite[] _badRootFrames;
    [SerializeField] private Sprite _badVignette;
    [SerializeField] private Sprite _badIvySilhouette;
    [SerializeField] private Sprite[] _badCorruptionFrames;
    [SerializeField] private Sprite _hugCutsceneArt;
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
    private Sprite _normalIvySprite;
    private SpriteRenderer _embraceVisual;
    private Coroutine _embraceBreathing;
    private readonly List<SpriteRenderer> _hiddenPlayerRenderers = new List<SpriteRenderer>();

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

    public IEnumerator Fade(float from, float to, float seconds, bool white = false)
    {
        float shade = white ? 1f : 0f;
        _fade.transform.SetAsLastSibling();
        _fade.gameObject.SetActive(true);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            _fade.color = new Color(shade, shade, shade, Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds)));
            yield return null;
        }
        _fade.color = new Color(shade, shade, shade, to);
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
        {
            effects.BeginFireflies(IvyPosition);
            effects.RestoreForest(IvyPosition);
        }
        _audio.BeginMorning();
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
        foreach (PauseMenu pause in FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) pause.enabled = false;
        foreach (QuestUI quest in FindObjectsByType<QuestUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) quest.gameObject.SetActive(false);
        _player.Lock();
        _player.Player.TryPutAwayLantern();
        yield return new WaitForSeconds(0.9f);
        _player.FaceUp(false);
        Vector2 from = _player.Player.transform.position;
        Vector2 to = (Vector2)IvyPosition + Vector2.down * 1.38f;
        float startSize = _camera.orthographicSize;
        Vector3 cameraStart = _camera.transform.position;
        Vector3 cameraEnd = new Vector3(IvyPosition.x, IvyPosition.y - 0.7f, cameraStart.z);
        float elapsed = 0f;
        if (Vector2.Distance(from, to) > 0.12f)
            _player.WalkUpForCutscene();
        while (elapsed < 1.1f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.1f));
            _player.SetPosition(Vector2.Lerp(from, to, t));
            _camera.orthographicSize = Mathf.Lerp(startSize, 2.95f, t);
            _camera.transform.position = Vector3.Lerp(cameraStart, cameraEnd, t);
            yield return null;
        }
        _player.SetPosition(to);
        _player.FaceUp(false);
        _normalIvySprite = _purified.sprite;

        yield return new WaitForSeconds(0.45f);
        BeginDialogue(_normalPortrait);
        yield return Line("Phoebe", "Ivy...? I finally found you.", PhoebeExpression.Worried);
        yield return Line("Ivy", "Phoebe... You came back for me, even after everything I did.");
        yield return Line("Phoebe", "I thought I could bring you home. Can you stay with me now?", PhoebeExpression.Worried);
        yield return Line("Ivy", "I was already gone, Phoebe. Only my soul remained, trapped in the forest.");
        yield return Line("Ivy", "Your light has freed us both. I can finally rest.");
        yield return Line("Phoebe", "But I don't know how to say goodbye.", PhoebeExpression.Worried);
        EndDialogue();
        _player.Lock();

        yield return new WaitForSeconds(0.25f);
        Vector2 hugStart = _player.Player.transform.position;
        Vector2 hugTarget = (Vector2)IvyPosition + Vector2.down * 0.38f;
        _player.WalkUpForCutscene();
        elapsed = 0f;
        const float runTime = 0.26f;
        while (elapsed < runTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / runTime);
            _player.SetPosition(Vector2.Lerp(hugStart, hugTarget, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        _player.SetPosition(hugTarget);
        _player.FaceUp(false);

        if (_hugFrames != null && _hugFrames.Length > 0 && _hugFrames[0] != null)
            yield return AnimateEmbrace();
        else if (_hugSprite != null)
        {
            if (_purifiedOutline != null)
                _purifiedOutline.enabled = false;
            _purified.sprite = _hugSprite;
            HidePlayerForEmbrace();
        }
        yield return new WaitForSeconds(0.48f);
        yield return HugCutscene();
        Vector3 animaOrigin = IvyPosition;
        yield return ReleaseEmbraceAndAscend(cameraStart, startSize);
        yield return ReceiveAnima(animaOrigin);
        yield return Fade(0f, 1f, 1.2f);
        LWBFGoodEnding.Begin();
    }

    private IEnumerator ReceiveAnima(Vector3 origin)
    {
        Sprite sprite = Resources.Load<Sprite>("LWBF/Spirits/Anima");
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        SpriteRenderer anima = null;
        if (sprite != null)
        {
            if (effects != null)
                anima = effects.NewVisual("Anima - Ivy's final gift", sprite, transform, _purified.sortingLayerID, _purified.sortingOrder + 20);
            else
            {
                anima = new GameObject("Anima - Ivy's final gift", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                anima.sprite = sprite;
                anima.sortingLayerID = _purified.sortingLayerID;
                anima.sortingOrder = _purified.sortingOrder + 20;
            }
        }
        if (anima != null)
        {
            Vector3 start = origin + Vector3.up * 2.5f;
            Vector3 hover = origin + Vector3.up * .25f;
            float elapsed = 0f;
            anima.transform.position = start;
            anima.color = Color.clear;
            while (elapsed < 1.6f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 1.6f);
                anima.transform.position = Vector3.Lerp(start, hover, Mathf.SmoothStep(0f, 1f, t));
                anima.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3f)));
                yield return null;
            }
            yield return new WaitForSeconds(.65f);
            Vector2 from = _player.Player.transform.position;
            Vector2 to = (Vector2)origin + Vector2.down * .65f;
            _player.WalkUpForCutscene();
            elapsed = 0f;
            while (elapsed < .55f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .55f));
                _player.SetPosition(Vector2.Lerp(from, to, t));
                anima.transform.position = hover + Vector3.up * Mathf.Sin(t * Mathf.PI) * .12f;
                yield return null;
            }
            _player.SetPosition(to);
            _player.FaceUp(false);
            Vector3 target = _player.Player.transform.position + Vector3.up * .4f;
            elapsed = 0f;
            while (elapsed < .85f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .85f));
                anima.transform.position = Vector3.Lerp(hover, target, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .25f;
                anima.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.75f, 1f, t));
                yield return null;
            }
            Destroy(anima.gameObject);
        }
        GameState.CollectThirdIngredient();
        _audio.PlayCollect();
        if (effects != null) effects.SoulMotes(_player.Player.transform.position);
        yield return ShowQuestBanner("Anima obtained!");
    }


    private IEnumerator ShowQuestBanner(string value)
    {
        RectTransform panel = new GameObject("Anima banner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        panel.SetParent(_root, false);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(1f, 1f);
        panel.anchoredPosition = new Vector2(520f, -96f);
        panel.sizeDelta = new Vector2(420f, 74f);

        Image back = panel.GetComponent<Image>();
        back.color = new Color(0.20f, 0.12f, 0.09f, 0f);
        back.raycastTarget = false;

        RectTransform border = new GameObject("Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        border.SetParent(panel, false);
        border.anchorMin = Vector2.zero;
        border.anchorMax = Vector2.one;
        border.offsetMin = new Vector2(3f, 3f);
        border.offsetMax = new Vector2(-3f, -3f);
        Image borderImage = border.GetComponent<Image>();
        borderImage.color = new Color(0.84f, 0.65f, 0.32f, 0f);
        borderImage.raycastTarget = false;

        RectTransform accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        accent.SetParent(panel, false);
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.anchoredPosition = new Vector2(0f, 0f);
        accent.sizeDelta = new Vector2(18f, -10f);
        Image accentImage = accent.GetComponent<Image>();
        accentImage.color = new Color(0.94f, 0.78f, 0.40f, 0f);
        accentImage.raycastTarget = false;

        TMP_Text label = Text(panel, value, new Vector2(26f, -4f), new Vector2(340f, 44f), 31f);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = new Color(LWBFUI.Gold.r, LWBFUI.Gold.g, LWBFUI.Gold.b, 0f);

        Vector2 hidden = new Vector2(520f, -96f);
        Vector2 shown = new Vector2(-26f, -96f);
        float elapsed = 0f;
        while (elapsed < 0.32f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.32f));
            panel.anchoredPosition = Vector2.Lerp(hidden, shown, t);
            back.color = new Color(0.20f, 0.12f, 0.09f, 0.96f * t);
            borderImage.color = new Color(0.84f, 0.65f, 0.32f, 0.80f * t);
            accentImage.color = new Color(0.94f, 0.78f, 0.40f, 0.95f * t);
            label.color = new Color(LWBFUI.Gold.r, LWBFUI.Gold.g, LWBFUI.Gold.b, t);
            yield return null;
        }

        panel.anchoredPosition = shown;
        back.color = new Color(0.20f, 0.12f, 0.09f, 0.96f);
        borderImage.color = new Color(0.84f, 0.65f, 0.32f, 0.80f);
        accentImage.color = new Color(0.94f, 0.78f, 0.40f, 0.95f);
        label.color = new Color(0.231f, 0.141f, 0.094f, 1f);

        yield return new WaitForSecondsRealtime(2.1f);

        elapsed = 0f;
        while (elapsed < 0.30f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.30f));
            panel.anchoredPosition = Vector2.Lerp(shown, hidden, t);
            float fade = 1f - t;
            back.color = new Color(0.20f, 0.12f, 0.09f, 0.96f * fade);
            borderImage.color = new Color(0.84f, 0.65f, 0.32f, 0.80f * fade);
            accentImage.color = new Color(0.94f, 0.78f, 0.40f, 0.95f * fade);
            label.color = new Color(LWBFUI.Gold.r, LWBFUI.Gold.g, LWBFUI.Gold.b, fade);
            yield return null;
        }

        if (panel != null)
            Destroy(panel.gameObject);
    }

    private IEnumerator HugCutscene()
    {
        yield return Fade(0f, 1f, 0.55f, true);
        Transform panel = MakePanel(new Color(1f, 0.985f, 0.93f));
        panel.gameObject.name = "Farewell embrace cutscene";
        if (_hugCutsceneArt != null)
        {
            Image art = PurificationUI.MakeImage("Embrace illustration", panel, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _hugCutsceneArt, Color.white);
            Stretch(art.rectTransform);
            art.preserveAspect = true;
        }

        string[] speakers = { "Ivy", "Phoebe", "Ivy", "Phoebe" };
        string[] lines = {
            "Then remember me as I was. Not as the shadow you fought. Let that be enough.",
            "I'll carry you with me. Always.",
            "Thank you, Phoebe. It's time for me to go.",
            "Goodbye, Ivy."
        };

        yield return Fade(1f, 0f, 0.65f, true);
        yield return new WaitForSecondsRealtime(0.85f);

        DialogueManager dialogue = DialogueManager.Instance;
        Canvas dialogueCanvas = dialogue != null ? dialogue.GetComponentInParent<Canvas>() : null;
        if (dialogue != null && dialogueCanvas != null)
        {
            int originalOrder = dialogueCanvas.sortingOrder;
            bool originalOverride = dialogueCanvas.overrideSorting;
            dialogueCanvas.overrideSorting = true;
            dialogueCanvas.sortingOrder = Mathf.Max(originalOrder, _canvas.sortingOrder + 1);
            dialogue.BeginTextOnlyCutscene();
            try
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (dialogue == null) break;
                    dialogue.ShowDialogue(speakers[i], lines[i]);
                    yield return new WaitUntil(() => dialogue == null || dialogue.CutsceneLineAcknowledged || !dialogue.IsOpen);
                }
            }
            finally
            {
                if (dialogue != null)
                    dialogue.CloseDialogue();
                if (dialogueCanvas != null)
                {
                    dialogueCanvas.sortingOrder = originalOrder;
                    dialogueCanvas.overrideSorting = originalOverride;
                }
            }
        }
        else
        {
            Debug.LogError("Zone32: DialogueCanvas is missing for the hug cutscene.");
            yield return new WaitForSecondsRealtime(2f);
        }

        yield return Fade(0f, 1f, 0.45f, true);
        panel.gameObject.SetActive(false);
        Destroy(panel.gameObject);
        yield return Fade(1f, 0f, 0.55f, true);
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
        _embraceVisual = visual;
        visual.sharedMaterial = material;
        visual.sortingLayerID = layer;
        visual.sortingOrder = order;
        SetEmbraceSprite(visual, _hugFrames[0]);
        float ivyHeight = Mathf.Max(.1f, _purified.bounds.size.y);
        float hugHeight = Mathf.Max(.1f, visual.bounds.size.y);
        hug.transform.localScale *= (ivyHeight / hugHeight) * 1.03f;
        hug.transform.position = new Vector3(center.x, _purified.bounds.min.y + visual.bounds.extents.y, center.z);
        visual.color = new Color(0.91f, 0.88f, 0.86f, 1f);
        _purified.gameObject.SetActive(false);
        HidePlayerForEmbrace();
        for (int i = 0; i < _hugFrames.Length; i++)
        {
            if (_hugFrames[i] != null)
                SetEmbraceSprite(visual, _hugFrames[i]);
            yield return new WaitForSeconds(i == 0 ? 0.28f : 0.18f);
        }
        if (_hugFrames.Length >= 3 && _hugFrames[_hugFrames.Length - 1] != null)
            _embraceBreathing = StartCoroutine(EmbraceBreathing(visual));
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
            SetEmbraceSprite(visual, _hugFrames[_hugFrames.Length - 1]);
            visual.transform.localScale *= 1.012f;
            yield return new WaitForSeconds(0.72f);
            if (visual == null)
                yield break;
            visual.transform.localScale /= 1.012f;
            yield return new WaitForSeconds(0.72f);
        }
    }

    private void HidePlayerForEmbrace()
    {
        _hiddenPlayerRenderers.Clear();
        foreach (SpriteRenderer renderer in _player.Player.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!renderer.enabled)
                continue;
            _hiddenPlayerRenderers.Add(renderer);
            renderer.enabled = false;
        }
    }

    private IEnumerator ReleaseEmbraceAndAscend(Vector3 cameraRest, float cameraRestSize)
    {
        yield return new WaitForSeconds(0.45f);
        if (_embraceBreathing != null)
        {
            StopCoroutine(_embraceBreathing);
            _embraceBreathing = null;
        }
        if (_embraceVisual != null)
        {
            _embraceVisual.gameObject.SetActive(false);
            Destroy(_embraceVisual.gameObject);
        }
        if (_normalIvySprite != null)
            SetEmbraceSprite(_purified, _normalIvySprite);
        _purified.gameObject.SetActive(true);
        _purified.color = new Color(0.85f, 0.82f, 0.81f, 1f);
        if (_purifiedOutline != null)
            _purifiedOutline.enabled = true;
        foreach (SpriteRenderer renderer in _hiddenPlayerRenderers)
            if (renderer != null)
                renderer.enabled = true;
        _hiddenPlayerRenderers.Clear();
        _player.FaceUp(false);

        Vector3 origin = _purified.transform.position;
        Vector2 playerFrom = _player.Player.transform.position;
        Vector2 playerTo = (Vector2)origin + Vector2.down * 1.38f;
        _player.FaceUp(false);
        float back = 0f;
        while (back < 0.5f)
        {
            back += Time.deltaTime;
            _player.SetPosition(Vector2.Lerp(playerFrom, playerTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(back / 0.5f))));
            yield return null;
        }
        _player.SetPosition(playerTo);
        _player.FaceUp(false);
        yield return new WaitForSeconds(0.35f);
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        if (effects != null)
            effects.SoulMotes(origin);
        _audio.PlayPurification();
        Vector3 scale = _purified.transform.localScale;
        Vector3 camFrom = _camera.transform.position;
        float sizeFrom = _camera.orthographicSize;
        Vector3 lightFrom = _ivyLight != null ? _ivyLight.transform.position : origin;
        Color outline = _purifiedOutline != null ? _purifiedOutline.color : Color.white;
        float elapsed = 0f;
        const float duration = 4.1f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float rise = Mathf.SmoothStep(0f, 1f, t);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.43f, 1f, t));
            Vector3 delta = new Vector3(Mathf.Sin(rise * Mathf.PI) * 0.16f, rise * 3.6f, 0f);
            _purified.transform.position = origin + delta;
            _purified.transform.localScale = scale * Mathf.Lerp(1f, 0.28f, rise);
            _purified.color = new Color(1f, 0.94f, 0.77f, fade);
            if (_purifiedOutline != null)
                _purifiedOutline.color = new Color(outline.r, outline.g, outline.b, outline.a * fade);
            if (_ivyLight != null)
            {
                _ivyLight.transform.position = lightFrom + delta;
                _ivyLight.intensity = (0.27f + Mathf.Sin(t * Mathf.PI) * 0.19f) * fade;
            }
            _camera.orthographicSize = Mathf.Lerp(sizeFrom, cameraRestSize, rise);
            _camera.transform.position = Vector3.Lerp(camFrom, cameraRest, rise);
            yield return null;
        }
        _purified.gameObject.SetActive(false);
        if (_ivyLight != null)
        {
            _ivyLight.intensity = 0f;
            _ivyLight.enabled = false;
        }
        _camera.orthographicSize = cameraRestSize;
        _camera.transform.position = cameraRest;
        yield return new WaitForSeconds(1.25f);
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
        Transform panel = MakePanel(new Color(0.066f, 0.047f, 0.091f));
        Canvas.ForceUpdateCanvases();
        RectTransform panelRect = (RectTransform)panel;
        float width = panelRect.rect.width;
        float height = panelRect.rect.height;
        Image shadowIvy = null;
        if (_badIvySilhouette != null)
        {
            float shadowHeight = height * 1.04f;
            shadowIvy = PurificationUI.MakeImage("Ivy behind the shadows", panel, new Vector2(0.65f, 0f), Vector2.zero, new Vector2(shadowHeight * _badIvySilhouette.rect.width / _badIvySilhouette.rect.height, shadowHeight), _badIvySilhouette, Color.clear);
            shadowIvy.rectTransform.pivot = new Vector2(0.5f, 0f);
            shadowIvy.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            shadowIvy.preserveAspect = true;
        }
        List<BadTendril> tendrils = new List<BadTendril>();
        tendrils.Add(MakeBadTendril(panel, false, 0.79f, 0.48f, 0.28f, -15f, 0.76f, 2.0f, 0.62f, 1, true, width, height));
        tendrils.Add(MakeBadTendril(panel, true, 0.84f, 0.43f, 0.24f, -24f, 1.14f, 1.8f, 0.56f, 7, false, width, height));
        tendrils.Add(MakeBadTendril(panel, true, 0.53f, 0.52f, 0.30f, 17f, 0.40f, 1.8f, 0.68f, 4, true, width, height));
        tendrils.Add(MakeBadTendril(panel, false, 0.52f, 0.50f, 0.27f, -14f, 0.95f, 1.8f, 0.65f, 10, true, width, height));

        float portraitHeight = height * 0.92f;
        float portraitAspect = _phoebeWorried != null && _phoebeWorried.rect.height > 0f ? _phoebeWorried.rect.width / _phoebeWorried.rect.height : 720f / 954f;
        portraitHeight = Mathf.Min(portraitHeight, width * 0.82f / portraitAspect);
        Image portrait = PurificationUI.MakeImage("Phoebe", panel, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(portraitHeight * portraitAspect, portraitHeight), _phoebeWorried, Color.white);
        portrait.rectTransform.pivot = new Vector2(0.5f, 0f);
        portrait.rectTransform.anchoredPosition = Vector2.zero;
        portrait.preserveAspect = true;
        Image corruption = null;
        if (_badCorruptionFrames != null && _badCorruptionFrames.Length > 0)
        {
            corruption = PurificationUI.MakeImage("Corruption spreading", portrait.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _badCorruptionFrames[0], Color.clear);
            Stretch(corruption.rectTransform);
            corruption.preserveAspect = false;
        }

        tendrils.Add(MakeBadTendril(panel, false, 0.05f, 0.63f, 0.34f, 19f, 0.10f, 1.85f, 0.94f, 3, false, width, height));
        tendrils.Add(MakeBadTendril(panel, true, 0.03f, 0.57f, 0.31f, 29f, 0.27f, 1.75f, 0.88f, 9, false, width, height));
        tendrils.Add(MakeBadTendril(panel, true, 0.31f, 0.59f, 0.30f, 6f, 0.78f, 1.95f, 0.94f, 6, true, width, height));
        tendrils.Add(MakeBadTendril(panel, false, 0.30f, 0.60f, 0.29f, 10f, 1.18f, 1.75f, 0.96f, 13, false, width, height));
        tendrils.Add(MakeBadTendril(panel, true, 0.12f, 0.68f, 0.36f, 20f, 1.55f, 1.70f, 0.99f, 1, true, width, height));

        Image vignette = null;
        if (_badVignette != null)
        {
            vignette = PurificationUI.MakeImage("Deepening shadow", panel, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _badVignette, new Color(1f, 1f, 1f, 0.40f));
            Stretch(vignette.rectTransform);
        }
        AnimateBadTendrils(tendrils, 0f);
        yield return Fade(1f, 0f, 0.80f);
        StartCoroutine(_audio.FadeBadEnding(3.20f));
        float elapsed = 0f;
        const float captureDuration = 3.45f;
        while (elapsed < captureDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            AnimateBadTendrils(tendrils, elapsed);
            float capture = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, captureDuration, elapsed));
            portrait.color = Color.Lerp(Color.white, new Color(0.43f, 0.34f, 0.49f), capture);
            float shake = Mathf.Sin(capture * Mathf.PI) * 4.5f;
            portrait.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(elapsed * 21f) * shake, 0f);
            if (vignette != null)
                vignette.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.40f, 0.95f, capture));
            if (shadowIvy != null)
            {
                float revealShadow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 2.65f, elapsed));
                shadowIvy.color = new Color(1f, 1f, 1f, revealShadow * 0.94f);
                shadowIvy.rectTransform.anchoredPosition = new Vector2(-22f * revealShadow, -30f + 30f * revealShadow);
            }
            if (corruption != null)
            {
                float spread = Mathf.InverseLerp(1.0f, captureDuration, elapsed);
                int frame = Mathf.Clamp(Mathf.FloorToInt(spread * _badCorruptionFrames.Length), 0, _badCorruptionFrames.Length - 1);
                if (_badCorruptionFrames[frame] != null)
                    corruption.sprite = _badCorruptionFrames[frame];
                corruption.color = new Color(0.63f, 0.51f, 0.72f, Mathf.Clamp01(spread * 2.5f));
            }
            yield return null;
        }
        portrait.rectTransform.anchoredPosition = Vector2.zero;
        portrait.color = new Color(0.43f, 0.34f, 0.49f);
        if (shadowIvy != null)
            shadowIvy.color = new Color(1f, 1f, 1f, 0.94f);
        if (corruption != null)
        {
            corruption.sprite = _badCorruptionFrames[_badCorruptionFrames.Length - 1];
            corruption.color = new Color(0.63f, 0.51f, 0.72f, 1f);
        }
        if (vignette != null)
            vignette.color = new Color(1f, 1f, 1f, 0.95f);
        StartCoroutine(IdleBadTendrils(panel, tendrils, elapsed));

        GameObject result = new GameObject("Bad ending result", typeof(RectTransform), typeof(CanvasGroup));
        result.transform.SetParent(panel, false);
        Stretch((RectTransform)result.transform);
        CanvasGroup group = result.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        ShowTitle(result.transform, "LOST IN THE DARKNESS", "BAD ENDING", "The forest remembers every light it has swallowed.");
        MakeButton(result.transform, "Try Again", new Vector2(-190f, 95f), Retry);
        MakeButton(result.transform, "Main Menu", new Vector2(190f, 95f), MainMenu);
        float reveal = 0f;
        while (reveal < 0.85f)
        {
            reveal += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reveal / 0.85f));
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    private sealed class BadTendril
    {
        public Image Visual;
        public float Side;
        public float Delay;
        public float Duration;
        public float Angle;
        public float Opacity;
        public int Phase;
        public bool Invert;
    }

    private BadTendril MakeBadTendril(Transform panel, bool right, float y, float length, float thickness, float angle, float delay, float duration, float opacity, int phase, bool invert, float width, float height)
    {
        Sprite sprite = _badRootFrames != null && _badRootFrames.Length > 0 ? _badRootFrames[0] : _darknessLeft;
        float side = right ? -1f : 1f;
        Image visual = PurificationUI.MakeImage("Creeping forest root", panel, new Vector2(right ? 1f : 0f, y), Vector2.zero, new Vector2(width * length, height * thickness), sprite, Color.clear);
        visual.rectTransform.pivot = new Vector2(0f, 0.5f);
        visual.rectTransform.anchoredPosition = new Vector2(-side * 17f, 0f);
        visual.rectTransform.localScale = new Vector3(side * 0.01f, invert ? -1f : 1f, 1f);
        visual.preserveAspect = false;
        visual.raycastTarget = false;
        return new BadTendril { Visual = visual, Side = side, Delay = delay, Duration = duration, Angle = angle, Opacity = opacity, Phase = phase, Invert = invert };
    }

    private void AnimateBadTendrils(List<BadTendril> tendrils, float elapsed)
    {
        foreach (BadTendril tendril in tendrils)
        {
            if (tendril.Visual == null)
                continue;
            float raw = Mathf.Clamp01((elapsed - tendril.Delay) / tendril.Duration);
            float growth = Mathf.SmoothStep(0f, 1f, raw);
            float breath = Mathf.Sin(elapsed * 2.3f + tendril.Phase * 0.69f);
            float twist = Mathf.Sin(elapsed * 1.7f + tendril.Phase * 0.83f);
            RectTransform rect = tendril.Visual.rectTransform;
            rect.localScale = new Vector3(tendril.Side * Mathf.Max(0.01f, growth) * (1f + breath * 0.035f), (tendril.Invert ? -1f : 1f) * Mathf.Lerp(0.78f, 1f, growth) * (1f + twist * 0.045f), 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, tendril.Side * (tendril.Angle + 5f * twist));
            tendril.Visual.color = new Color(1f, 1f, 1f, tendril.Opacity * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(raw * 3f)));
            if (_badRootFrames != null && _badRootFrames.Length > 0)
            {
                int frame = (Mathf.FloorToInt(elapsed * 10f) + tendril.Phase) % _badRootFrames.Length;
                Sprite sprite = _badRootFrames[frame];
                if (sprite != null && tendril.Visual.sprite != sprite)
                    tendril.Visual.sprite = sprite;
            }
        }
    }

    private IEnumerator IdleBadTendrils(Transform panel, List<BadTendril> tendrils, float elapsed)
    {
        while (panel != null && panel.gameObject.activeInHierarchy)
        {
            elapsed += Time.unscaledDeltaTime;
            AnimateBadTendrils(tendrils, elapsed);
            yield return null;
        }
    }

    private void ShowGoodPanel()
    {
        Transform panel = MakePanel(Color.black);
        if (_goodEndingArt != null)
        {
            Image art = PurificationUI.MakeImage("Good ending illustration", panel, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, _goodEndingArt, Color.white);
            Stretch(art.rectTransform);
            art.preserveAspect = true;
        }
        Image footer = PurificationUI.MakeImage("Good ending footer", panel, new Vector2(.5f,0),new Vector2(0,155),new Vector2(1920,310),null,new Color(.08f,.055f,.08f,.86f));
        footer.rectTransform.anchorMin=new Vector2(0,0);footer.rectTransform.anchorMax=new Vector2(1,0);footer.rectTransform.sizeDelta=new Vector2(0,310);
        Image rule = PurificationUI.MakeImage("Gold divider",panel,new Vector2(.5f,0),new Vector2(0,308),new Vector2(850,2),null,new Color(.92f,.75f,.46f,.85f));
        TMP_Text heading=Text(panel,"A LIGHT IN THE DARKNESS",new Vector2(0,263),new Vector2(1600,65),48);
        heading.color=new Color(1f,.89f,.64f);
        Text(panel,"GOOD ENDING",new Vector2(0,207),new Vector2(1000,45),31);
        Text(panel,"Ivy found peace, and the forest found its dawn.",new Vector2(0,155),new Vector2(1500,60),28);
        MakeButton(panel, "Main Menu", new Vector2(0f, 82f), MainMenu);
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
        if (CheckpointSaveManager.Instance != null && CheckpointSaveManager.Instance.HasSave) CheckpointSaveManager.Instance.LoadSavedScene();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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
