using UnityEngine;

public class PurifiableGhost : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _visual;
    [SerializeField] private Sprite _purifiedSprite;
    [SerializeField] private float _moveSpeed = 1.15f;
    [SerializeField] private float _secondsToPurify = 1.2f;
    [SerializeField] private float _beamRange = 7f;
    [SerializeField] private float _beamHalfAngle = 25f;
    [SerializeField] private float _timeoutDamage = 10f;
    [SerializeField] private float _contactRadius = 0.65f;
    public enum GhostKind { Normal, Fast, Heavy }
    public float PurificationSeconds => _secondsToPurify;
    private float _recharge = 15f;
    private Color _baseColor = new Color(1f, .95f, 1f);
    private Zone32BossController _boss;
    private LanternAim _aim;
    private float _exposure;
    private float _age;
    private Vector2 _position;
    private bool _finished;
    private Vector3 _scale;
    private Vector3 _visualScale;
    private static Sprite[,] _spiritFrames;
    private int _direction;
    private float _phase;

    private void LoadSpiritFrames()
    {
        if (_spiritFrames != null && _spiritFrames[0, 0] != null) return;
        _spiritFrames = new Sprite[3, 2];
        string[] views = { "Front", "Side", "Back" };
        for (int i = 0; i < views.Length; i++)
            for (int f = 0; f < 2; f++)
                _spiritFrames[i, f] = Resources.Load<Sprite>("LWBF/Spirits/" + views[i] + f);
    }

    private void UpdateSpiritVisual(float progress)
    {
        if (_visual == null) return;
        Vector2 target = _boss.PlayerPosition - (Vector2)transform.position;
        if (target.sqrMagnitude > 0.02f)
        {
            float x = Mathf.Abs(target.x), y = Mathf.Abs(target.y);
            if (x > y * 1.12f) _direction = target.x > 0f ? 1 : 3;
            else if (y > x * 1.12f) _direction = target.y > 0f ? 2 : 0;
        }
        bool purified = progress >= 0.8f && _purifiedSprite != null;
        int frame = Mathf.FloorToInt((_age + _phase) * 4f) % 2;
        int view = _direction == 3 ? 1 : _direction;
        Sprite sprite = purified ? _purifiedSprite : _spiritFrames[view, frame];
        if (sprite != null && _visual.sprite != sprite)
        {
            if (_boss.Effects != null && _boss.Effects.Pixel != null) _boss.Effects.AssignSprite(_visual, sprite);
            else _visual.sprite = sprite;
        }
        _visual.flipX = !purified && _direction == 3;
        float drift = Mathf.Sin((_age + _phase) * 4f);
        _visual.transform.localScale = new Vector3(_visualScale.x * (1f + drift * .035f), _visualScale.y * (1f - drift * .045f), _visualScale.z);
        _visual.color = Color.Lerp(_baseColor, new Color(1f, 1f, 0.78f), progress);
    }
    private Transform _bar;
    private SpriteRenderer _barBorder;
    private SpriteRenderer _barBackground;
    private SpriteRenderer _barFill;

    public void Initialize(Zone32BossController boss, LanternAim aim, GhostKind kind = GhostKind.Normal)
    {
        _boss = boss;
        _aim = aim;
        _position = transform.position;
        if (kind == GhostKind.Fast)
        {
            _moveSpeed = 2.5f;
            _secondsToPurify = 0.8f;
            _timeoutDamage = 10f;
            _recharge = 10f;
            _contactRadius = 0.55f;
            transform.localScale *= 0.78f;
            _baseColor = new Color(.75f, .91f, 1f);
        }
        else if (kind == GhostKind.Heavy)
        {
            _moveSpeed = 0.8f;
            _secondsToPurify = 2f;
            _timeoutDamage = 20f;
            _recharge = 25f;
            _contactRadius = 0.8f;
            transform.localScale *= 1.3f;
            _baseColor = new Color(1f, .67f, .81f);
        }
        else
        {
            _moveSpeed = 1.5f;
        }
        _scale = transform.localScale;
        if (_visual == null)
            _visual = GetComponentInChildren<SpriteRenderer>();
        if (_visual != null && _boss.Effects != null && _boss.Effects.Pixel != null)
            _boss.Effects.AssignSprite(_visual, _visual.sprite);
        LoadSpiritFrames();
        _phase = Random.Range(0f, 2f);
        if (_visual != null)
        {
            _visualScale = _visual.transform.localScale;
            Vector2 direction = boss.PlayerPosition - (Vector2)transform.position;
            _direction = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) ? (direction.x > 0f ? 1 : 3) : (direction.y > 0f ? 2 : 0);
            UpdateSpiritVisual(0f);
        }
        BuildProgressBar();
    }

    private void BuildProgressBar()
    {
        Zone32VisualEffects effects = _boss.Effects;
        if (effects == null || effects.Pixel == null || _visual == null)
            return;
        _bar = new GameObject("Spirit purification progress").transform;
        _bar.SetParent(transform, false);
        _barBorder = effects.NewVisual("Border", effects.Pixel, _bar, _visual.sortingLayerID, _visual.sortingOrder + 2);
        _barBackground = effects.NewVisual("Empty", effects.Pixel, _bar, _visual.sortingLayerID, _visual.sortingOrder + 3);
        _barFill = effects.NewVisual("Purification", effects.Pixel, _bar, _visual.sortingLayerID, _visual.sortingOrder + 4);
        _barBorder.color = new Color(0.53f, 0.40f, 0.62f, 0.95f);
        _barBackground.color = new Color(0.055f, 0.039f, 0.08f, 0.97f);
        _barFill.color = new Color(1f, 0.85f, 0.48f, 1f);
        UpdateProgressBar(0f, false);
    }

    private void UpdateProgressBar(float progress, bool lit)
    {
        if (_bar == null)
            return;
        Bounds bounds = _visual.bounds;
        _bar.position = new Vector3(bounds.center.x, bounds.max.y + 0.14f, transform.position.z);
        Vector3 parentScale = transform.lossyScale;
        _bar.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
        float width = Mathf.Clamp(bounds.size.x, 0.72f, 1.13f);
        float inner = width - 0.06f;
        _barBorder.transform.localScale = new Vector3(width, 0.14f, 1f);
        _barBackground.transform.localScale = new Vector3(inner, 0.09f, 1f);
        _barFill.enabled = progress > 0.001f;
        _barFill.transform.localScale = new Vector3(inner * Mathf.Max(progress, 0.001f), 0.09f, 1f);
        _barFill.transform.localPosition = new Vector3(-inner * 0.5f + inner * progress * 0.5f, 0f, 0f);
        _barFill.color = lit ? new Color(1f, 0.87f, 0.50f, 1f) : new Color(0.82f, 0.70f, 0.46f, 1f);
    }

    private void Update()
    {
        if (_finished || _boss == null || !_boss.IsCombatActive || Time.timeScale <= 0f)
            return;
        _age += Time.deltaTime;
        bool lit = IsLit();
        if (lit)
            _exposure += Time.deltaTime;
        else
        {
            _exposure = Mathf.Max(0f, _exposure - Time.deltaTime * 0.25f);
            Vector2 player = _boss.PlayerPosition;
            _position = Vector2.MoveTowards(_position, player, _moveSpeed * Time.deltaTime);
        }
        float progress = Mathf.Clamp01(_exposure / Mathf.Max(0.01f, _secondsToPurify));
        transform.position = _position + Vector2.up * Mathf.Sin(_age * 3.8f) * 0.10f;
        transform.localScale = _scale * (1f + progress * 0.12f);
        UpdateSpiritVisual(progress);
        UpdateProgressBar(progress, lit);
        if (progress >= 1f)
        {
            _finished = true;
            _boss.GhostPurified(this, transform.position, _recharge);
            Destroy(gameObject);
            return;
        }
        if (Vector2.Distance(_position, _boss.PlayerPosition) <= _contactRadius)
            Expire();
    }

    public void Expire()
    {
        if (_finished)
            return;
        _finished = true;
        _boss.GhostExpired(this, _timeoutDamage, transform.position);
        Destroy(gameObject);
    }

    private bool IsLit()
    {
        if (_aim == null || !_aim.IsAiming || _aim.CurrentOrigin == null || !_boss.PlayerSetup.Energy.CanFocus)
            return false;
        Vector2 offset = (Vector2)(transform.position - _aim.CurrentOrigin.position);
        return offset.sqrMagnitude <= _beamRange * _beamRange && (offset.sqrMagnitude < 0.02f || Vector2.Angle(_aim.AimDirection, offset) <= _beamHalfAngle);
    }
}
