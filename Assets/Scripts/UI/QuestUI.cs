using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class QuestUI : MonoBehaviour
{
    [Header("Notification")]
    [SerializeField] private RectTransform _questNotification;
    [SerializeField] private float _slideDuration = 0.6f;
    [SerializeField] private float _offscreenPadding = 50f;

    [Header("Journal")]
    [SerializeField] private GameObject _journalPanel;
    [SerializeField] private TMP_Text _journalText;
    [SerializeField] private Animator _journalAnimator;
    [SerializeField] private AnimationClip _openingClip;
    [SerializeField] private AnimationClip _closingClip;
    [SerializeField] private CanvasGroup _journalTextCanvasGroup;
    [SerializeField] private float _textFadeDuration = 0.35f;

    [Header("Animation States")]
    [SerializeField] private string _openingStateName = "QuestOpening";
    [SerializeField] private string _closingStateName = "QuestClosing";

    private static QuestStage? _acknowledgedQuestStage;

    private Vector2 _notificationPosition;
    private Coroutine _notificationCoroutine;
    private Coroutine _journalCoroutine;

    private QuestStage _lastQuestStage = QuestStage.Intro;
    private PhoebeMovement _playerMovement;
    private bool _wasMovementEnabled;
    private bool _journalOpen;
    private bool _journalAnimating;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetNotificationState()
    {
        _acknowledgedQuestStage = null;
    }

    private void Awake()
    {
        if (_questNotification == null ||
            _journalPanel == null ||
            _journalText == null ||
            _journalAnimator == null ||
            _openingClip == null ||
            _closingClip == null ||
            _journalTextCanvasGroup == null)
        {
            Debug.LogError(
                "QuestUI: Missing references in Inspector!",
                this
            );

            enabled = false;
            return;
        }

        if (transform.localScale == Vector3.zero)
        {
            transform.localScale = Vector3.one;
        }

        _notificationPosition =
            _questNotification.anchoredPosition;

        _questNotification.gameObject.SetActive(false);
        _journalText.gameObject.SetActive(false);
        _journalPanel.SetActive(false);
        _journalTextCanvasGroup.alpha = 0f;

    }

    private void OnEnable()
    {
        GameState.OnStateChanged += RefreshQuest;
        RefreshQuest();
    }

    private void OnDisable()
    {
        GameState.OnStateChanged -= RefreshQuest;

        if (_notificationCoroutine != null)
        {
            StopCoroutine(_notificationCoroutine);
            _notificationCoroutine = null;
        }

        if (_journalCoroutine != null)
        {
            StopCoroutine(_journalCoroutine);
            _journalCoroutine = null;
        }

        if (_journalText != null)
        {
            _journalText.gameObject.SetActive(false);
        }

        if (_journalPanel != null)
        {
            _journalPanel.SetActive(false);
        }

        _journalOpen = false;
        _journalAnimating = false;

        RestorePlayerMovement();
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        bool qPressed =
            Keyboard.current.qKey.wasPressedThisFrame;

        bool escapePressed =
            Keyboard.current.escapeKey.wasPressedThisFrame;

        if (_journalAnimating)
        {
            return;
        }

        if (_journalOpen)
        {
            if (qPressed || escapePressed)
            {
                CloseJournal();
            }

            return;
        }

        if (!qPressed)
        {
            return;
        }

        if (DialogueManager.Instance != null &&
            DialogueManager.Instance.IsOpen)
        {
            return;
        }

        OpenJournal();
    }

    private void RefreshQuest()
    {
        if (_journalText == null)
        {
            return;
        }

        UpdateJournalText();

        QuestStage currentStage = GameState.CurrentQuest;

        if (currentStage == QuestStage.Intro)
        {
            HideNotification();
            _lastQuestStage = currentStage;
            return;
        }

        if (currentStage == _lastQuestStage)
        {
            return;
        }

        _lastQuestStage = currentStage;

        if (_acknowledgedQuestStage == currentStage)
        {
            HideNotification();
            return;
        }

        ShowNotification();
    }

    private void ShowNotification()
    {
        if (_notificationCoroutine != null)
        {
            StopCoroutine(_notificationCoroutine);
        }

        _questNotification.gameObject.SetActive(true);

        _notificationCoroutine =
            StartCoroutine(SlideNotification());
    }

    private void HideNotification()
    {
        if (_notificationCoroutine != null)
        {
            StopCoroutine(_notificationCoroutine);
            _notificationCoroutine = null;
        }

        _questNotification.gameObject.SetActive(false);
    }

    private IEnumerator SlideNotification()
    {
        float offscreenX =
            _questNotification.rect.width *
            _questNotification.pivot.x +
            _offscreenPadding;

        Vector2 startPosition = new Vector2(
            offscreenX,
            _notificationPosition.y
        );

        _questNotification.anchoredPosition = startPosition;

        float elapsed = 0f;
        float duration = Mathf.Max(_slideDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            _questNotification.anchoredPosition =
                Vector2.Lerp(
                    startPosition,
                    _notificationPosition,
                    t
                );

            yield return null;
        }

        _questNotification.anchoredPosition =
            _notificationPosition;

        _notificationCoroutine = null;
    }

    private void OpenJournal()
    {
        if (_journalOpen || _journalAnimating)
        {
            return;
        }

        _journalOpen = true;
        _journalAnimating = true;

        _acknowledgedQuestStage = GameState.CurrentQuest;

        HideNotification();
        UpdateJournalText();

        _playerMovement =
            FindFirstObjectByType<PhoebeMovement>();

        if (_playerMovement != null)
        {
            _wasMovementEnabled = _playerMovement.enabled;
            _playerMovement.enabled = false;
        }

        _journalText.gameObject.SetActive(false);
        _journalPanel.SetActive(true);

        _journalAnimator.Play(
            _openingStateName,
            0,
            0f
        );

        _journalAnimator.Update(0f);

        _journalCoroutine =
            StartCoroutine(WaitForOpening());
    }

    private IEnumerator WaitForOpening()
    {
        yield return new WaitForSecondsRealtime(
            _openingClip.length
        );

        _journalTextCanvasGroup.alpha = 0f;
        _journalText.gameObject.SetActive(true);

        yield return StartCoroutine(FadeJournalText(0f, 1f));

        _journalAnimating = false;
        _journalCoroutine = null;
    }

    private void CloseJournal()
    {
        if (!_journalOpen || _journalAnimating)
        {
            return;
        }

        _journalOpen = false;
        _journalAnimating = true;

        if (_journalCoroutine != null)
        {
            StopCoroutine(_journalCoroutine);
        }

        _journalCoroutine = StartCoroutine(CloseJournalSequence());
    }

    private IEnumerator WaitForClosing()
    {
        yield return new WaitForSecondsRealtime(
            _closingClip.length
        );

        _journalPanel.SetActive(false);

        _journalAnimating = false;
        _journalCoroutine = null;

        RestorePlayerMovement();
    }

    private void RestorePlayerMovement()
    {
        if (_playerMovement != null)
        {
            _playerMovement.enabled =
                _wasMovementEnabled;

            _playerMovement = null;
        }
    }

    private void UpdateJournalText()
    {
        StringBuilder text = new StringBuilder();

        if (GameState.HasFinishedMorningIntro)
        {
            AddQuest(
                text,
                "Check the mailbox",
                GameState.HasReadLetter
            );
        }

        if (GameState.HasReadLetter)
        {
            AddQuest(
                text,
                "Check the recipe book",
                GameState.HasCheckedRecipeBook
            );
        }

        if (GameState.HasCheckedRecipeBook)
        {
            AddQuest(
                text,
                "Pick up the lantern",
                GameState.HasLantern
            );
        }

        bool isForestLevel =
            SceneManager.GetActiveScene().name.StartsWith("Level");

        bool showIngredients =
            GameState.HasLantern ||
            GameState.HasFirstIngredient ||
            GameState.GhostMushroomCount > 0 ||
            GameState.HasSecondIngredient ||
            GameState.HasThirdIngredient ||
            isForestLevel;

        if (showIngredients)
        {
            AddQuest(
                text,
                "Find Lunar Leaf",
                GameState.HasFirstIngredient
            );

            AddQuest(
                text,
                "Collect Ghost Mushrooms (" + GameState.GhostMushroomCount + "/3)",
                GameState.HasSecondIngredient
            );

            AddQuest(
                text,
                "Find Anima",
                GameState.HasThirdIngredient
            );
        }

        if (GameState.IngredientCount == 3)
        {
            text.AppendLine();

            AddQuest(
                text,
                "Brew the potion",
                false
            );
        }

        if (text.Length == 0)
        {
            text.AppendLine("No active quests yet.");
        }

        _journalText.text = text.ToString();
    }

    private void AddQuest(
        StringBuilder text,
        string description,
        bool completed)
    {
        if (completed)
        {
            text.AppendLine(
                "<color=#967F70>[x] <s>" +
                description +
                "</s></color>"
            );
        }
        else
        {
            text.AppendLine(
                "[ ] " + description
            );
        }
    }


    private IEnumerator CloseJournalSequence()
    {
        yield return StartCoroutine(FadeJournalText(1f, 0f));

        _journalText.gameObject.SetActive(false);

        _journalAnimator.Play(
            _closingStateName,
            0,
            0f
        );

        _journalAnimator.Update(0f);

        yield return new WaitForSecondsRealtime(
            _closingClip.length
        );

        _journalPanel.SetActive(false);

        _journalAnimating = false;
        _journalCoroutine = null;

        RestorePlayerMovement();
    }

    private IEnumerator FadeJournalText(float startAlpha, float endAlpha)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(_textFadeDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            _journalTextCanvasGroup.alpha =
                Mathf.Lerp(startAlpha, endAlpha, t);

            yield return null;
        }

        _journalTextCanvasGroup.alpha = endAlpha;
    }
}
