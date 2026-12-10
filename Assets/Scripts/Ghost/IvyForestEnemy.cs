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

    [Header("Movement")]
    [SerializeField] private float _detectRadius = 8f;
    [SerializeField] private float _moveSpeed = 1.6f;
    [SerializeField] private float _attackRadius = 0.9f;
    [SerializeField] private float _lanternDamagePerSecond = 14f;
    [SerializeField] private float _floatHeight = 0.08f;
    [SerializeField] private float _floatSpeed = 2f;

    [Header("Focused Light")]
    [SerializeField] private float _beamRange = 7f;
    [SerializeField] private float _beamHalfAngle = 25f;
    [SerializeField] private float _secondsToDispel = 2f;
    [SerializeField] private float _exposureRecoveryPerSecond = 0.75f;
    [SerializeField] private LayerMask _beamObstacles;
    [SerializeField] private float _disappearDuration = 0.5f;

    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;
    private Vector3 _basePosition;
    private float _exposure;
    private bool _isDispelled;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _originalColor = _spriteRenderer.color;
        _basePosition = transform.position;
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
        if (_isDispelled || _player == null || Time.timeScale <= 0f)
        {
            return;
        }

        Vector2 toPlayer = _player.position - _basePosition;
        float distance = toPlayer.magnitude;
        bool isLit = IsInsideFocusedBeam();

        if (isLit)
        {
            _exposure += Time.deltaTime;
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

        if (!isLit && distance <= _detectRadius)
        {
            UpdateFacing(toPlayer);

            if (distance > _attackRadius)
            {
                _basePosition = Vector3.MoveTowards(
                    _basePosition,
                    _player.position,
                    _moveSpeed * Time.deltaTime
                );
            }
            else if (_lanternEnergy != null)
            {
                _lanternEnergy.ApplyDamage(_lanternDamagePerSecond * Time.deltaTime);
            }
        }

        float exposureRatio = Mathf.Clamp01(_exposure / Mathf.Max(_secondsToDispel, 0.01f));
        _spriteRenderer.color = Color.Lerp(_originalColor, new Color(0.7f, 0.95f, 1f, _originalColor.a), exposureRatio);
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
        Vector2 target = transform.position;
        Vector2 delta = target - origin;
        float distance = delta.magnitude;

        if (distance <= 0.001f || distance > _beamRange)
        {
            return false;
        }

        float alignment = Vector2.Dot(delta / distance, _lanternAim.AimDirection);

        if (alignment < Mathf.Cos(_beamHalfAngle * Mathf.Deg2Rad))
        {
            return false;
        }

        if (_beamObstacles.value != 0)
        {
            RaycastHit2D hit = Physics2D.Raycast(origin, delta / distance, distance, _beamObstacles);

            if (hit.collider != null)
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator Disappear()
    {
        _isDispelled = true;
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
