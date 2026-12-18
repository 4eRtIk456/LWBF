using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class CheckpointTrigger : MonoBehaviour
{
    [SerializeField] private Transform _savePoint;

    private void Reset()
    {
        Collider2D collider2D = GetComponent<Collider2D>();

        if (collider2D != null)
        {
            collider2D.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerInput player = other.GetComponentInParent<PlayerInput>();

        if (player == null || CheckpointSaveManager.Instance == null)
        {
            return;
        }

        Vector3 savePosition = _savePoint != null
            ? _savePoint.position
            : transform.position;

        CheckpointSaveManager.Instance.RequestAutosaveAt(savePosition);
    }
}