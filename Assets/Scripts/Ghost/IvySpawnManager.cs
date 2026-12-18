
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class IvySpawnManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private IvyForestEnemy _ivyPrefab;
    [SerializeField] private Transform _player;
    [SerializeField] private LanternAim _lanternAim;
    [SerializeField] private LanternEnergy _lanternEnergy;
    [SerializeField] private Transform[] _spawnPoints = new Transform[0];

    [Header("Spawn Settings")]
    [Min(0.1f)]
    [SerializeField] private float _minimumInterval = 10f;
    [Min(0.1f)]
    [SerializeField] private float _maximumInterval = 15f;
    [Min(0f)]
    [SerializeField] private float _minimumDistanceFromPlayer = 5f;
    [SerializeField] private bool _stopAfterThreeMushrooms = true;

    [Header("Spawn Sound")]
    [SerializeField] private AudioClip _spawnSound;
    [Range(0f, 1f)]
    [SerializeField] private float _spawnVolume = 0.65f;

    private IvyForestEnemy _activeIvy;
    private AudioSource _audioSource;
    private float _nextSpawnTime;
    private bool _hadActiveIvy;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
        _audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        if (_player == null)
        {
            PhoebeMovement phoebe = FindFirstObjectByType<PhoebeMovement>();

            if (phoebe != null)
            {
                _player = phoebe.transform;
            }
        }

        if (_player != null)
        {
            if (_lanternAim == null)
            {
                _lanternAim = _player.GetComponent<LanternAim>();
            }

            if (_lanternEnergy == null)
            {
                _lanternEnergy = _player.GetComponent<LanternEnergy>();
            }
        }

        ScheduleNext();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || _ivyPrefab == null || _player == null)
        {
            return;
        }

        if (_activeIvy != null)
        {
            _hadActiveIvy = true;
            return;
        }

        if (_hadActiveIvy)
        {
            _hadActiveIvy = false;
            ScheduleNext();
            return;
        }

        if (_stopAfterThreeMushrooms && GameState.HasSecondIngredient)
        {
            return;
        }

        if (Time.time < _nextSpawnTime)
        {
            return;
        }

        if (!TrySpawn())
        {
            _nextSpawnTime = Time.time + 1f;
        }
    }

    private bool TrySpawn()
    {
        Transform chosen = null;
        int eligible = 0;

        foreach (Transform point in _spawnPoints)
        {
            if (point == null ||
                Vector2.Distance(point.position, _player.position) < _minimumDistanceFromPlayer)
            {
                continue;
            }

            eligible++;

            if (Random.Range(0, eligible) == 0)
            {
                chosen = point;
            }
        }

        if (chosen == null)
        {
            return false;
        }

        _activeIvy = Instantiate(
            _ivyPrefab,
            chosen.position,
            Quaternion.identity
        );

        _activeIvy.Initialize(
            _player,
            _lanternAim,
            _lanternEnergy
        );

        PlaySpawnSound();

        _hadActiveIvy = true;
        return true;
    }

    public IvyForestEnemy CreateDefeatIvy(Vector3 position)
    {
        if(_ivyPrefab==null)return null;
        IvyForestEnemy ivy=Instantiate(_ivyPrefab,position,Quaternion.identity);
        ivy.enabled=false;
        return ivy;
    }

    private void PlaySpawnSound()
    {
        if (_spawnSound != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(_spawnSound, _spawnVolume);
        }
    }

    private void ScheduleNext()
    {
        float min = Mathf.Max(0.1f, _minimumInterval);
        float max = Mathf.Max(min, _maximumInterval);

        _nextSpawnTime = Time.time + Random.Range(min, max);
    }
}
