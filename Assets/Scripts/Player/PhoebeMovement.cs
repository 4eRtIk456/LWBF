using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInput))]
public class PhoebeMovement : MonoBehaviour
{
    [Header("Movement")]
    [FormerlySerializedAs("moveSpeed")]
    [SerializeField] private float _moveSpeed = 7f;

    [Header("Lantern")]
    [FormerlySerializedAs("takeOutClip")]
    [SerializeField] private AnimationClip _takeOutClip;

    [FormerlySerializedAs("takeInClip")]
    [SerializeField] private AnimationClip _takeInClip;

    [FormerlySerializedAs("lanternLight")]
    [SerializeField] private Light2D _lanternLight;

    [FormerlySerializedAs("maxLightIntensity")]
    [SerializeField] private float _maxLightIntensity = 0.8f;

    [FormerlySerializedAs("lightFadeDuration")]
    [SerializeField] private float _lightFadeDuration = 0.5f;

    private Rigidbody2D _rb;
    private PlayerInput _playerInput;
    private InputAction _moveAction;
    private InputAction _lanternAction;
    private Animator _animator;
    private LanternEnergy _lanternEnergy;

    private Vector2 _movement;
    private Vector2 _previousInput;
    private bool _preferHorizontal;

    private string _facingDirection = "Down";
    private string _currentAnimation = "";

    private bool _hasLantern;
    private bool _isLanternAnimating;
    private bool _movementLocked;

    public bool IsLanternEquipped => _hasLantern && !_isLanternAnimating;
    public bool IsMovementLocked => _movementLocked;
    public string FacingDirection => _facingDirection;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _playerInput = GetComponent<PlayerInput>();
        _animator = GetComponent<Animator>();
        _lanternEnergy = GetComponent<LanternEnergy>();

        _moveAction = _playerInput.actions.FindAction("Move");
        _lanternAction = _playerInput.actions.FindAction("Lantern");

        if (_moveAction == null || _lanternAction == null)
        {
            Debug.LogError("Move or Lantern action is missing!", this);
            enabled = false;
            return;
        }

        if (_lanternLight != null)
        {
            _lanternLight.intensity = 0f;
            _lanternLight.enabled = false;
        }
    }

    private void Update()
    {
        if (_lanternAction.WasPressedThisFrame() && !_movementLocked)
        {
            ToggleLantern();
        }

        if (_isLanternAnimating || _movementLocked)
        {
            _movement = Vector2.zero;
            _previousInput = Vector2.zero;
            UpdateAnimation();
            return;
        }

        Vector2 input = _moveAction.ReadValue<Vector2>();

        if (input.x != 0 && _previousInput.x == 0)
        {
            _preferHorizontal = true;
        }

        if (input.y != 0 && _previousInput.y == 0)
        {
            _preferHorizontal = false;
        }

        _movement = input;

        if (input.x != 0 && input.y != 0)
        {
            if (_preferHorizontal)
            {
                _movement.y = 0;
            }
            else
            {
                _movement.x = 0;
            }
        }

        _movement = Vector2.ClampMagnitude(_movement, 1f);
        _previousInput = input;

        UpdateAnimation();
    }

    private void FixedUpdate()
    {
        _rb.MovePosition(
            _rb.position + _movement * _moveSpeed * Time.fixedDeltaTime
        );
    }

    private void OnDisable()
    {
        _movement = Vector2.zero;
        _previousInput = Vector2.zero;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }

        if (!_isLanternAnimating)
        {
            UpdateAnimation();
        }
    }

    public void SetMovementLocked(bool isLocked)
    {
        _movementLocked = isLocked;
        _movement = Vector2.zero;
        _previousInput = Vector2.zero;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }

        UpdateAnimation();
    }

    public bool TryPutAwayLantern()
    {
        if (_isLanternAnimating)
        {
            return false;
        }

        if (!_hasLantern)
        {
            return true;
        }

        StartCoroutine(TakeInLantern());
        return true;
    }

    private void UpdateAnimation()
    {
        if (_animator == null)
        {
            return;
        }

        if (_movement.sqrMagnitude > 0.001f)
        {
            if (Mathf.Abs(_movement.x) > Mathf.Abs(_movement.y))
            {
                _facingDirection = _movement.x > 0 ? "Right" : "Left";
            }
            else
            {
                _facingDirection = _movement.y > 0 ? "Up" : "Down";
            }
        }

        string prefix = _hasLantern ? "Lantern_" : "";
        string state = _movement.sqrMagnitude > 0.001f
            ? "Walk_"
            : "Idle_";

        PlayAnimation(prefix + state + _facingDirection);
    }

    private void ToggleLantern()
    {
        if (!GameState.HasLantern || _isLanternAnimating)
        {
            return;
        }

        if (!_hasLantern)
        {
            if (_lanternEnergy != null &&
                _lanternEnergy.CurrentEnergy <= 0f)
            {
                return;
            }

            StartCoroutine(TakeOutLantern());
        }
        else
        {
            StartCoroutine(TakeInLantern());
        }
    }

    private IEnumerator TakeOutLantern()
    {
        _isLanternAnimating = true;
        _movement = Vector2.zero;
        _previousInput = Vector2.zero;

        PlayAnimation("TakeOut_Down");

        float duration = _takeOutClip != null
            ? _takeOutClip.length
            : 0.5f;

        float fadeDuration = Mathf.Min(
            Mathf.Max(_lightFadeDuration, 0f),
            duration
        );

        float waitTime = Mathf.Max(0f, duration - fadeDuration);

        if (waitTime > 0f)
        {
            yield return new WaitForSeconds(waitTime);
        }

        if (_lanternEnergy != null &&
            _lanternEnergy.CurrentEnergy <= 0f)
        {
            _hasLantern = false;
            _isLanternAnimating = false;
            _currentAnimation = "";
            UpdateAnimation();
            yield break;
        }

        if (_lanternLight != null)
        {
            _lanternLight.enabled = true;
        }

        yield return StartCoroutine(
            FadeLight(_maxLightIntensity, fadeDuration)
        );

        _hasLantern = true;
        _isLanternAnimating = false;
        _currentAnimation = "";

        UpdateAnimation();
    }

    private IEnumerator TakeInLantern()
    {
        _isLanternAnimating = true;
        _movement = Vector2.zero;
        _previousInput = Vector2.zero;

        PlayAnimation("TakeIn_Down");

        float duration = _takeInClip != null
            ? _takeInClip.length
            : 0.5f;

        float fadeDuration = Mathf.Min(
            Mathf.Max(_lightFadeDuration, 0f),
            duration
        );

        yield return StartCoroutine(
            FadeLight(0f, fadeDuration)
        );

        if (_lanternLight != null)
        {
            _lanternLight.enabled = false;
        }

        float remainingTime = Mathf.Max(
            0f,
            duration - fadeDuration
        );

        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(remainingTime);
        }

        _hasLantern = false;
        _isLanternAnimating = false;
        _currentAnimation = "";

        UpdateAnimation();
    }

    private IEnumerator FadeLight(float targetIntensity, float duration)
    {
        if (_lanternLight == null)
        {
            if (duration > 0f)
            {
                yield return new WaitForSeconds(duration);
            }

            yield break;
        }

        float startIntensity = _lanternLight.intensity;

        if (duration <= 0f)
        {
            _lanternLight.intensity = GetAllowedIntensity(targetIntensity);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            float intensity = Mathf.Lerp(
                startIntensity,
                targetIntensity,
                t
            );

            _lanternLight.intensity = GetAllowedIntensity(intensity);

            yield return null;
        }

        _lanternLight.intensity = GetAllowedIntensity(targetIntensity);
    }

    private float GetAllowedIntensity(float intensity)
    {
        if (_lanternEnergy == null)
        {
            return intensity;
        }

        return Mathf.Min(
            intensity,
            _maxLightIntensity * _lanternEnergy.NormalizedEnergy
        );
    }

    private void PlayAnimation(string animationName)
    {
        if (_animator == null)
        {
            return;
        }

        if (_currentAnimation == animationName)
        {
            return;
        }

        _animator.Play(animationName);
        _currentAnimation = animationName;
    }
}
