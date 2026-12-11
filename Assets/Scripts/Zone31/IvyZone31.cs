using System.Collections;
using UnityEngine;

public class IvyZone31 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _player;
    [SerializeField] private Transform _playerVisual;
    [SerializeField] private Zone31Hiding _hiding;
    [SerializeField] private Zone31Encounter _encounter;
    [SerializeField] private Camera _gameCamera;

    [Header("Spawning")]
    [SerializeField] private float _spawnOutsideDistance = 1.5f;

    [Header("Chase")]
    [SerializeField] private float _movementSpeed = 12f;
    [SerializeField] private float _detectionDistance = 3.5f;

    [Header("Attack")]
    [SerializeField] private float _attackPause = 0.4f;
    [SerializeField] private float _dashDuration = 0.15f;
    [SerializeField] private float _disappearDelay = 0.15f;

    [Header("Phoebe Jump")]
    [SerializeField] private float _jumpHeight = 0.25f;
    [SerializeField] private float _jumpDuration = 0.3f;

    [Header("Searching")]
    [SerializeField] private float _searchDuration = 3f;

    private string _currentAnimation;

    public Vector3 GetPlayerPosition()
    {
        return _player != null
            ? _player.position
            : transform.position;
    }

    public IEnumerator PlayEncounter(Vector3 lastKnownPosition)
    {
        if (_player == null || _hiding == null)
        {
            Debug.LogError(
                "IvyZone31: Player or Hiding is not assigned.",
                this
            );

            yield break;
        }

        SpawnOutsideCamera();

        _currentAnimation = "";

        lastKnownPosition.z = transform.position.z;

        while (true)
        {
            if (_hiding.IsHiding)
            {
                yield return StartCoroutine(
                    Search(lastKnownPosition)
                );

                yield break;
            }

            lastKnownPosition = _player.position;
            lastKnownPosition.z = transform.position.z;

            float distance = Vector2.Distance(
                transform.position,
                _player.position
            );

            if (distance <= _detectionDistance)
            {
                bool attackSucceeded = false;

                yield return StartCoroutine(
                    Attack(result => attackSucceeded = result)
                );

                if (attackSucceeded)
                    yield break;

                continue;
            }

            MoveTowards(
                _player.position,
                _movementSpeed,
                _detectionDistance
            );

            yield return null;
        }
    }

    private void SpawnOutsideCamera()
    {
        Camera cameraToUse = _gameCamera != null
            ? _gameCamera
            : Camera.main;

        if (cameraToUse == null)
        {
            transform.position = _player.position +
                new Vector3(8f, 0f, 0f);

            return;
        }

        Vector3 cameraPosition = cameraToUse.transform.position;
        float currentZ = transform.position.z;

        if (cameraToUse.orthographic)
        {
            float halfHeight = cameraToUse.orthographicSize;
            float halfWidth = halfHeight * cameraToUse.aspect;

            float offset = Mathf.Max(
                0.1f,
                _spawnOutsideDistance
            );

            float horizontalVariation = Mathf.Min(
                3f,
                halfWidth * 0.4f
            );

            float verticalVariation = Mathf.Min(
                3f,
                halfHeight * 0.4f
            );

            int side = Random.Range(0, 4);

            float x = _player.position.x;
            float y = _player.position.y;

            switch (side)
            {
                case 0:
                    x = cameraPosition.x - halfWidth - offset;
                    y = Mathf.Clamp(
                        _player.position.y +
                        Random.Range(-verticalVariation, verticalVariation),
                        cameraPosition.y - halfHeight,
                        cameraPosition.y + halfHeight
                    );
                    break;

                case 1:
                    x = cameraPosition.x + halfWidth + offset;
                    y = Mathf.Clamp(
                        _player.position.y +
                        Random.Range(-verticalVariation, verticalVariation),
                        cameraPosition.y - halfHeight,
                        cameraPosition.y + halfHeight
                    );
                    break;

                case 2:
                    x = Mathf.Clamp(
                        _player.position.x +
                        Random.Range(-horizontalVariation, horizontalVariation),
                        cameraPosition.x - halfWidth,
                        cameraPosition.x + halfWidth
                    );
                    y = cameraPosition.y + halfHeight + offset;
                    break;

                default:
                    x = Mathf.Clamp(
                        _player.position.x +
                        Random.Range(-horizontalVariation, horizontalVariation),
                        cameraPosition.x - halfWidth,
                        cameraPosition.x + halfWidth
                    );
                    y = cameraPosition.y - halfHeight - offset;
                    break;
            }

            transform.position = new Vector3(
                x,
                y,
                currentZ
            );
        }
        else
        {
            int side = Random.Range(0, 4);

            float x = 0.5f;
            float y = 0.5f;

            switch (side)
            {
                case 0:
                    x = -0.1f;
                    break;

                case 1:
                    x = 1.1f;
                    break;

                case 2:
                    y = 1.1f;
                    break;

                default:
                    y = -0.1f;
                    break;
            }

            float depth = Mathf.Max(
                cameraToUse.nearClipPlane + 1f,
                Mathf.Abs(
                    _player.position.z -
                    cameraPosition.z
                )
            );

            Vector3 position = cameraToUse.ViewportToWorldPoint(
                new Vector3(x, y, depth)
            );

            position.z = currentZ;
            transform.position = position;
        }
    }

    private IEnumerator Attack(System.Action<bool> onFinished)
    {
        UpdateDirection(
            _player.position - transform.position
        );

        float elapsed = 0f;

        while (elapsed < _attackPause)
        {
            if (_hiding.IsHiding)
            {
                onFinished(false);
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Vector3 startPosition = transform.position;

        float duration = Mathf.Max(
            0.01f,
            _dashDuration
        );

        elapsed = 0f;

        while (elapsed < duration)
        {
            if (_hiding.IsHiding)
            {
                onFinished(false);
                yield break;
            }

            Vector3 targetPosition = _player.position;
            targetPosition.z = startPosition.z;

            UpdateDirection(
                targetPosition - transform.position
            );

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            t = t * t * (3f - 2f * t);

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        if (_hiding.IsHiding)
        {
            onFinished(false);
            yield break;
        }

        Vector3 finalPosition = _player.position;
        finalPosition.z = transform.position.z;

        transform.position = finalPosition;

        if (_encounter != null)
        {
            _encounter.ApplyIvyDamage();
            Debug.Log("Ivy hit Phoebe. Lantern energy -2.", this);
        }
        else
        {
            Debug.LogError(
                "IvyZone31: Encounter is not assigned. No damage applied.",
                this
            );
        }

        if (_playerVisual != null && _playerVisual != _player)
        {
            yield return StartCoroutine(JumpPhoebe());
        }

        yield return new WaitForSeconds(
            Mathf.Max(0f, _disappearDelay)
        );

        onFinished(true);
    }

    private IEnumerator JumpPhoebe()
    {
        Vector3 initialPosition = _playerVisual.localPosition;

        float duration = Mathf.Max(
            0.01f,
            _jumpDuration
        );

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float height = Mathf.Sin(
                t * Mathf.PI
            ) * _jumpHeight;

            _playerVisual.localPosition =
                initialPosition + Vector3.up * height;

            yield return null;
        }

        _playerVisual.localPosition = initialPosition;
    }


    
    

    private IEnumerator Search(Vector3 lastKnownPosition)
    {
        Camera cameraToUse = _gameCamera != null
            ? _gameCamera
            : Camera.main;

        Vector3 searchPosition = lastKnownPosition;
        searchPosition.z = transform.position.z;

        if (cameraToUse != null && _player != null)
        {
            Vector3 playerViewport =
                cameraToUse.WorldToViewportPoint(_player.position);

            Vector3 ivyViewport =
                cameraToUse.WorldToViewportPoint(transform.position);

            Vector2 direction = new Vector2(
                ivyViewport.x - playerViewport.x,
                ivyViewport.y - playerViewport.y
            );

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            direction.Normalize();

            Vector2 targetViewport = new Vector2(
                playerViewport.x,
                playerViewport.y
            ) + direction * 0.4f;

            targetViewport.x = Mathf.Clamp(
                targetViewport.x,
                0.12f,
                0.88f
            );

            targetViewport.y = Mathf.Clamp(
                targetViewport.y,
                0.12f,
                0.88f
            );

            float depth = Mathf.Abs(
                _player.position.z -
                cameraToUse.transform.position.z
            );

            searchPosition = cameraToUse.ViewportToWorldPoint(
                new Vector3(
                    targetViewport.x,
                    targetViewport.y,
                    depth
                )
            );

            searchPosition.z = transform.position.z;
        }

        float elapsed = 0f;
        float maxTravelDuration = 3f;

        while (elapsed < maxTravelDuration)
        {
            if (Vector2.Distance(
                transform.position,
                searchPosition
            ) <= 0.2f)
                break;

            UpdateDirection(
                searchPosition - transform.position
            );

            transform.position = Vector3.MoveTowards(
                transform.position,
                searchPosition,
                _movementSpeed * Time.deltaTime
            );

            elapsed += Time.deltaTime;
            yield return null;
        }

        PlayAnimation("IvyGhost_Searching");

        yield return new WaitForSeconds(
            Mathf.Max(0f, _searchDuration)
        );
    }

  



    private void MoveTowards(
        Vector3 target,
        float speed,
        float stoppingDistance)
    {
        target.z = transform.position.z;

        Vector3 direction = target - transform.position;
        float distance = direction.magnitude;

        if (distance <= stoppingDistance)
            return;

        UpdateDirection(direction);

        float step = Mathf.Min(
            speed * Time.deltaTime,
            distance - stoppingDistance
        );

        transform.position += direction.normalized * step;
    }

    private void UpdateDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            PlayAnimation(
                direction.x > 0f
                    ? "IvyGhost_Floating_Right"
                    : "IvyGhost_Floating_Left"
            );
        }
        else
        {
            PlayAnimation(
                direction.y > 0f
                    ? "IvyGhost_Floating_Up"
                    : "IvyGhost_Floating_Down"
            );
        }
    }

    private void PlayAnimation(string animationName)
    {
        if (_animator == null)
            return;

        if (_currentAnimation == animationName)
            return;

        _currentAnimation = animationName;

        _animator.Play(animationName, 0, 0f);
    }
}
