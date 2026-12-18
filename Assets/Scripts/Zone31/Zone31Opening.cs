using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Zone31Opening : MonoBehaviour
{
    [Header("Fade")]
    [SerializeField] private CanvasGroup _fadeGroup;
    [SerializeField] private Image _fadeImage;
    [SerializeField] private float _blackHoldDuration = 0.35f;
    [SerializeField] private float _fadeDuration = 1.5f;

    [Header("Player")]
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private Rigidbody2D _playerBody;

    private void Awake()
    {
        if (_fadeImage != null)
        {
            _fadeImage.color = Color.black;
            _fadeImage.raycastTarget = false;
        }

        if (_fadeGroup != null)
        {
            _fadeGroup.alpha = 1f;
            _fadeGroup.interactable = false;
            _fadeGroup.blocksRaycasts = false;
        }
    }

    private IEnumerator Start()
    {
        bool movementWasEnabled =
            _phoebeMovement != null && _phoebeMovement.enabled;

        if (_phoebeMovement != null)
            _phoebeMovement.enabled = false;

        if (_playerBody != null)
            _playerBody.linearVelocity = Vector2.zero;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _blackHoldDuration));

        if (_fadeGroup != null)
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, _fadeDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _fadeGroup.alpha = 1f - t;
                yield return null;
            }

            _fadeGroup.alpha = 0f;
        }

        if (GameState.Zone31IntroSeen)
        {
            if (_phoebeMovement != null) _phoebeMovement.enabled = movementWasEnabled;
            yield break;
        }
        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            Debug.LogError(
                "Zone31Opening: DialogueManager is missing.",
                this);
        }
        else
        {
            dialogue.ShowDialogue(
                "Phoebe",
                "My lantern... Argh, I can't see anything.",
                PhoebeExpression.Serious);

            yield return new WaitUntil(() => !dialogue.IsOpen);

            dialogue.ShowDialogue(
                "Phoebe",
                "Wait what...Where am i?? What is this strange place..",
                PhoebeExpression.Worried);

            yield return new WaitUntil(() => !dialogue.IsOpen);

            dialogue.ShowDialogue(
                "Phoebe",
                "That ghost...It definetely won't leave me alone...",
                PhoebeExpression.Worried);

            yield return new WaitUntil(() => !dialogue.IsOpen);

            dialogue.ShowDialogue(
                "Phoebe",
                "I need to find shards to fix my lantern.",
                PhoebeExpression.Serious);

            yield return new WaitUntil(() => !dialogue.IsOpen);
        }

        if (_phoebeMovement != null)
            _phoebeMovement.enabled = movementWasEnabled;
        GameState.MarkZone31Intro();
        CheckpointSaveManager.Instance?.RequestAutosave();
    }
}
