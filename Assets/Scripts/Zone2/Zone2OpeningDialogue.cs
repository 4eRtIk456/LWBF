using System.Collections;
using UnityEngine;

public class Zone2OpeningDialogue : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IvySpawnManager _ivySpawnManager;
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private GameObject _tutorialPanel;

    private bool _ivySpawnerWasEnabled;

    private void Awake()
    {
        if (_ivySpawnManager == null)
        {
            _ivySpawnManager = FindFirstObjectByType<IvySpawnManager>();
        }

        if (_ivySpawnManager != null)
        {
            _ivySpawnerWasEnabled = _ivySpawnManager.enabled;
            _ivySpawnManager.enabled = false;
        }
        else
        {
            Debug.LogWarning("Zone2OpeningDialogue: IvySpawnManager not found.", this);
        }
    }

    private IEnumerator Start()
    {
        if (GameState.Zone2IntroSeen)
        {
            if (_tutorialPanel != null) _tutorialPanel.SetActive(false);
            RestoreIvySpawner();
            yield break;
        }
        while (_tutorialPanel != null && _tutorialPanel.activeInHierarchy)
        {
            yield return null;
        }

        yield return null;

        DialogueManager dialogue = DialogueManager.Instance;

        if (dialogue == null)
        {
            Debug.LogError("Zone2OpeningDialogue: DialogueManager not found.", this);
            RestoreIvySpawner();
            yield break;
        }

        while (dialogue.IsOpen)
        {
            yield return null;
        }

        if (_phoebeMovement == null)
        {
            _phoebeMovement = FindFirstObjectByType<PhoebeMovement>();
        }

        bool movementWasEnabled =
            _phoebeMovement != null && _phoebeMovement.enabled;

        if (_phoebeMovement != null)
        {
            _phoebeMovement.enabled = false;

            Rigidbody2D body = _phoebeMovement.GetComponent<Rigidbody2D>();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        yield return ShowLine(
            dialogue,
            "Oh no... It's already getting so dark...",
            PhoebeExpression.Serious
        );

        yield return ShowLine(
            dialogue,
            "My lantern could run out of energy now...",
            PhoebeExpression.Worried
        );

        yield return ShowLine(
            dialogue,
            "I need to save its energy. Alright, time to look for mushrooms.",
            PhoebeExpression.Serious
        );

        if (_phoebeMovement != null)
        {
            _phoebeMovement.enabled = movementWasEnabled;
        }

        RestoreIvySpawner();

        GameState.MarkZone2Intro();
        CheckpointSaveManager.Instance?.RequestAutosave();
        Debug.Log("Zone2OpeningDialogue: Intro completed. Ivy spawning resumed.");
    }

    private IEnumerator ShowLine(
        DialogueManager dialogue,
        string message,
        PhoebeExpression expression)
    {
        dialogue.ShowDialogue("Phoebe", message, expression);

        yield return new WaitUntil(() => !dialogue.IsOpen);
    }

    private void RestoreIvySpawner()
    {
        if (_ivySpawnManager != null)
        {
            _ivySpawnManager.enabled = _ivySpawnerWasEnabled;
        }
    }
}
