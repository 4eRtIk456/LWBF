using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class IvyBossWaveController : MonoBehaviour
{
    [System.Serializable]
    public class Wave
    {
        public int Projectiles = 3;
        public float Speed = 4f;
        public float Interval = 1.2f;
        public int Ghosts = 2;
    }

    [SerializeField] private Wave[] _waves = new Wave[]
    {
        new Wave { Projectiles = 3, Speed = 4f, Interval = 1.2f, Ghosts = 2 },
        new Wave { Projectiles = 5, Speed = 5f, Interval = 1f, Ghosts = 3 },
        new Wave { Projectiles = 7, Speed = 6f, Interval = 0.8f, Ghosts = 3 },
        new Wave { Projectiles = 9, Speed = 7f, Interval = 0.6f, Ghosts = 4 }
    };
    [SerializeField] private IvyBossProjectile _projectilePrefab;
    [SerializeField] private PurifiableGhost _ghostPrefab;
    [SerializeField] private LightFragmentPickup _fragmentPrefab;
    [SerializeField] private Transform _spawnPoint;
    [SerializeField] private Transform _projectiles;
    [SerializeField] private Transform _ghosts;
    [SerializeField] private Transform _fragments;
    [SerializeField] private SpriteRenderer _evilVisual;
    [SerializeField] private float _damage = 15f;
    [SerializeField] private float _warningTime = 0.28f;
    [SerializeField] private float _evilScaleMultiplier = 1.3f;
    [SerializeField] private float _lightBaseIntensity = 0.55f;
    [SerializeField] private float _lightPulse = 0.16f;
    [SerializeField] private int _wispCount = 20;
    [SerializeField] private float _mistWidth = 14.4f;
    [SerializeField] private float _mistHeight = 6.4f;
    [SerializeField] private float _mistIntensity = 0.92f;
    [SerializeField] private Sprite[] _mistFrames;
    [SerializeField] private Sprite _smokeSprite;
    [SerializeField] private Sprite _warningSprite;
    private SpriteRenderer _mist;
    private float _mistTime;
    private int _mistFrame = -1;
    private Material _effectTemplate;
    private readonly Zone32TextureBindings _textureBindings = new Zone32TextureBindings();
    private float _auraVisibility = 1f;
    private bool _dissolveAura;
    private Light2D _ivyLight;
    private Vector3 _evilBaseScale;
    private SpriteRenderer[] _wisps;
    [SerializeField] private Sprite _curseGroundSprite;
    [SerializeField] private Sprite _curseTendrilSprite;
    private int _phase;
    private Color _evilColor;
    private Vector2 _spiritDirection;
    [SerializeField] private float _wallWarning = 0.9f;
    [SerializeField] private float _curseWarning = 1.5f;
    [SerializeField] private float _curseRadius = 1.1f;
    private const float CurseVerticalRatio = 21f / 27.5f;
    private const float CurseRimRatio = 0.91f;
    private const int TendrilsPerCurse = 3;
    [SerializeField] private float _curseDamage = 20f;

    public int WaveCount => _waves != null ? _waves.Length : 0;

    private void Awake()
    {
        if (_evilVisual != null)
        {
            _evilColor = _evilVisual.color;
            _evilBaseScale = _evilVisual.transform.localScale * _evilScaleMultiplier;
            _evilVisual.transform.localScale = _evilBaseScale;
            if (_evilVisual.transform.parent != null)
                _ivyLight = _evilVisual.transform.parent.GetComponentInChildren<Light2D>(true);
            BuildMist();
            BuildWisps();
        }
    }

    private void Update()
    {
        if (_evilVisual == null || !_evilVisual.gameObject.activeInHierarchy)
        {
            HideWisps();
            return;
        }
        if (_ivyLight != null)
        {
            _ivyLight.intensity = (_lightBaseIntensity + _phase * 0.13f + Mathf.Sin(Time.time * (2.8f + _phase * 0.35f)) * (_lightPulse + _phase * 0.025f)) * _auraVisibility;
            _ivyLight.color = Color.Lerp(new Color(0.17f, 0.025f, 0.27f), new Color(0.45f, 0.12f, 0.72f), 0.55f + Mathf.Sin(Time.time * 2.2f) * 0.2f);
        }
        if (_dissolveAura)
            _auraVisibility = Mathf.MoveTowards(_auraVisibility, 0f, Time.deltaTime * 1.2f);
        UpdateMist();
        UpdateWisps();
    }

    private void BuildMist()
    {
        if (_projectilePrefab == null || _evilVisual == null || _mistFrames == null || _mistFrames.Length == 0)
            return;
        SpriteRenderer source = _projectilePrefab.GetComponentInChildren<SpriteRenderer>();
        if (source == null)
            return;
        _effectTemplate = source.sharedMaterial;
        Transform root = _evilVisual.transform.parent != null ? _evilVisual.transform.parent : _evilVisual.transform;
        GameObject haze = new GameObject("Ivy - corrupted forest mist", typeof(SpriteRenderer));
        haze.transform.SetParent(root, false);
        haze.transform.localPosition = new Vector3(0f, 0.38f, 0f);
        _mist = haze.GetComponent<SpriteRenderer>();
        _textureBindings.Bind(_mist, _mistFrames[0], _effectTemplate);
        _mistFrame = 0;
        _mist.sortingLayerID = _evilVisual.sortingLayerID;
        _mist.sortingOrder = _evilVisual.sortingOrder - 12;
        _mist.transform.localScale = new Vector3(_mistWidth / 12f, _mistHeight / 6f, 1f);
    }

    private void UpdateMist()
    {
        if (_mist == null)
            return;
        _mist.gameObject.SetActive(_auraVisibility > 0.001f);
        _mist.color = new Color(1f, 1f, 1f, _auraVisibility * Mathf.Clamp01(_mistIntensity));
        float turbulence = _phase == 3 ? 1f + Mathf.Sin(Time.time * 6.5f) * 0.07f + Mathf.Sin(Time.time * 10.1f) * 0.035f : 1f;
        _mist.transform.localScale = new Vector3((_mistWidth / 12f) * (1f + _phase * 0.035f) * turbulence, (_mistHeight / 6f) * (1f + _phase * 0.025f) / turbulence, 1f);
        _mist.transform.localPosition = new Vector3(_phase == 3 ? Mathf.Sin(Time.time * 4.6f) * 0.23f : 0f, 0.38f, 0f);
        if (_auraVisibility <= 0.001f || Time.deltaTime <= 0f || _mistFrames.Length == 0)
            return;
        _mistTime += Time.deltaTime * (1f + _phase * 0.18f + (_phase == 3 ? 0.50f : 0f));
        int frame = Mathf.FloorToInt(_mistTime * 8f) % _mistFrames.Length;
        if (frame == _mistFrame)
            return;
        _mistFrame = frame;
        _textureBindings.Bind(_mist, _mistFrames[frame], _effectTemplate);
    }

    public void DissolveAura()
    {
        _dissolveAura = true;
    }

    private void BuildWisps()
    {
        if (_projectilePrefab == null || _evilVisual == null || _wispCount <= 0)
            return;
        SpriteRenderer source = _projectilePrefab.GetComponentInChildren<SpriteRenderer>();
        if (source == null)
            return;
        if (_smokeSprite == null)
            return;
        _effectTemplate = source.sharedMaterial;
        _wisps = new SpriteRenderer[_wispCount];
        Transform root = _evilVisual.transform.parent != null ? _evilVisual.transform.parent : _evilVisual.transform;
        for (int i = 0; i < _wispCount; i++)
        {
            GameObject wisp = new GameObject("AuraWisp_" + i, typeof(SpriteRenderer));
            wisp.transform.SetParent(root, false);
            SpriteRenderer renderer = wisp.GetComponent<SpriteRenderer>();
            _textureBindings.Bind(renderer, _smokeSprite, _effectTemplate);
            renderer.sortingLayerID = _evilVisual.sortingLayerID;
            renderer.sortingOrder = _evilVisual.sortingOrder - 2 - i % 3;
            renderer.color = new Color(0.25f, 0.055f, 0.46f, 0.65f);
            wisp.transform.localScale = Vector3.one * 0.58f;
            _wisps[i] = renderer;
        }
    }

    private void UpdateWisps()
    {
        if (_wisps == null)
            return;
        for (int i = 0; i < _wisps.Length; i++)
        {
            SpriteRenderer wisp = _wisps[i];
            if (wisp == null)
                continue;
            float t = Time.time * (1f + _phase * 0.18f);
            float life = Mathf.Repeat(t * (0.24f + 0.035f * (i % 4)) + (float)i / _wisps.Length, 1f);
            float angle = i * 2.39996f + Mathf.Sin(t * 0.65f + i) * 0.28f;
            float radius = Mathf.Lerp(0.55f, 3.25f + _phase * 0.19f, life);
            float orbitX = Mathf.Cos(angle) * radius * 1.30f + Mathf.Sin(t * 1.2f + i) * 0.35f;
            float orbitY = Mathf.Sin(angle) * radius * 0.48f + life * 0.72f + 0.20f;
            if (_phase == 3)
            {
                orbitX += Mathf.Sin(t * 5.2f + i * 1.7f) * 0.28f;
                orbitY += Mathf.Cos(t * 4.6f + i) * 0.23f;
            }
            wisp.transform.localPosition = new Vector3(orbitX, orbitY, 0f);
            float size = Mathf.Lerp(0.72f, 1.75f, life);
            wisp.transform.localScale = new Vector3(size * 1.12f, size * 0.70f, 1f);
            wisp.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.8f + i) * 24f + (i % 2 == 0 ? 14f : -14f));
            float opacity = Mathf.Sin(life * Mathf.PI) * (0.66f + 0.13f * Mathf.Sin(t * 2f + i));
            Color color = Color.Lerp(new Color(0.045f, 0.018f, 0.077f), new Color(0.39f, 0.14f, 0.55f), (i % 4) / 3f);
            color.a = Mathf.Clamp01(opacity * (1f + _phase * 0.1f)) * _auraVisibility;
            wisp.color = color;
            wisp.gameObject.SetActive(_evilVisual.gameObject.activeInHierarchy);
        }
    }

    private void HideWisps()
    {
        if (_mist != null)
            _mist.gameObject.SetActive(false);
        if (_wisps == null)
            return;
        foreach (SpriteRenderer wisp in _wisps)
            if (wisp != null)
                wisp.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        _textureBindings.Release();
    }

    public void SetPhase(int phase)
    {
        _phase = Mathf.Clamp(phase, 0, 3);
    }

    public Wave GetWave(int index)
    {
        int tier = Mathf.Clamp(index, 0, 3);
        int sourceIndex = _waves == null || _waves.Length == 0 ? 0 : Mathf.Min(tier, _waves.Length - 1);
        Wave source = _waves == null || _waves.Length == 0 ? new Wave() : _waves[sourceIndex];
        int extra = Mathf.Clamp(index - 3, 0, 4);
        return new Wave
        {
            Projectiles = Mathf.Min(12, source.Projectiles + extra),
            Speed = Mathf.Min(8f, source.Speed + extra * 0.25f),
            Interval = Mathf.Max(0.5f, source.Interval - extra * 0.05f),
            Ghosts = Mathf.Clamp(source.Ghosts, 2, 4)
        };
    }

    public IEnumerator Attack(Zone32BossController boss, int index)
    {
        Wave wave = GetWave(index);
        int attacks = Mathf.Min(4, 1 + index);
        for (int i = 0; i < attacks && boss.IsCombatActive; i++)
        {
            int pattern = Random.Range(0, 5);
            switch (pattern)
            {
                case 0:
                    yield return AimedVolley(boss, wave, Mathf.Clamp(wave.Projectiles, 3, 6));
                    break;
                case 1:
                    yield return Fan(boss, wave, index >= 2 ? 5 : 3);
                    break;
                case 2:
                    yield return Wall(boss, wave);
                    break;
                case 3:
                    yield return Homing(boss, wave, Mathf.Min(3, 1 + index));
                    break;
                default:
                    yield return Curse(boss);
                    break;
            }
            if (boss.IsCombatActive && i < attacks - 1)
                yield return new WaitForSeconds(0.45f);
        }
        SetWarning(false);
        yield return new WaitUntil(() => !boss.IsCombatActive || boss.ProjectilesRemaining == 0);
    }

    private IEnumerator AimedVolley(Zone32BossController boss, Wave wave, int count)
    {
        if (boss.IsCombatActive)
            boss.ShowAttack("DARK MAGIC  |  Dodge the shots");
        for (int i = 0; i < count && boss.IsCombatActive; i++)
        {
            SetWarning(true);
            yield return new WaitForSeconds(_warningTime);
            SetWarning(false);
            if (!boss.IsCombatActive)
                yield break;
            Fire(boss, _spawnPoint.position, AimAt(boss, _spawnPoint.position), wave.Speed, _damage);
            boss.Audio.PlayAttack();
            yield return new WaitForSeconds(Mathf.Max(0.12f, wave.Interval - _warningTime));
        }
        yield return WaitForProjectiles(boss);
    }

    private IEnumerator Fan(Zone32BossController boss, Wave wave, int count)
    {
        if (!boss.IsCombatActive)
            yield break;
        boss.ShowAttack("FAN ATTACK  |  Find a gap");
        Vector2 direction = AimAt(boss, _spawnPoint.position);
        SetWarning(true);
        yield return new WaitForSeconds(0.55f);
        SetWarning(false);
        if (!boss.IsCombatActive)
            yield break;
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) * 0.5f) * 25f;
            Vector2 ray = Quaternion.Euler(0f, 0f, angle) * direction;
            Fire(boss, _spawnPoint.position, ray, wave.Speed * 0.88f, _damage);
        }
        boss.Audio.PlayAttack();
        yield return WaitForProjectiles(boss);
    }

    private IEnumerator Wall(Zone32BossController boss, Wave wave)
    {
        if (!boss.IsCombatActive)
            yield break;
        boss.ShowAttack("DARK WALL  |  Find the safe passage");
        int gap = Random.Range(1, 10);
        Vector2[] positions = new Vector2[11];
        SpriteRenderer[] warnings = new SpriteRenderer[11];
        for (int i = 0; i < positions.Length; i++)
        {
            positions[i] = new Vector2(-8f + i * 1.6f, 5.25f);
            if (Mathf.Abs(i - gap) <= 1)
                continue;
            warnings[i] = Marker(positions[i], 0.56f);
        }
        if (boss.Effects != null)
            boss.Effects.ShowSafeLane(positions[gap].x);
        SetWarning(true);
        yield return new WaitForSeconds(_wallWarning);
        SetWarning(false);
        foreach (SpriteRenderer warning in warnings)
            if (warning != null)
                Destroy(warning.gameObject);
        if (!boss.IsCombatActive)
            yield break;
        for (int i = 0; i < positions.Length; i++)
        {
            if (Mathf.Abs(i - gap) <= 1)
                continue;
            Fire(boss, positions[i], Vector2.down, wave.Speed * 0.78f, _damage);
        }
        boss.Audio.PlayAttack();
        yield return WaitForProjectiles(boss);
        if (boss.Effects != null)
            boss.Effects.HideSafeLane();
    }

    private IEnumerator Homing(Zone32BossController boss, Wave wave, int count)
    {
        if (boss.IsCombatActive)
            boss.ShowAttack("HOMING MAGIC  |  Keep moving");
        for (int i = 0; i < count && boss.IsCombatActive; i++)
        {
            SetWarning(true);
            yield return new WaitForSeconds(0.5f);
            SetWarning(false);
            if (!boss.IsCombatActive)
                yield break;
            Vector2 direction = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -30f : 30f) * AimAt(boss, _spawnPoint.position);
            Fire(boss, _spawnPoint.position, direction, Mathf.Min(5.6f, wave.Speed * 0.78f), _damage, 1.1f);
            boss.Audio.PlayAttack();
            yield return new WaitForSeconds(0.75f);
        }
        yield return WaitForProjectiles(boss);
    }

    private IEnumerator Curse(Zone32BossController boss)
    {
        if (!boss.IsCombatActive)
            yield break;
        boss.ShowAttack("DARK CURSE  |  Escape the shadows");
        Vector2 target = boss.PlayerPosition;
        Vector2 second = target + new Vector2(target.x > 0f ? -2.65f : 2.65f, target.y > -1.4f ? -0.85f : 0.85f);
        second.x = Mathf.Clamp(second.x, -7.8f, 7.8f);
        second.y = Mathf.Clamp(second.y, -4.6f, 1.8f);
        SpriteRenderer[] grounds = { CurseGround(target), CurseGround(second) };
        boss.Audio.PlayCurseCharge(_curseWarning);
        SetWarning(true);
        float elapsed = 0f;
        while (elapsed < _curseWarning && boss.IsCombatActive)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _curseWarning));
            foreach (SpriteRenderer ground in grounds)
            {
                ground.transform.localScale = Vector3.one * (CurseGroundScale * Mathf.Lerp(0.48f, 1f, Mathf.SmoothStep(0f, 1f, t * 2.5f)));
                ground.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.7f, 1f, t));
            }
            yield return null;
        }
        SetWarning(false);
        boss.Audio.StopCurseCharge();
        if (!boss.IsCombatActive)
            yield break;
        SpriteRenderer[] tendrils = new SpriteRenderer[grounds.Length * TendrilsPerCurse];
        for (int i = 0; i < tendrils.Length; i++)
            tendrils[i] = CurseTendril(grounds[i / TendrilsPerCurse].transform.position, i % TendrilsPerCurse);
        boss.Audio.PlayAttack();
        boss.ShakeCamera(0.12f, 0.25f);
        elapsed = 0f;
        const float emergeTime = 0.28f;
        while (elapsed < emergeTime && boss.IsCombatActive)
        {
            elapsed += Time.deltaTime;
            AnimateTendrils(tendrils, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / emergeTime)), elapsed);
            yield return null;
        }
        if (!boss.IsCombatActive)
            yield break;
        if (InCurse(boss.PlayerPosition, target) || InCurse(boss.PlayerPosition, second))
            boss.HitPlayer(_curseDamage);
        if (!boss.IsCombatActive)
            yield break;
        elapsed = 0f;
        const float retreatTime = 0.52f;
        while (elapsed < retreatTime && boss.IsCombatActive)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / retreatTime);
            AnimateTendrils(tendrils, 1f - Mathf.SmoothStep(0f, 1f, t), elapsed + emergeTime);
            foreach (SpriteRenderer ground in grounds)
                ground.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        foreach (SpriteRenderer ground in grounds)
            if (ground != null)
                Destroy(ground.gameObject);
        foreach (SpriteRenderer tendril in tendrils)
            if (tendril != null)
                Destroy(tendril.gameObject);
    }

    private float CurseGroundScale => _curseRadius * 2f / CurseRimRatio;

    private bool InCurse(Vector2 point, Vector2 center)
    {
        Vector2 offset = point - center;
        offset.y /= CurseVerticalRatio;
        return offset.sqrMagnitude <= _curseRadius * _curseRadius;
    }

    private SpriteRenderer CurseGround(Vector2 position)
    {
        SpriteRenderer renderer = CreateCurseVisual("Dark curse - cracked earth", position, _curseGroundSprite);
        renderer.sortingLayerName = "GroundDecor";
        renderer.sortingOrder = 1000;
        renderer.transform.localScale = Vector3.one * (CurseGroundScale * 0.48f);
        renderer.color = new Color(1f, 1f, 1f, 0.7f);
        return renderer;
    }

    private SpriteRenderer CurseTendril(Vector2 position, int index)
    {
        float offset = (index - 1) * 0.29f * _curseRadius;
        SpriteRenderer renderer = CreateCurseVisual("Dark curse - corrupted root", position + new Vector2(offset, 0.04f * _curseRadius + Mathf.Abs(index - 1) * 0.08f), _curseTendrilSprite);
        renderer.transform.localScale = new Vector3(index % 2 == 0 ? 0.8f : -0.8f, 0.01f, 1f);
        return renderer;
    }

    private SpriteRenderer CreateCurseVisual(string name, Vector2 position, Sprite sprite)
    {
        GameObject visual = new GameObject(name, typeof(SpriteRenderer));
        visual.transform.SetParent(_projectiles, false);
        visual.transform.position = position;
        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        SpriteRenderer source = _projectilePrefab.GetComponentInChildren<SpriteRenderer>();
        _textureBindings.Bind(renderer, sprite, source.sharedMaterial);
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + 1;
        return renderer;
    }

    private void AnimateTendrils(SpriteRenderer[] tendrils, float growth, float elapsed)
    {
        for (int i = 0; i < tendrils.Length; i++)
        {
            SpriteRenderer tendril = tendrils[i];
            int index = i % TendrilsPerCurse;
            float localGrowth = Mathf.Clamp01(growth * 1.14f - Mathf.Abs(index - 1) * 0.14f);
            float height = index == 1 ? 1.08f : 0.85f;
            float width = index == 1 ? -0.9f : 0.76f;
            tendril.transform.localScale = new Vector3(width, Mathf.Max(0.01f, height * localGrowth), 1f);
            tendril.transform.localRotation = Quaternion.Euler(0f, 0f, (1 - index) * 25f + Mathf.Sin(elapsed * 8f + index) * 5f * localGrowth);
            tendril.color = new Color(1f, 1f, 1f, Mathf.Clamp01(localGrowth * 5f));
        }
    }

    private SpriteRenderer Marker(Vector2 position, float radius)
    {
        GameObject marker = new GameObject("Dark magic warning", typeof(SpriteRenderer));
        marker.transform.SetParent(_projectiles, false);
        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * radius * 2f;
        SpriteRenderer renderer = marker.GetComponent<SpriteRenderer>();
        SpriteRenderer source = _projectilePrefab.GetComponentInChildren<SpriteRenderer>();
        _textureBindings.Bind(renderer, _warningSprite, source.sharedMaterial);
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder - 2;
        renderer.color = new Color(0.78f, 0.25f, 0.96f, 0.75f);
        return renderer;
    }

    public void SetWarning(bool active)
    {
        if (_evilVisual != null)
            _evilVisual.color = active ? new Color(0.95f, 0.65f, 1f, 1f) : _evilColor;
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        if (effects != null && _spawnPoint != null)
            effects.SetCharge(active, _spawnPoint.position);
    }

    public void PrepareSpiritShot(Zone32BossController boss)
    {
        _spiritDirection = AimAt(boss, _spawnPoint.position);
        SetWarning(true);
    }

    public void SpiritShot(Zone32BossController boss, int index)
    {
        if (!boss.IsCombatActive)
            return;
        Fire(boss, _spawnPoint.position, _spiritDirection, Mathf.Min(6.5f, 5f + index * 0.25f), _damage);
        boss.Audio.PlayAttack();
    }

    private Vector2 AimAt(Zone32BossController boss, Vector2 origin)
    {
        Vector2 direction = boss.PlayerPosition - origin;
        return direction.sqrMagnitude < 0.01f ? Vector2.down : direction.normalized;
    }

    private void Fire(Zone32BossController boss, Vector2 position, Vector2 direction, float speed, float damage, float homing = 0f)
    {
        IvyBossProjectile projectile = Instantiate(_projectilePrefab, position, Quaternion.identity, _projectiles);
        boss.RegisterProjectile(projectile);
        projectile.Initialize(boss, direction, speed, damage, homing);
    }

    private IEnumerator WaitForProjectiles(Zone32BossController boss)
    {
        yield return new WaitUntil(() => !boss.IsCombatActive || boss.ProjectilesRemaining == 0);
        if (boss.IsCombatActive)
            yield return new WaitForSeconds(0.28f);
    }

    public float SpawnGhosts(Zone32BossController boss, int index)
    {
        Wave wave = GetWave(index);
        int count = wave.Ghosts;
        float requiredTime = 0f;
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(-6.2f, 6.2f, (float)i / (count - 1)) + Random.Range(-0.3f, 0.3f);
            float y = (i % 2 == 0 ? 1.6f : -0.35f) + Random.Range(-0.25f, 0.25f);
            Vector2 position = new Vector2(x, y);
            if (Vector2.Distance(position, boss.PlayerPosition) < 2.4f)
            {
                position.y = boss.PlayerPosition.y > -1.5f ? -3.8f : 1.7f;
            }
            PurifiableGhost.GhostKind kind = PurifiableGhost.GhostKind.Normal;
            if (index >= 1 && i == 1)
                kind = PurifiableGhost.GhostKind.Fast;
            if (index >= 2 && i == 2)
                kind = PurifiableGhost.GhostKind.Heavy;
            if (index >= 3 && i == 3)
                kind = PurifiableGhost.GhostKind.Fast;
            PurifiableGhost ghost = Instantiate(_ghostPrefab, position, Quaternion.identity, _ghosts);
            boss.RegisterGhost(ghost);
            ghost.Initialize(boss, boss.PlayerSetup.Aim, kind);
            requiredTime += ghost.PurificationSeconds + (kind == PurifiableGhost.GhostKind.Fast ? 2.2f : kind == PurifiableGhost.GhostKind.Heavy ? 2f : 1.5f);
        }
        return requiredTime;
    }

    public LightFragmentPickup SpawnFragment(Zone32BossController boss, Vector2 position, float recharge)
    {
        LightFragmentPickup fragment = Instantiate(_fragmentPrefab, position, Quaternion.identity, _fragments);
        fragment.Initialize(boss, recharge);
        return fragment;
    }

    public void ClearProjectiles()
    {
        foreach (Transform child in _projectiles)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    public void Clear(bool fade = false)
    {
        SetWarning(false);
        Zone32VisualEffects effects = GetComponent<Zone32VisualEffects>();
        if (effects != null)
            effects.HideSafeLane();
        if (fade)
        {
            StartCoroutine(FadeRemainingMagic());
            return;
        }
        foreach (Transform root in new[] { _projectiles, _ghosts, _fragments })
            foreach (Transform child in root)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
    }

    private IEnumerator FadeRemainingMagic()
    {
        List<GameObject> objects = new List<GameObject>();
        List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        List<Color> colors = new List<Color>();
        List<TrailRenderer> trails = new List<TrailRenderer>();
        List<Color> trailStarts = new List<Color>();
        List<Color> trailEnds = new List<Color>();
        foreach (Transform root in new[] { _projectiles, _ghosts, _fragments })
        {
            foreach (Transform child in root)
            {
                objects.Add(child.gameObject);
                foreach (SpriteRenderer visual in child.GetComponentsInChildren<SpriteRenderer>())
                {
                    renderers.Add(visual);
                    colors.Add(visual.color);
                }
                foreach (TrailRenderer trail in child.GetComponentsInChildren<TrailRenderer>())
                {
                    trail.emitting = false;
                    trails.Add(trail);
                    trailStarts.Add(trail.startColor);
                    trailEnds.Add(trail.endColor);
                }
            }
        }
        float elapsed = 0f;
        while (elapsed < 0.60f)
        {
            elapsed += Time.deltaTime;
            float factor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.60f));
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] == null)
                    continue;
                Color c = colors[i];
                c.a *= factor;
                renderers[i].color = c;
            }
            for (int i = 0; i < trails.Count; i++)
            {
                if (trails[i] == null)
                    continue;
                Color start = trailStarts[i];
                Color end = trailEnds[i];
                start.a *= factor;
                end.a *= factor;
                trails[i].startColor = start;
                trails[i].endColor = end;
            }
            yield return null;
        }
        foreach (GameObject obj in objects)
            if (obj != null)
                Destroy(obj);
    }
}
