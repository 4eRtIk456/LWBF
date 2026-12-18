using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class IvyForestEnemy : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform _player;
    [SerializeField] private LanternAim _lanternAim;
    [SerializeField] private LanternEnergy _lanternEnergy;

    [Header("Directional Sprites")]
    [SerializeField] private Sprite _front;
    [SerializeField] private Sprite _back;
    [SerializeField] private Sprite _left;
    [SerializeField] private Sprite _right;

    [Header("Movement And Attack")]
    [SerializeField] private float _moveSpeed = 2.2f;
    [SerializeField] private float _attackRadius = 0.9f;
    [Range(0f, 100f)]
    [SerializeField] private float _attackDamagePercent = 20f;
    [SerializeField] private float _floatHeight = 0.08f;
    [SerializeField] private float _floatSpeed = 2f;

    [Header("Focused Light")]
    [SerializeField] private float _beamRange = 7f;
    [SerializeField] private float _beamHalfAngle = 25f;
    [SerializeField] private float _secondsToDispel = 1.5f;
    [SerializeField] private float _exposureRecoveryPerSecond = 0.75f;
    [SerializeField] private LayerMask _beamObstacles;

    [Header("Dispel Sound Timing")]
    [SerializeField] private float _dispelSoundLeadTime = 1.25f;

    [Header("Appearance")]
    [SerializeField] private float _appearDuration = 0.35f;
    [SerializeField] private float _disappearDuration = 0.5f;

    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;
    private Vector3 _basePosition;
    private float _exposure;
    private float _age;
    private bool _isDisappearing;
    private bool _hasPlayedDispelSound;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _originalColor = _spriteRenderer.color;
        _basePosition = transform.position;
    }

    public void Initialize(Transform player, LanternAim aim, LanternEnergy energy)
    {
        _player = player;
        _lanternAim = aim;
        _lanternEnergy = energy;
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
    }

    private void Update()
    {
        if (_isDisappearing || _player == null || Time.timeScale <= 0f)
        {
            return;
        }

        _age += Time.deltaTime;

        Vector2 toPlayer = _player.position - _basePosition;
        float distance = toPlayer.magnitude;
        bool isLit = IsInsideFocusedBeam();

        if (isLit)
        {
            _exposure += Time.deltaTime;

            float soundExposureThreshold = Mathf.Max(
                0.05f,
                _secondsToDispel - Mathf.Max(0f, _dispelSoundLeadTime)
            );

            if (!_hasPlayedDispelSound && _exposure >= soundExposureThreshold)
            {
                _hasPlayedDispelSound = true;

                if (SfxManager.Instance != null)
                {
                    SfxManager.Instance.PlayIvyDispel();
                }
            }
        }
        else
        {
            _exposure = Mathf.Max(0f, _exposure - _exposureRecoveryPerSecond * Time.deltaTime);
        }

        if (_exposure >= _secondsToDispel)
        {
            StartCoroutine(Disappear());
            return;
        }

        UpdateFacing(toPlayer);

        if (!isLit)
        {
            if (distance <= _attackRadius)
            {
                if (_lanternEnergy != null)
                {
                    float damage = _lanternEnergy.MaximumEnergy * (_attackDamagePercent / 100f);
                    _lanternEnergy.ApplyDamage(damage);
                }

                StartCoroutine(Disappear());
                return;
            }

            _basePosition = Vector3.MoveTowards(
                _basePosition,
                _player.position,
                Mathf.Max(0f, _moveSpeed) * Time.deltaTime
            );
        }

        float exposureRatio = Mathf.Clamp01(_exposure / Mathf.Max(_secondsToDispel, 0.01f));
        Color color = Color.Lerp(_originalColor, new Color(0.7f, 0.95f, 1f, _originalColor.a), exposureRatio);
        float appearing = Mathf.Clamp01(_age / Mathf.Max(0.01f, _appearDuration));
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level2" && _age < 1.1f)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 1.1f, _age));
            color = Color.Lerp(new Color(.25f,.12f,.36f,_originalColor.a), color, reveal);
            appearing *= Mathf.Lerp(.45f,1f,reveal);
        }
        color.a = _originalColor.a * appearing;
        _spriteRenderer.color = color;

        transform.position = _basePosition + Vector3.up * (Mathf.Sin(Time.time * _floatSpeed) * _floatHeight);
    }

    private void UpdateFacing(Vector2 direction)
    {
        Sprite sprite;

        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            sprite = direction.x < 0f ? _left : _right;
        }
        else
        {
            sprite = direction.y > 0f ? _back : _front;
        }

        if (sprite != null)
        {
            _spriteRenderer.sprite = sprite;
        }
    }

    private bool IsInsideFocusedBeam()
    {
        if (_lanternAim == null || !_lanternAim.IsAiming ||
            _lanternEnergy == null || !_lanternEnergy.CanFocus ||
            _lanternAim.CurrentOrigin == null)
        {
            return false;
        }

        Vector2 origin = _lanternAim.CurrentOrigin.position;
        Vector2 delta = (Vector2)transform.position - origin;
        float distance = delta.magnitude;

        if (distance <= 0.001f || distance > _beamRange)
        {
            return false;
        }

        Vector2 direction = delta / distance;
        float alignment = Vector2.Dot(direction, _lanternAim.AimDirection);

        if (alignment < Mathf.Cos(_beamHalfAngle * Mathf.Deg2Rad))
        {
            return false;
        }

        if (_beamObstacles.value != 0)
        {
            RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance, _beamObstacles);

            if (hit.collider != null)
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator Disappear()
    {
        _isDisappearing = true;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _disappearDuration);
        Color startColor = _spriteRenderer.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Color color = startColor;
            color.a = Mathf.Lerp(startColor.a, 0f, Mathf.Clamp01(elapsed / duration));
            _spriteRenderer.color = color;
            yield return null;
        }

        Destroy(gameObject);
    }
}
