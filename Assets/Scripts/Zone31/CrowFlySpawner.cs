using System.Collections;
using UnityEngine;

public class CrowFlySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _crowPrefab;
    [SerializeField] private Camera _targetCamera;
    [SerializeField] private Zone31VNController _vnController;
    [SerializeField] private Zone31AudioDirector _audioDirector;

    [Header("Spawn Settings")]
    [SerializeField] private float _minSpawnDelay = 12f;
    [SerializeField] private float _maxSpawnDelay = 25f;
    [SerializeField, Range(0f, 1f)] private float _spawnChance = 0.8f;

    [Header("Flight Settings")]
    [SerializeField] private float _minSpeed = 2.5f;
    [SerializeField] private float _maxSpeed = 4f;
    [SerializeField] private float _screenMargin = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _minHeight = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _maxHeight = 0.85f;

    [Header("Cleanup")]
    [SerializeField] private float _maxUnseenDuration = 15f;

    private Coroutine _spawnRoutine;

    private void Start()
    {
        if (_targetCamera == null)
            _targetCamera = Camera.main;

        if (_crowPrefab != null && _targetCamera != null)
            _spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            float delay = Random.Range(
                _minSpawnDelay,
                Mathf.Max(_minSpawnDelay, _maxSpawnDelay)
            );

            yield return new WaitForSeconds(delay);

            if (_vnController != null && _vnController.IsPlaying)
                continue;

            if (Random.value > _spawnChance)
                continue;

            yield return StartCoroutine(FlyAcrossScreen());
        }
    }

    private IEnumerator FlyAcrossScreen()
    {
        bool fromLeft = Random.value > 0.5f;

        float halfWidth =
            _targetCamera.orthographicSize * _targetCamera.aspect;
        float halfHeight = _targetCamera.orthographicSize;
        float height = Random.Range(_minHeight, _maxHeight);

        float y = _targetCamera.transform.position.y +
            Mathf.Lerp(-halfHeight, halfHeight, height);

        float startX = _targetCamera.transform.position.x +
            (fromLeft ? -halfWidth - _screenMargin
                      : halfWidth + _screenMargin);

        Vector3 startPosition = new Vector3(startX, y, 0f);

        GameObject crow = Instantiate(
            _crowPrefab,
            startPosition,
            Quaternion.identity
        );

        SpriteRenderer spriteRenderer =
            crow.GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            spriteRenderer.flipX = fromLeft;

        float speed = Random.Range(_minSpeed, _maxSpeed);
        float direction = fromLeft ? 1f : -1f;

        bool wasVisible = false;
        float unseenTime = 0f;

        while (crow != null)
        {
            float delta = Time.deltaTime;

            crow.transform.position +=
                Vector3.right * direction * speed * delta;

            float cameraHalfWidth =
                _targetCamera.orthographicSize * _targetCamera.aspect;
            float cameraHalfHeight = _targetCamera.orthographicSize;
            Vector3 cameraPosition = _targetCamera.transform.position;

            float left = cameraPosition.x - cameraHalfWidth;
            float right = cameraPosition.x + cameraHalfWidth;
            float bottom = cameraPosition.y - cameraHalfHeight;
            float top = cameraPosition.y + cameraHalfHeight;

            Bounds bounds = spriteRenderer != null
                ? spriteRenderer.bounds
                : new Bounds(crow.transform.position, Vector3.zero);

            bool isVisible =
                bounds.max.x >= left &&
                bounds.min.x <= right &&
                bounds.max.y >= bottom &&
                bounds.min.y <= top;

            if (isVisible)
            {
                if (!wasVisible &&
                    _audioDirector != null &&
                    (_vnController == null || !_vnController.IsPlaying))
                {
                    _audioDirector.PlayCrow();
                }

                wasVisible = true;
                unseenTime = 0f;
            }
            else
            {
                unseenTime += delta;
            }

            bool completelyOutside =
                bounds.min.x > right + _screenMargin ||
                bounds.max.x < left - _screenMargin ||
                bounds.min.y > top + _screenMargin ||
                bounds.max.y < bottom - _screenMargin;

            if (wasVisible && completelyOutside)
                break;

            if (!wasVisible && unseenTime >= _maxUnseenDuration)
                break;

            yield return null;
        }

        if (crow != null)
            Destroy(crow);
    }

    private void OnDisable()
    {
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }
    }
}
