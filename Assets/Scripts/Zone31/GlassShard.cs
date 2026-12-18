using UnityEngine;
using UnityEngine.InputSystem;

public class GlassShard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Zone31Encounter _encounter;
    [SerializeField] private GameObject _interactionPrompt;

    private bool _playerNearby;
    private bool _isCollected;

    private void Awake()
    {
        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(false);
        if (GameState.HasShard(gameObject.name)) gameObject.SetActive(false);
    }

    private void Update()
    {
        if (_isCollected || !_playerNearby)
            return;

        if ((DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) || _encounter == null || !_encounter.CanCollectShard)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            CollectShard();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isCollected)
            return;

        if (other.GetComponentInParent<PhoebeMovement>() == null)
            return;

        _playerNearby = true;

        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PhoebeMovement>() == null)
            return;

        _playerNearby = false;

        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(false);
    }

    private void CollectShard()
    {
        if (_encounter == null)
            return;

        if (!_encounter.TryCollectShard(gameObject.name))
            return;

        _isCollected = true;
        _playerNearby = false;

        if (_interactionPrompt != null)
            _interactionPrompt.SetActive(false);

        gameObject.SetActive(false);
    }
}
