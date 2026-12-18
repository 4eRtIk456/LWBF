
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class InteriorExit : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private GameObject _interactionPrompt;

    [Header("Destination")]
    [SerializeField] private string _destinationScene = "OutsideScene";

    private PlayerInput _playerInput;
    private InputAction _interactAction;
    private bool _playerNearby;

    private void Awake()
    {
        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!_playerNearby || _interactAction == null)
            return;

        if (!_interactAction.WasPressedThisFrame())
            return;

        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("DialogueManager not found!");
            return;
        }

        if (DialogueManager.Instance.IsOpen)
            return;

        DialogueManager.Instance.ShowChoice(
            "Phoebe",
            "Leave the house?",
            LeaveHouse
        );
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
        PlayerInput player =
            other.GetComponentInParent<PlayerInput>();

        if (player == null)
            return;

        _playerInput = player;
        _interactAction =
            player.actions.FindAction("Interact");

        _playerNearby = true;

        if (_interactionPrompt != null &&
            (DialogueManager.Instance == null ||
             !DialogueManager.Instance.IsOpen))
        {
            _interactionPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerInput player =
            other.GetComponentInParent<PlayerInput>();

        if (player == null || player != _playerInput)
            return;

        _playerNearby = false;
        _playerInput = null;
        _interactAction = null;

        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(false);
    }

    private bool _leaving;
    private void LeaveHouse()
    {
        if (_leaving) return;
        _leaving=true;
        StartCoroutine(LeaveWithFade());
    }

    private IEnumerator LeaveWithFade()
    {
        SfxManager.Instance?.PlayDoorExit();
        PhoebeMovement movement=_playerInput!=null?_playerInput.GetComponent<PhoebeMovement>():FindFirstObjectByType<PhoebeMovement>();
        if(movement!=null)movement.SetMovementLocked(true);
        Canvas canvas=LWBFUI.Canvas("House exit fade",170);
        UnityEngine.UI.Image fade=LWBFUI.Image("Fade",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,Color.clear);
        LWBFUI.Stretch(fade.rectTransform);fade.raycastTarget=true;
        yield return LWBFUI.Fade(fade,0,1,.65f);
        SceneManager.LoadScene(_destinationScene);
    }
}
