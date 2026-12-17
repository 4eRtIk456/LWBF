using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class RecipeBookInteraction : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private GameObject _interactionPrompt;

    [Header("Book UI")]
    [SerializeField] private RecipeBookUI _recipeBookUI;

    [Header("Dialogue")]
    [TextArea(2, 4)]
    [SerializeField] private string _beforeLetterMessage =
        "Nothing to look up just yet.";

    [TextArea(2, 4)]
    [SerializeField] private string _afterLetterMessage =
        "A potion to bring back what was lost... Let's see...";

    private PlayerInput _nearbyPlayer;
    private InputAction _interactAction;
    private bool _isBusy;

    private void Start()
    {
        SetPromptVisible(false);
    }

    private void Update()
    {
        if (_nearbyPlayer == null ||
            _interactAction == null ||
            _isBusy)
        {
            return;
        }

        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            return;
        }

        if (dialogue.IsOpen)
        {
            SetPromptVisible(false);
            return;
        }

        SetPromptVisible(true);

        if (_interactAction.WasPressedThisFrame())
        {
            StartCoroutine(ReadRecipeBook());
        }
    }

    private IEnumerator ReadRecipeBook()
    {
        _isBusy = true;
        SetPromptVisible(false);

        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            _isBusy = false;
            yield break;
        }

        bool hasReadLetter = GameState.HasReadLetter;

        dialogue.ShowDialogue(
            "Phoebe",
            hasReadLetter ? _afterLetterMessage : _beforeLetterMessage,
            hasReadLetter ? PhoebeExpression.Serious : PhoebeExpression.Neutral
        );

        yield return new WaitUntil(() => !dialogue.IsOpen);

        if (!hasReadLetter)
        {
            _isBusy = false;
            RefreshPrompt();
            yield break;
        }

        if (_recipeBookUI == null)
        {
            Debug.LogError("RecipeBookInteraction: RecipeBookUI is not assigned.", this);
            _isBusy = false;
            RefreshPrompt();
            yield break;
        }

        PhoebeMovement movement = _nearbyPlayer != null
            ? _nearbyPlayer.GetComponent<PhoebeMovement>()
            : null;

        bool wasMovementLocked = movement != null && movement.IsMovementLocked;

        if (movement != null)
        {
            movement.SetMovementLocked(true);
        }

        bool bookClosed = false;
        bool hasViewedThirdPage = false;

        bool opened = _recipeBookUI.Open(viewedThirdPage =>
        {
            hasViewedThirdPage = viewedThirdPage;
            bookClosed = true;
        });

        if (!opened)
        {
            if (movement != null)
            {
                movement.SetMovementLocked(wasMovementLocked);
            }

            _isBusy = false;
            RefreshPrompt();
            yield break;
        }

        yield return new WaitUntil(() => bookClosed);

        if (hasViewedThirdPage && !GameState.HasCheckedRecipeBook)
        {
            yield return ShowPhoebeLine(
                "Hm... okay, that doesn't seem too hard.",
                PhoebeExpression.Serious
            );

            yield return ShowPhoebeLine(
                "But Anima is probably deep in the forest...",
                PhoebeExpression.Worried
            );

            yield return ShowPhoebeLine(
                "I should be careful.",
                PhoebeExpression.Serious
            );

            yield return ShowPhoebeLine(
                "I'll probably be out until evening. I should take my lantern.",
                PhoebeExpression.Serious
            );

            GameState.CheckRecipeBook();
        }

        if (movement != null)
        {
            movement.SetMovementLocked(wasMovementLocked);
        }

        _isBusy = false;
        RefreshPrompt();
    }

    private IEnumerator ShowPhoebeLine(string message, PhoebeExpression expression)
    {
        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            yield break;
        }

        dialogue.ShowDialogue("Phoebe", message, expression);
        yield return new WaitUntil(() => !dialogue.IsOpen);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPlayer(other);
    }

    private void CheckPlayer(Collider2D other)
    {
        PlayerInput player = other.GetComponentInParent<PlayerInput>();

        if (player == null)
        {
            return;
        }

        _nearbyPlayer = player;
        _interactAction = player.actions.FindAction("Interact");
        RefreshPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerInput player = other.GetComponentInParent<PlayerInput>();

        if (player == null || player != _nearbyPlayer)
        {
            return;
        }

        _nearbyPlayer = null;
        _interactAction = null;
        SetPromptVisible(false);
    }

    private void RefreshPrompt()
    {
        bool dialogueOpen = DialogueManager.Instance != null &&
            DialogueManager.Instance.IsOpen;

        SetPromptVisible(
            _nearbyPlayer != null &&
            !_isBusy &&
            !dialogueOpen
        );
    }

    private void SetPromptVisible(bool visible)
    {
        if (_interactionPrompt != null &&
            _interactionPrompt.activeSelf != visible)
        {
            _interactionPrompt.SetActive(visible);
        }
    }
}
