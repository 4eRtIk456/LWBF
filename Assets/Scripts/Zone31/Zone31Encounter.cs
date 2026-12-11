using System.Collections;
using UnityEngine;

public class Zone31Encounter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IvyZone31 _ivy;
    [SerializeField] private Zone31Cutscene _cutscene;
    [SerializeField] private LanternEnergy _lanternEnergy;

    [Header("Audio")]
    [SerializeField] private AudioSource _dangerAudio;

    [Header("Warning")]
    [SerializeField] private CanvasGroup _warningGroup;
    [SerializeField] private float _warningDuration = 2f;
    [SerializeField] private float _warningFadeDuration = 0.6f;
    [SerializeField] private float _ivySpawnDelay = 4f;

    [Header("Shards")]
    [SerializeField] private int _totalShards = 6;
    [SerializeField] private int[] _shardEnergy =
    {
        17, 17, 16, 17, 17, 16
    };

    [Header("Ivy Damage")]
    [SerializeField] private float _ivyDamage = 2f;

    private int _collectedShards;
    private bool _isEncounterRunning;
    private bool _hasShownWarning;

    public int CollectedShards => _collectedShards;

    public bool CanCollectShard =>
        !_isEncounterRunning &&
        _collectedShards < _totalShards;

    private void Start()
    {
        if (_ivy != null)
            _ivy.gameObject.SetActive(false);

        if (_warningGroup != null)
        {
            _warningGroup.alpha = 0f;
            _warningGroup.gameObject.SetActive(false);
        }

        if (_lanternEnergy != null)
        {
            _lanternEnergy.ApplySavedEnergy(0f);
        }
        else
        {
            Debug.LogError(
                "Zone31Encounter: LanternEnergy is not assigned.",
                this
            );
        }
    }

    public bool TryCollectShard()
    {
        if (!CanCollectShard)
            return false;

        _isEncounterRunning = true;
        _collectedShards++;

        RestoreShardEnergy();

        StartCoroutine(EncounterRoutine());

        return true;
    }

    private void RestoreShardEnergy()
    {
        if (_lanternEnergy == null)
            return;

        int index = _collectedShards - 1;

        if (_shardEnergy == null ||
            index < 0 ||
            index >= _shardEnergy.Length)
            return;

        _lanternEnergy.Recharge(
            _shardEnergy[index]
        );
    }

    public void ApplyIvyDamage()
    {
        if (_lanternEnergy == null)
        {
            Debug.LogError(
                "Zone31Encounter: Ivy cannot deal damage because LanternEnergy is missing.",
                this
            );

            return;
        }

        _lanternEnergy.ApplyDamage(_ivyDamage);

        Debug.Log(
            "Zone31Encounter: Applied Ivy damage: " +
            _ivyDamage,
            this
        );
    }

    private IEnumerator EncounterRoutine()
    {
        if (_cutscene != null)
        {
            yield return StartCoroutine(
                _cutscene.PlayCutscene(_collectedShards - 1)
            );
        }

        if (_collectedShards >= _totalShards)
        {
            _isEncounterRunning = false;
            yield break;
        }

        if (_ivy == null)
        {
            Debug.LogError(
                "Zone31Encounter: Ivy is not assigned.",
                this
            );

            _isEncounterRunning = false;
            yield break;
        }

        Vector3 lastKnownPosition =
            _ivy.GetPlayerPosition();

        if (_dangerAudio != null)
            _dangerAudio.Play();

        if (!_hasShownWarning)
        {
            _hasShownWarning = true;
            StartCoroutine(ShowWarning());
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, _ivySpawnDelay)
        );

        _ivy.gameObject.SetActive(true);

        yield return StartCoroutine(
            _ivy.PlayEncounter(lastKnownPosition)
        );

        _ivy.gameObject.SetActive(false);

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

        yield return new WaitForSeconds(
            Mathf.Max(0f, _warningDuration)
        );

        float duration = Mathf.Max(
            0.01f,
            _warningFadeDuration
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            _warningGroup.alpha =
                1f - Mathf.Clamp01(elapsed / duration);

            yield return null;
        }

        _warningGroup.alpha = 0f;
        _warningGroup.gameObject.SetActive(false);
    }
}
