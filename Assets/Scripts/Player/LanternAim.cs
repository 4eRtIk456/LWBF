using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class LanternAim : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private LanternEnergy _energy;
    [SerializeField] private SpriteRenderer _normalRenderer;
    [SerializeField] private SpriteRenderer _aimRenderer;

    [Header("Lights")]
    [SerializeField] private Light2D _normalLight;
    [SerializeField] private Light2D _focusedLight;
    [SerializeField] private Camera _gameCamera;

    [Header("Lantern Origins")]
    [SerializeField] private Transform _frontOrigin;
    [SerializeField] private Transform _backOrigin;
    [SerializeField] private Transform _leftOrigin;
    [SerializeField] private Transform _rightOrigin;

    [Header("Frames")]
    [SerializeField] private Sprite[] _frontFrames;
    [SerializeField] private Sprite[] _backFrames;
    [SerializeField] private Sprite[] _leftFrames;
    [SerializeField] private Sprite[] _rightFrames;

    [Header("Settings")]
    [SerializeField] private float _frameDuration = 0.15f;
    [SerializeField] private float _lightAngleOffset = -90f;

    private bool _isAiming;
    private bool _startedOverUi;
    private bool _mustReleaseAfterEmpty;
    private bool _normalRendererWasEnabled;
    private bool _normalLightWasEnabled;

    private float _animationTime;
    private Sprite[] _currentFrames;
    private Transform _currentOrigin;
    private Vector2 _aimDirection;

    public bool IsAiming => _isAiming;
    public Vector2 AimDirection => _aimDirection;
    public Light2D FocusedLight => _focusedLight;
    public Transform CurrentOrigin => _currentOrigin;

    private void Awake()
    {
        if (_phoebeMovement == null)
        {
            _phoebeMovement = GetComponent<PhoebeMovement>();
        }

        if (_energy == null)
        {
            _energy = GetComponent<LanternEnergy>();
        }

        if (_gameCamera == null)
        {
            _gameCamera = Camera.main;
        }

        if (_aimRenderer != null)
        {
            _aimRenderer.enabled = false;
        }

        if (_focusedLight != null)
        {
            _focusedLight.enabled = false;
        }
    }

    private void Update()
    {
        if (Mouse.current == null || _gameCamera == null || _phoebeMovement == null)
        {
            StopAiming();
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            _startedOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        if (!Mouse.current.leftButton.isPressed)
        {
            _startedOverUi = false;
            _mustReleaseAfterEmpty = false;
        }

        if (Mouse.current.leftButton.isPressed && _energy != null && !_energy.CanFocus)
        {
            _mustReleaseAfterEmpty = true;
        }

        bool canAim = Mouse.current.leftButton.isPressed &&
                      !_startedOverUi &&
                      _phoebeMovement.isActiveAndEnabled &&
                      _phoebeMovement.IsLanternEquipped &&
                      !_mustReleaseAfterEmpty &&
                      (_energy == null || _energy.CanFocus) &&
                      Time.timeScale > 0f;

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen)
        {
            canAim = false;
        }

        if (!canAim)
        {
            StopAiming();
            return;
        }

        if (!_isAiming)
        {
            StartAiming();
        }

        if (!_isAiming)
        {
            return;
        }

        UpdateDirection();
        UpdateAnimation();
        UpdateLight();
    }

    private void LateUpdate()
    {
        if (!_isAiming || _normalRenderer == null || _aimRenderer == null)
            return;

        _aimRenderer.sortingLayerID = _normalRenderer.sortingLayerID;
        _aimRenderer.sortingOrder = _normalRenderer.sortingOrder;
    }

    private void StartAiming()
    {
        if (_normalRenderer == null || _aimRenderer == null || _focusedLight == null)
            return;

        _isAiming = true;
        _animationTime = 0f;

        _normalRendererWasEnabled = _normalRenderer.enabled;
        _normalLightWasEnabled = _normalLight != null && _normalLight.enabled;

        _aimRenderer.sharedMaterial = _normalRenderer.sharedMaterial;
        _aimRenderer.color = _normalRenderer.color;
        _aimRenderer.flipX = _normalRenderer.flipX;
        _aimRenderer.flipY = _normalRenderer.flipY;

        _normalRenderer.enabled = false;
        _aimRenderer.enabled = true;

        if (_normalLight != null)
        {
            _normalLight.enabled = false;
        }

        _focusedLight.enabled = true;
        _phoebeMovement.SetMovementLocked(true);
    }

    private void StopAiming()
    {
        if (!_isAiming)
            return;

        _isAiming = false;
        _animationTime = 0f;
        _aimDirection = Vector2.zero;
        _currentFrames = null;
        _currentOrigin = null;

        if (_aimRenderer != null)
        {
            _aimRenderer.enabled = false;
        }

        if (_normalRenderer != null)
        {
            _normalRenderer.enabled = _normalRendererWasEnabled;
        }

        if (_focusedLight != null)
        {
            _focusedLight.enabled = false;
        }

        if (_normalLight != null)
        {
            _normalLight.enabled = _normalLightWasEnabled && _phoebeMovement.IsLanternEquipped;
        }

        if (_phoebeMovement != null)
        {
            _phoebeMovement.SetMovementLocked(false);
        }
    }

    private void UpdateDirection()
    {
        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        float depth = Mathf.Abs(_gameCamera.transform.position.z - transform.position.z);
        Vector3 mouseWorld = _gameCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, depth));

        Vector2 direction = (Vector2)(mouseWorld - transform.position);

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        if (Mathf.Abs(direction.y) > Mathf.Abs(direction.x))
        {
            if (direction.y > 0f)
            {
                _currentFrames = ResolveFrames(_backFrames);
                _currentOrigin = ResolveOrigin(_backOrigin);
            }
            else
            {
                _currentFrames = ResolveFrames(_frontFrames);
                _currentOrigin = ResolveOrigin(_frontOrigin);
            }
        }
        else
        {
            if (direction.x < 0f)
            {
                _currentFrames = ResolveFrames(_leftFrames);
                _currentOrigin = ResolveOrigin(_leftOrigin);
            }
            else
            {
                _currentFrames = ResolveFrames(_rightFrames);
                _currentOrigin = ResolveOrigin(_rightOrigin);
            }
        }
    }

    private void UpdateAnimation()
    {
        if (_aimRenderer == null || _currentFrames == null || _currentFrames.Length == 0)
            return;

        int frameIndex = Mathf.Clamp(
            Mathf.FloorToInt(_animationTime / Mathf.Max(_frameDuration, 0.01f)),
            0,
            _currentFrames.Length - 1
        );

        Sprite frame = _currentFrames[frameIndex];

        if (frame != null)
        {
            _aimRenderer.sprite = frame;
        }

        _animationTime += Time.deltaTime;
    }

    private void UpdateLight()
    {
        if (_focusedLight == null || _currentOrigin == null)
            return;

        Vector3 originPosition = _currentOrigin.position;

        _focusedLight.transform.position = new Vector3(
            originPosition.x,
            originPosition.y,
            _focusedLight.transform.position.z
        );

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        float depth = Mathf.Abs(_gameCamera.transform.position.z - originPosition.z);
        Vector3 mouseWorld = _gameCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, depth));

        Vector2 direction = (Vector2)(mouseWorld - originPosition);

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        _aimDirection = direction.normalized;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        _focusedLight.transform.rotation = Quaternion.Euler(0f, 0f, angle + _lightAngleOffset);
    }

    private Sprite[] ResolveFrames(Sprite[] frames)
    {
        if (frames != null && frames.Length > 0)
            return frames;

        if (_frontFrames != null && _frontFrames.Length > 0)
            return _frontFrames;

        if (_rightFrames != null && _rightFrames.Length > 0)
            return _rightFrames;

        if (_leftFrames != null && _leftFrames.Length > 0)
            return _leftFrames;

        if (_backFrames != null && _backFrames.Length > 0)
            return _backFrames;

        return null;
    }

    private Transform ResolveOrigin(Transform origin)
    {
        if (origin != null)
            return origin;

        if (_frontOrigin != null)
            return _frontOrigin;

        if (_rightOrigin != null)
            return _rightOrigin;

        if (_leftOrigin != null)
            return _leftOrigin;

        if (_backOrigin != null)
            return _backOrigin;

        return transform;
    }

    private void OnDisable()
    {
        StopAiming();
    }
}