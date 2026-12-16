using System.Collections;
using UnityEngine;

public class IvyZone31 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _player;
    [SerializeField] private Zone31Hiding _hiding;
    [SerializeField] private Zone31Encounter _encounter;
    [SerializeField] private Camera _gameCamera;

    [Header("Spawning")]
    [SerializeField] private float _spawnOutsideDistance = 1.5f;

    [Header("Chase")]
    [SerializeField] private float _movementSpeed = 12f;

    [Header("Attack")]
    [SerializeField] private float _disappearDelay = 0.15f;

    [Header("Capture Effect")]
    [SerializeField] private float _captureDistance = 1f;
    [SerializeField] private float _captureDuration = 1.15f;
    [SerializeField] private float _damageDelay = 0.25f;
    [SerializeField] private float _redFlashDuration = 1f;
    [SerializeField] private Color _hitColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private SpriteRenderer _phoebeSprite;

    [Header("Searching")]
    [SerializeField] private float _searchDuration = 3f;

    private string _currentAnimation;
    private PhoebeMovement _phoebeMovement;
    private LanternAim _lanternAim;
    private bool _captureActive;
    private bool _movementWasLocked;
    private bool _aimWasEnabled;
    private Color _normalColor;
    private float _animatorSpeedBeforeCapture;
    private bool _animatorWasPaused;
    private Collider2D[] _ivyColliders;
    private bool[] _originalColliderStates;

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

        _phoebeMovement = _player.GetComponent<PhoebeMovement>();
        _lanternAim = _player.GetComponent<LanternAim>();

        if (_phoebeSprite == null)
            _phoebeSprite = _player.GetComponentInChildren<SpriteRenderer>();

        DisableIvyColliders();
        SpawnOutsideCamera();

        _currentAnimation = "";

        lastKnownPosition.z = transform.position.z;

        while (true)
        {
            if (_hiding.IsHiding)
            {
                bool playerLeftHiding = false;

                yield return StartCoroutine(
                    Search(lastKnownPosition, result => playerLeftHiding = result)
                );

                if (playerLeftHiding)
                    continue;

                yield break;
            }

            lastKnownPosition = _player.position;
            lastKnownPosition.z = transform.position.z;

            float distance = Vector2.Distance(
                transform.position,
                _player.position
            );

            float catchDistance = Mathf.Max(0.1f, _captureDistance);

            if (distance <= catchDistance)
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
                catchDistance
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
        if (_hiding.IsHiding)
        {
            onFinished(false);
            yield break;
        }

        UpdateDirection(_player.position - transform.position);
        BeginCapture();

        yield return StartCoroutine(CapturePhoebe());
        yield return new WaitForSeconds(Mathf.Max(0f, _disappearDelay));

        onFinished(true);
    }

    private void BeginCapture()
    {
        _captureActive = true;

        if (_phoebeMovement != null)
        {
            _movementWasLocked = _phoebeMovement.IsMovementLocked;
            _phoebeMovement.SetMovementLocked(true);
        }

        if (_lanternAim != null)
        {
            _aimWasEnabled = _lanternAim.enabled;

            if (_aimWasEnabled)
                _lanternAim.enabled = false;
        }

        if (_phoebeSprite != null)
            _normalColor = _phoebeSprite.color;

        if (_animator != null)
        {
            _animatorSpeedBeforeCapture = _animator.speed;
            _animatorWasPaused = true;
            _animator.speed = 0f;
        }
    }

    private IEnumerator CapturePhoebe()
    {
        float damageTime = Mathf.Max(0f, _damageDelay);
        float flashDuration = Mathf.Max(0.01f, _redFlashDuration);
        float duration = Mathf.Max(
            Mathf.Max(0.1f, _captureDuration),
            damageTime + flashDuration
        );
        float elapsed = 0f;
        bool damageApplied = false;

        while (elapsed < duration)
        {
            if (!damageApplied && elapsed >= damageTime)
            {
                DealDamage();
                damageApplied = true;
            }

            if (_phoebeSprite != null && damageApplied)
            {
                float flashElapsed = elapsed - damageTime;
                float fadeStart = flashDuration * 0.7f;
                float strength = flashElapsed <= fadeStart
                    ? 1f
                    : 1f - Mathf.SmoothStep(
                        0f,
                        1f,
                        (flashElapsed - fadeStart) /
                        Mathf.Max(0.01f, flashDuration - fadeStart)
                    );

                Color flashColor = _hitColor;
                flashColor.a = _normalColor.a;

                _phoebeSprite.color = Color.Lerp(
                    _normalColor,
                    flashColor,
                    Mathf.Clamp01(strength)
                );
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!damageApplied)
            DealDamage();

        RestorePhoebe();
    }

    private void DealDamage()
    {
        if (_encounter != null)
            _encounter.ApplyIvyDamage();
        else
            Debug.LogError("IvyZone31: Encounter is not assigned.", this);
    }

    private void RestorePhoebe()
    {
        if (!_captureActive)
            return;

        if (_phoebeSprite != null)
            _phoebeSprite.color = _normalColor;

        if (_lanternAim != null && _aimWasEnabled)
            _lanternAim.enabled = true;

        if (_phoebeMovement != null && !_movementWasLocked)
            _phoebeMovement.SetMovementLocked(false);

        if (_animator != null && _animatorWasPaused)
            _animator.speed = _animatorSpeedBeforeCapture;

        _animatorWasPaused = false;
        _captureActive = false;
    }

    private void OnDisable()
    {
        RestorePhoebe();
        RestoreIvyColliders();
    }

    private void DisableIvyColliders()
    {
        _ivyColliders = GetComponentsInChildren<Collider2D>(true);
        _originalColliderStates = new bool[_ivyColliders.Length];

        for (int i = 0; i < _ivyColliders.Length; i++)
        {
            Collider2D collider = _ivyColliders[i];

            if (collider == null)
                continue;

            _originalColliderStates[i] = collider.enabled;
            collider.enabled = false;
        }
    }

    private void RestoreIvyColliders()
    {
        if (_ivyColliders == null || _originalColliderStates == null)
            return;

        for (int i = 0; i < _ivyColliders.Length; i++)
        {
            if (_ivyColliders[i] != null)
                _ivyColliders[i].enabled = _originalColliderStates[i];
        }

        _ivyColliders = null;
        _originalColliderStates = null;
    }

    private IEnumerator Search(
        Vector3 lastKnownPosition,
        System.Action<bool> onFinished)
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
            if (!_hiding.IsHiding)
            {
                onFinished(true);
                yield break;
            }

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

        float searchElapsed = 0f;
        float searchDuration = Mathf.Max(0f, _searchDuration);

        while (searchElapsed < searchDuration)
        {
            if (!_hiding.IsHiding)
            {
                onFinished(true);
                yield break;
            }

            searchElapsed += Time.deltaTime;
            yield return null;
        }

        onFinished(false);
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
