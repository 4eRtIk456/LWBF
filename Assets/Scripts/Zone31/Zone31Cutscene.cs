using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class Zone31Cutscene : MonoBehaviour
{
    [Serializable]
    public class Memory
    {
        [TextArea(2, 6)]
        public string[] Lines;
    }

    [Header("References")]
    [SerializeField] private GameObject _cutscenePanel;
    [SerializeField] private TMP_Text _dialogueText;
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private LanternAim _lanternAim;
    [SerializeField] private Rigidbody2D _playerBody;

    [Header("Memories")]
    [SerializeField] private Memory[] _memories;

    private bool _continuePressed;
    private bool _isPlaying;

    private void Awake()
    {
        _cutscenePanel.SetActive(false);
    }

    public IEnumerator PlayCutscene(int index)
    {
        if (_isPlaying)
            yield break;

        if (index < 0 || index >= _memories.Length)
            yield break;

        _isPlaying = true;

        bool movementWasEnabled = _phoebeMovement.enabled;

        bool aimWasEnabled = _lanternAim != null &&
                             _lanternAim.enabled;

        _phoebeMovement.enabled = false;

        if (_lanternAim != null)
            _lanternAim.enabled = false;

        if (_playerBody != null)
            _playerBody.linearVelocity = Vector2.zero;

        _cutscenePanel.SetActive(true);

        foreach (string line in _memories[index].Lines)
        {
            _continuePressed = false;

            _dialogueText.text = line;

            yield return new WaitUntil(() => _continuePressed);
        }

        _cutscenePanel.SetActive(false);

        _phoebeMovement.enabled = movementWasEnabled;

        if (_lanternAim != null)
            _lanternAim.enabled = aimWasEnabled;

        _isPlaying = false;
    }

    public void ContinueDialogue()
    {
        if (_isPlaying)
            _continuePressed = true;
    }
}