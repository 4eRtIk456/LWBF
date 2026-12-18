using System.Collections;
using UnityEngine;

public class Zone31Encounter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IvyZone31 _ivy;
    [SerializeField] private Zone31Cutscene _cutscene;
    [SerializeField] private LanternEnergy _lanternEnergy;

    [Header("Audio")]
    [SerializeField] private Zone31AudioDirector _audioDirector;
    [SerializeField] private AudioSource _dangerAudio;

    [Header("Warning")]
    [SerializeField] private CanvasGroup _warningGroup;
    [SerializeField] private float _warningDuration = 2f;
    [SerializeField] private float _warningFadeDuration = 0.6f;
    [SerializeField] private float _ivySpawnDelay = 4f;

    [Header("Shards")]
    [SerializeField] private int _totalShards = 5;
    [SerializeField] private int[] _shardEnergy =
    {
        20, 20, 20, 20, 20
    };

    [Header("Ivy Damage")]
    [SerializeField] private float _ivyDamage = 10f;

    private int _collectedShards;
    private bool _isEncounterRunning;
    private bool _hasShownWarning;

    public int CollectedShards => _collectedShards;

    public bool CanCollectShard =>
        !_isEncounterRunning &&
        _collectedShards < _totalShards;

    private void Start()
    {
        _collectedShards = GameState.ShardCount;
        _hasShownWarning = _collectedShards > 0;
        if (_ivy != null)
            _ivy.gameObject.SetActive(false);

        if (_dangerAudio != null)
            _dangerAudio.Stop();

        if (_warningGroup != null)
        {
            _warningGroup.alpha = 0f;
            _warningGroup.gameObject.SetActive(false);
        }

        if (_lanternEnergy != null)
        {
            if (!CheckpointSaveManager.Restoring) _lanternEnergy.ApplySavedEnergy(0f);
        }
        else
        {
            Debug.LogError(
                "Zone31Encounter: LanternEnergy is not assigned.",
                this
            );
        }
    }

    public bool TryCollectShard(string shardId)
    {
        if (!CanCollectShard || GameState.HasShard(shardId))
            return false;

        _isEncounterRunning = true;
        _collectedShards++;
        GameState.CollectShard(shardId);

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

        _lanternEnergy.Recharge(_shardEnergy[index]);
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
            "Zone31Encounter: Applied Ivy damage: " + _ivyDamage,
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

        Vector3 lastKnownPosition = _ivy.GetPlayerPosition();

        StartChaseMusic();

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

        StopChaseMusic();

        _isEncounterRunning = false;
        CheckpointSaveManager.Instance?.RequestAutosave();
    }

    private void StartChaseMusic()
    {
        if (_audioDirector != null)
        {
            if (_dangerAudio != null)
                _dangerAudio.Stop();

            _audioDirector.PlayChaseMusic();
        }
        else if (_dangerAudio != null)
        {
            _dangerAudio.Play();
        }
    }

    private void StopChaseMusic()
    {
        if (_dangerAudio != null)
            _dangerAudio.Stop();

        if (_audioDirector != null)
            _audioDirector.PlayExplorationMusic();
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
