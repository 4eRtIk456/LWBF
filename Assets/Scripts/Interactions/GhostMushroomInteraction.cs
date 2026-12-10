using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class GhostMushroomInteraction : MonoBehaviour
{
    [Header("Collectible")]
    [Range(0, 2)]
    [SerializeField] private int _mushroomId;
    [SerializeField] private GameObject _interactionPrompt;

    private PlayerInput _nearbyPlayer;
    private InputAction _interactAction;
    private bool _collected;

    private void Start()
    {
        SetPromptVisible(false);

        if (GameState.HasGhostMushroom(_mushroomId))
        {
            gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (_collected || _nearbyPlayer == null || _interactAction == null)
        {
            return;
        }

        DialogueManager dialogue = DialogueManager.Instance;
        bool dialogueOpen = dialogue != null && dialogue.IsOpen;

        SetPromptVisible(!dialogueOpen);

        if (!dialogueOpen && _interactAction.WasPressedThisFrame())
        {
            Collect(dialogue);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPlayer(other);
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

    private void CheckPlayer(Collider2D other)
    {
        if (_collected || GameState.HasGhostMushroom(_mushroomId))
        {
            return;
        }

        PlayerInput player = other.GetComponentInParent<PlayerInput>();

        if (player == null)
        {
            return;
        }

        _nearbyPlayer = player;
        _interactAction = player.actions.FindAction("Interact");
    }

    private void Collect(DialogueManager dialogue)
    {
        if (!GameState.CollectGhostMushroom(_mushroomId))
        {
            return;
        }

        _collected = true;
        SetPromptVisible(false);

        int count = GameState.GhostMushroomCount;
        string message = count == 3
            ? "Three Ghost Mushrooms. That's enough for the potion."
            : "A Ghost Mushroom... " + count + "/3 collected.";

        if (dialogue != null)
        {
            dialogue.ShowDialogue("Phoebe", message, PhoebeExpression.Serious);
        }

        gameObject.SetActive(false);
    }

    private void SetPromptVisible(bool visible)
    {
        if (_interactionPrompt != null && _interactionPrompt.activeSelf != visible)
        {
            _interactionPrompt.SetActive(visible);
        }
    }
}
