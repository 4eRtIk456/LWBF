using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Zone2FinaleTrigger : MonoBehaviour
{
    [Header("Conditions")]
    [Range(1, 3)]
    [SerializeField] private int _requiredMushrooms = 3;

    [Header("References")]
    [SerializeField] private PlayerInput _playerInput;
    [SerializeField] private IvySpawnManager _ivySpawnManager;
    [SerializeField] private Light2D _normalLanternLight;
    [SerializeField] private Light2D _focusedLanternLight;
    [SerializeField] private GameObject _lanternHudRoot;

    [Header("Cutscene Lantern")]
    [SerializeField] private string _lanternIdleState = "Lantern_Idle_Down";
    [SerializeField] private string _noLanternIdleState = "Idle_Down";
    [SerializeField] private float _cutsceneLightIntensity = 0.8f;

    [Header("Cutscene Ivy")]
    [SerializeField] private IvyForestEnemy _ivyVisualPrefab;
    [SerializeField] private Vector2 _ivyOffsetFromPhoebe = new Vector2(2f, 0.2f);
    [SerializeField] private Color _ivySilhouetteColor =
        new Color(0.18f, 0.12f, 0.25f, 1f);
    [SerializeField] private float _ivyAppearDuration = 0.8f;

    [Header("Ivy Attack")]
    [SerializeField] private float _ivyAttackPreparation = 0.3f;
    [SerializeField] private float _ivyAttackDuration = 0.16f;
    [SerializeField] private Vector2 _ivyAttackOffset = new Vector2(0.6f, 0.1f);

    [Header("Lantern Break UI")]
    [SerializeField] private CanvasGroup _lanternBreakCanvasGroup;
    [SerializeField] private Image _lanternImage;
    [SerializeField] private Sprite _lanternIntactSprite;
    [SerializeField] private Sprite _lanternBrokenSprite;
    [SerializeField] private RectTransform _shardParent;
    [SerializeField] private List<Sprite> _shardSprites = new List<Sprite>();

    [Header("Lantern Break Timing")]
    [SerializeField] private float _intactHoldDuration = 0.35f;
    [SerializeField] private float _brokenHoldDuration = 0.55f;
    [SerializeField] private float _breakFadeDuration = 0.3f;

    [Header("Five Flying Shards")]
    [SerializeField] private float _shardDuration = 0.8f;
    [SerializeField] private float _shardTravelDistance = 230f;
    [SerializeField] private float _shardSize = 56f;

    [Header("Transition To Zone 3.1")]
    [SerializeField] private CanvasGroup _transitionFadeGroup;
    [SerializeField] private float _fadeToBlackDuration = 1.2f;
    [SerializeField] private float _blackScreenDuration = 0.7f;
    [SerializeField] private string _destinationScene = "Level3.1";

    private const int ShardCount = 5;

    private bool _finaleTriggered;
    private IvyForestEnemy _cutsceneIvy;
    private Coroutine _transitionCoroutine;

    private void Awake()
    {
        if (_lanternBreakCanvasGroup != null)
        {
            _lanternBreakCanvasGroup.alpha = 0f;
            _lanternBreakCanvasGroup.gameObject.SetActive(false);
        }

        if (_transitionFadeGroup != null)
        {
            _transitionFadeGroup.gameObject.SetActive(true);
            _transitionFadeGroup.alpha = 0f;
            _transitionFadeGroup.interactable = false;
            _transitionFadeGroup.blocksRaycasts = false;
        }
    }

    private void OnEnable()
    {
        GameState.OnStateChanged += CheckMushroomCollection;
    }

    private void Start()
    {
        CheckMushroomCollection();
    }

    private void OnDisable()
    {
        GameState.OnStateChanged -= CheckMushroomCollection;
    }

    private void CheckMushroomCollection()
    {
        if (_finaleTriggered ||
            GameState.GhostMushroomCount < _requiredMushrooms)
        {
            return;
        }

        _finaleTriggered = true;

        StopNormalIvy();
        StartCoroutine(WaitForMushroomDialogue());
    }

    private void StopNormalIvy()
    {
        if (_ivySpawnManager == null)
        {
            _ivySpawnManager = FindFirstObjectByType<IvySpawnManager>();
        }

        if (_ivySpawnManager != null)
        {
            _ivySpawnManager.enabled = false;
        }

        IvyForestEnemy[] enemies =
            FindObjectsByType<IvyForestEnemy>(FindObjectsSortMode.None);

        foreach (IvyForestEnemy enemy in enemies)
        {
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        Debug.Log("Zone2 Finale: Normal Ivy stopped.");
    }

    private IEnumerator WaitForMushroomDialogue()
    {
        yield return null;

        while (DialogueManager.Instance != null &&
               DialogueManager.Instance.IsOpen)
        {
            yield return null;
        }

        if (!PreparePhoebeForCutscene())
        {
            yield break;
        }

        yield return StartCoroutine(ShowCutsceneIvy());
        yield return StartCoroutine(PlayFinalDialogue());
    }

    private bool PreparePhoebeForCutscene()
    {
        if (_playerInput == null)
        {
            _playerInput = FindFirstObjectByType<PlayerInput>();
        }

        if (_playerInput == null)
        {
            Debug.LogError("Zone2 Finale: PlayerInput not found.");
            return false;
        }

        PhoebeMovement movement =
            _playerInput.GetComponent<PhoebeMovement>();

        LanternAim aim =
            _playerInput.GetComponent<LanternAim>();

        LanternEnergy energy =
            _playerInput.GetComponent<LanternEnergy>();

        Rigidbody2D rb =
            _playerInput.GetComponent<Rigidbody2D>();

        Animator animator =
            _playerInput.GetComponent<Animator>();

        if (aim != null)
        {
            aim.enabled = false;
        }

        if (movement != null)
        {
            movement.StopAllCoroutines();
            movement.enabled = false;
        }

        if (energy != null)
        {
            energy.enabled = false;
        }

        _playerInput.DeactivateInput();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (_focusedLanternLight != null)
        {
            _focusedLanternLight.enabled = false;
            _focusedLanternLight.intensity = 0f;
        }

        if (_normalLanternLight != null)
        {
            _normalLanternLight.gameObject.SetActive(true);
            _normalLanternLight.enabled = true;
            _normalLanternLight.intensity = _cutsceneLightIntensity;
        }

        if (animator != null)
        {
            animator.Play(_lanternIdleState, 0, 0f);
            animator.Update(0f);
        }

        if (_lanternHudRoot != null)
        {
            _lanternHudRoot.SetActive(false);
        }

        Debug.Log("Zone2 Finale: Phoebe locked. Cutscene lantern activated.");
        return true;
    }

    private IEnumerator ShowCutsceneIvy()
    {
        if (_ivyVisualPrefab == null)
        {
            Debug.LogWarning("Zone2 Finale: Ivy Visual Prefab is not assigned.");
            yield break;
        }

        Vector3 spawnPosition =
            _playerInput.transform.position +
            new Vector3(_ivyOffsetFromPhoebe.x, _ivyOffsetFromPhoebe.y, 0f);

        _cutsceneIvy = Instantiate(
            _ivyVisualPrefab,
            spawnPosition,
            Quaternion.identity
        );

        _cutsceneIvy.enabled = false;

        SpriteRenderer ivyRenderer = _cutsceneIvy.GetComponent<SpriteRenderer>();

        if (ivyRenderer == null)
        {
            Debug.LogError("Zone2 Finale: Cutscene Ivy SpriteRenderer not found.");
            Destroy(_cutsceneIvy.gameObject);
            _cutsceneIvy = null;
            yield break;
        }

        Color finalColor = _ivySilhouetteColor;
        Color startColor = finalColor;
        startColor.a = 0f;
        ivyRenderer.color = startColor;

        if (SfxManager.Instance != null)
        {
            SfxManager.Instance.PlayIvySilhouetteAppear();
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _ivyAppearDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            Color currentColor = finalColor;
            currentColor.a = Mathf.Lerp(0f, finalColor.a, t);
            ivyRenderer.color = currentColor;

            yield return null;
        }

        ivyRenderer.color = finalColor;
        Debug.Log("Zone2 Finale: Cutscene Ivy appeared successfully.");
    }

    private IEnumerator PlayFinalDialogue()
    {
        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            Debug.LogError("Zone2 Finale: DialogueManager not found.");
            yield break;
        }

        if (!dialogue.BeginCutscenePortraits())
        {
            Debug.LogError("Zone2 Finale: Cutscene portraits could not be activated.");
            yield break;
        }

        yield return ShowPhoebeLine(
            "Who are you?! You've been following me since the Lunar Tree... What do you want from me?",
            PhoebeExpression.Worried
        );

        yield return ShowIvyLine("...");

        yield return ShowPhoebeLine(
            "Enough! Stop following me!",
            PhoebeExpression.Angry
        );

        yield return ShowIvyLine("Your light...It's dangerous...");
        yield return ShowIvyLine("I must take it away from you.");

        yield return StartCoroutine(PlayIvyAttack());

        yield return ShowPhoebeLine("AAAH!", PhoebeExpression.Shocked);

        dialogue.CloseDialogue();

        yield return StartCoroutine(PlayLanternBreak());

        Debug.Log("Zone2 Finale: Lantern broken. Starting transition to Zone 3.1.");

        if (_transitionCoroutine != null)
        {
            yield return _transitionCoroutine;
        }
        else
        {
            yield return StartCoroutine(TransitionToZone31());
        }
    }

    private IEnumerator PlayIvyAttack()
    {
        if (_cutsceneIvy == null || _playerInput == null)
        {
            Debug.LogWarning("Zone2 Finale: Ivy attack reference missing.");
            yield break;
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, _ivyAttackPreparation)
        );

        Transform ivyTransform = _cutsceneIvy.transform;
        Vector3 startPosition = ivyTransform.position;

        Vector3 targetPosition =
            _playerInput.transform.position +
            new Vector3(_ivyAttackOffset.x, _ivyAttackOffset.y, 0f);

        targetPosition.z = startPosition.z;

        float duration = Mathf.Max(0.01f, _ivyAttackDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            ivyTransform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        ivyTransform.position = targetPosition;
        Debug.Log("Zone2 Finale: Ivy reached Phoebe.");
    }

    private IEnumerator PlayLanternBreak()
    {
        if (_lanternBreakCanvasGroup == null ||
            _lanternImage == null ||
            _lanternIntactSprite == null ||
            _lanternBrokenSprite == null)
        {
            Debug.LogError("Zone2 Finale: Lantern break UI references are missing.");
            BreakPhoebesLantern();
            yield break;
        }

        _lanternBreakCanvasGroup.gameObject.SetActive(true);
        _lanternBreakCanvasGroup.alpha = 1f;

        _lanternImage.sprite = _lanternIntactSprite;

        RectTransform lanternRect = _lanternImage.rectTransform;
        Vector3 originalScale = lanternRect.localScale;

        float elapsed = 0f;
        float popDuration = 0.15f;

        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / popDuration);

            lanternRect.localScale = Vector3.Lerp(
                originalScale * 0.92f,
                originalScale * 1.06f,
                t
            );

            yield return null;
        }

        lanternRect.localScale = originalScale * 1.06f;

        yield return new WaitForSeconds(
            Mathf.Max(0f, _intactHoldDuration)
        );

        _lanternImage.sprite = _lanternBrokenSprite;

        if (SfxManager.Instance != null)
        {
            SfxManager.Instance.PlayLanternBreak();
        }

        BreakPhoebesLantern();

        yield return StartCoroutine(ScatterShards());

        yield return new WaitForSeconds(
            Mathf.Max(0f, _brokenHoldDuration)
        );

        if (_transitionFadeGroup != null && _transitionCoroutine == null)
        {
            _transitionCoroutine = StartCoroutine(TransitionToZone31());
        }

        float fadeDuration = Mathf.Max(0.01f, _breakFadeDuration);
        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            _lanternBreakCanvasGroup.alpha = 1f - t;

            yield return null;
        }

        _lanternBreakCanvasGroup.alpha = 0f;
        _lanternBreakCanvasGroup.gameObject.SetActive(false);
        lanternRect.localScale = originalScale;
    }

    private void BreakPhoebesLantern()
    {
        if (_normalLanternLight != null)
        {
            _normalLanternLight.intensity = 0f;
            _normalLanternLight.enabled = false;
        }

        if (_focusedLanternLight != null)
        {
            _focusedLanternLight.intensity = 0f;
            _focusedLanternLight.enabled = false;
        }

        if (_playerInput != null)
        {
            Animator animator = _playerInput.GetComponent<Animator>();

            if (animator != null)
            {
                animator.Play(_noLanternIdleState, 0, 0f);
                animator.Update(0f);
            }
        }

        Debug.Log("Zone2 Finale: Phoebe's lantern light is gone.");
    }

    private IEnumerator ScatterShards()
    {
        if (_shardParent == null ||
            _shardSprites == null ||
            _shardSprites.Count == 0)
        {
            Debug.LogWarning("Zone2 Finale: Shard sprites or parent are missing.");

            yield return new WaitForSeconds(
                Mathf.Max(0.01f, _shardDuration)
            );
            yield break;
        }

        List<Image> shardImages = new List<Image>();
        List<Vector2> directions = new List<Vector2>();
        List<float> distances = new List<float>();
        List<float> rotations = new List<float>();

        Vector3 lanternWorldCenter =
            _lanternImage.rectTransform.TransformPoint(
                _lanternImage.rectTransform.rect.center
            );

        Vector3 localCenter =
            _shardParent.InverseTransformPoint(lanternWorldCenter);

        Vector2 startPosition = new Vector2(localCenter.x, localCenter.y);

        for (int i = 0; i < ShardCount; i++)
        {
            GameObject shardObject = new GameObject(
                "LanternShard_" + i,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            shardObject.transform.SetParent(_shardParent, false);

            Image shardImage = shardObject.GetComponent<Image>();
            shardImage.sprite = _shardSprites[i % _shardSprites.Count];
            shardImage.color = Color.white;
            shardImage.preserveAspect = true;
            shardImage.raycastTarget = false;

            RectTransform shardRect = shardImage.rectTransform;
            shardRect.anchorMin = new Vector2(0.5f, 0.5f);
            shardRect.anchorMax = new Vector2(0.5f, 0.5f);
            shardRect.pivot = new Vector2(0.5f, 0.5f);
            shardRect.anchoredPosition = startPosition;

            float size = _shardSize * Random.Range(0.75f, 1.15f);
            shardRect.sizeDelta = new Vector2(size, size);

            float angle =
                (i * 360f / ShardCount + Random.Range(-20f, 20f)) *
                Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            );

            float distance =
                _shardTravelDistance * Random.Range(0.8f, 1.2f);

            float rotation = Random.Range(-360f, 360f);

            shardImages.Add(shardImage);
            directions.Add(direction);
            distances.Add(distance);
            rotations.Add(rotation);
        }

        float duration = Mathf.Max(0.01f, _shardDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float movementT = 1f - Mathf.Pow(1f - t, 2f);

            for (int i = 0; i < shardImages.Count; i++)
            {
                Image shardImage = shardImages[i];

                if (shardImage == null)
                {
                    continue;
                }

                RectTransform shardRect = shardImage.rectTransform;

                Vector2 movement =
                    directions[i] * distances[i] * movementT;

                movement.y -= 70f * t * t;

                shardRect.anchoredPosition = startPosition + movement;

                shardRect.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    rotations[i] * t
                );

                Color color = Color.white;
                color.a = 1f - Mathf.Clamp01((t - 0.55f) / 0.45f);
                shardImage.color = color;
            }

            yield return null;
        }

        foreach (Image shardImage in shardImages)
        {
            if (shardImage != null)
            {
                Destroy(shardImage.gameObject);
            }
        }
    }

    private IEnumerator TransitionToZone31()
    {
        if (_transitionFadeGroup == null)
        {
            Debug.LogError("Zone2 Finale: Transition Fade Group is not assigned.");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(_destinationScene))
        {
            Debug.LogError("Zone2 Finale: Destination Scene is empty.");
            yield break;
        }

        _transitionFadeGroup.gameObject.SetActive(true);
        _transitionFadeGroup.alpha = 0f;
        _transitionFadeGroup.blocksRaycasts = true;

        float duration = Mathf.Max(0.01f, _fadeToBlackDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            _transitionFadeGroup.alpha = t;
            yield return null;
        }

        _transitionFadeGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _blackScreenDuration)
        );

        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(_destinationScene))
        {
            Debug.LogError(
                "Zone2 Finale: Scene " + _destinationScene +
                " was not found in Build Profiles Scene List."
            );
            yield break;
        }

        SceneManager.LoadScene(_destinationScene);
    }

    private IEnumerator ShowPhoebeLine(
        string message,
        PhoebeExpression expression)
    {
        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            yield break;
        }

        dialogue.ShowDialogue("Phoebe", message, expression);

        yield return new WaitUntil(
            () => dialogue == null || dialogue.CutsceneLineAcknowledged
        );
    }

    private IEnumerator ShowIvyLine(string message)
    {
        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            yield break;
        }

        dialogue.ShowIvyDialogue("???", message);

        yield return new WaitUntil(
            () => dialogue == null || dialogue.CutsceneLineAcknowledged
        );
    }
}
