using System.Collections;
using UnityEngine;
using TMPro;


public class Zone31Encounter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IvyZone31 _ivy;
    [SerializeField] private Zone31Cutscene _cutscene;

    [Header("Audio")]
    [SerializeField] private AudioSource _dangerAudio;

    [Header("Warning")]
    [SerializeField] private CanvasGroup _warningGroup;
    [SerializeField] private float _warningDuration = 2f;

    private int _collectedShards;
    private bool _isEncounterRunning;
    private bool _hasShownWarning;

    public int CollectedShards => _collectedShards;

    private void Start()
    {
        _ivy.gameObject.SetActive(false);
        if (_warningGroup != null)
            _warningGroup.gameObject.SetActive(false);
    }

    public bool TryCollectShard()
    {
        if (_isEncounterRunning)
            return false;

        _isEncounterRunning = true;
        _collectedShards++;

        StartCoroutine(EncounterRoutine());

        return true;
    }

    private IEnumerator EncounterRoutine()
    {
        yield return _cutscene.PlayCutscene(_collectedShards - 1);

        if (_dangerAudio != null)
            _dangerAudio.Play();

        if (!_hasShownWarning)
        {
            _hasShownWarning = true;

            StartCoroutine(ShowWarning());
        }

        yield return _ivy.PlayEncounter();

        if (_dangerAudio != null)
            _dangerAudio.Stop();

        _isEncounterRunning = false;
    }

    private IEnumerator ShowWarning()
    {
        if (_warningGroup == null)
            yield break;

        _warningGroup.gameObject.SetActive(true);
        _warningGroup.alpha = 1f;

        yield return new WaitForSeconds(_warningDuration);

        float fadeDuration = 0.6f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _warningGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        _warningGroup.alpha = 0f;
        _warningGroup.gameObject.SetActive(false);
    }

}