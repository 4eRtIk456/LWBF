using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class Zone32PlayerSetup : MonoBehaviour
{
    [SerializeField] private PhoebeMovement _player;
    [SerializeField] private LanternAim _aim;
    [SerializeField] private LanternEnergy _energy;
    [SerializeField] private Vector2 _spawn = new Vector2(0f, -4.3f);
    [SerializeField] private Vector2 _minimum = new Vector2(-8f, -4.8f);
    [SerializeField] private Vector2 _maximum = new Vector2(8f, 2f);
    private Rigidbody2D _body;
    private Animator _animator;
    private bool _approachAllowed;
    private Light2D[] _extinguishingLights;
    private float[] _extinguishingIntensities;
    private SpriteRenderer _damageVisual;
    private Color _damageOriginal;
    private Coroutine _damageFlash;

    public PhoebeMovement Player => _player;
    public LanternAim Aim => _aim;
    public LanternEnergy Energy => _energy;

    public void Prepare()
    {
        _body = _player.GetComponent<Rigidbody2D>();
        _animator = _player.GetComponent<Animator>();
        _aim.enabled = false;
        _player.enabled = false;
        SetPosition(_spawn);
        if (!GameState.HasLantern)
            GameState.CollectLantern();
        SetPrivateField("_hasLantern", true);
        SetPrivateField("_isLanternAnimating", false);
        SetPrivateField("_facingDirection", "Up");
        SetPrivateField("_currentAnimation", "");
        _energy.ApplySavedEnergy(_energy.MaximumEnergy);
        if (_aim.FocusedLight != null)
        {
            Vector3 parentScale = _aim.FocusedLight.transform.parent.lossyScale;
            _aim.FocusedLight.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)), 1f);
        }
        FaceUp(true);
    }

    private void SetPrivateField(string name, object value)
    {
        FieldInfo field = typeof(PhoebeMovement).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field != null)
            field.SetValue(_player, value);
        else
            Debug.LogError("Zone32: PhoebeMovement field missing: " + name, this);
    }

    public void FaceUp(bool lantern)
    {
        SetPrivateField("_facingDirection", "Up");
        SetPrivateField("_currentAnimation", "");
        if (_animator != null)
            _animator.Play(lantern ? "Lantern_Idle_Up" : "Idle_Up", 0, 0f);
    }

    public void WalkUpForCutscene()
    {
        SetPrivateField("_facingDirection", "Up");
        SetPrivateField("_currentAnimation", "");
        if (_animator != null)
            _animator.Play("Walk_Up", 0, 0f);
    }

    public void SetPosition(Vector2 position)
    {
        if (_body != null)
        {
            _body.position = position;
            _body.linearVelocity = Vector2.zero;
        }
        _player.transform.position = new Vector3(position.x, position.y, 0f);
    }

    public void SetCombat(bool active)
    {
        _aim.enabled = active;
        _player.SetMovementLocked(!active);
        _player.enabled = active;
    }

    public void AllowApproach()
    {
        _aim.enabled = false;
        _approachAllowed = true;
        _player.SetMovementLocked(false);
        _player.enabled = true;
    }

    public void Lock()
    {
        _aim.enabled = false;
        _player.SetMovementLocked(true);
        _player.enabled = false;
    }

    public void FlashDamage()
    {
        if (_player == null)
            return;
        if (_damageFlash != null)
        {
            StopCoroutine(_damageFlash);
            if (_damageVisual != null)
                _damageVisual.color = _damageOriginal;
        }
        _damageVisual = _player.GetComponent<SpriteRenderer>();
        if (_damageVisual == null)
            _damageVisual = _player.GetComponentInChildren<SpriteRenderer>();
        if (_damageVisual == null)
            return;
        _damageOriginal = _damageVisual.color;
        _damageFlash = StartCoroutine(DamageFlash());
    }

    private IEnumerator DamageFlash()
    {
        float time = 0f;
        Color hit = new Color(1f, 0.20f, 0.22f, _damageOriginal.a);
        while (time < 0.22f && _damageVisual != null)
        {
            float t = Mathf.Clamp01(time / 0.22f);
            _damageVisual.color = Color.Lerp(hit, _damageOriginal, t);
            time += Time.deltaTime;
            yield return null;
        }
        if (_damageVisual != null)
            _damageVisual.color = _damageOriginal;
        _damageFlash = null;
    }

    public void BeginExtinguish()
    {
        _extinguishingLights = _player.GetComponentsInChildren<Light2D>(true);
        _extinguishingIntensities = new float[_extinguishingLights.Length];
        for (int i = 0; i < _extinguishingLights.Length; i++)
        {
            Light2D light = _extinguishingLights[i];
            _extinguishingIntensities[i] = light.isActiveAndEnabled ? light.intensity : 0f;
        }
        _energy.enabled = false;
        Lock();
        for (int i = 0; i < _extinguishingLights.Length; i++)
        {
            Light2D light = _extinguishingLights[i];
            light.intensity = _extinguishingIntensities[i];
            light.enabled = light.intensity > 0f;
        }
    }

    public IEnumerator FadeLantern(float duration)
    {
        if (_extinguishingLights == null)
            BeginExtinguish();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float factor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
            for (int i = 0; i < _extinguishingLights.Length; i++)
                if (_extinguishingLights[i] != null)
                    _extinguishingLights[i].intensity = _extinguishingIntensities[i] * factor;
            yield return null;
        }
        Extinguish();
    }

    public void Extinguish()
    {
        Lock();
        _energy.enabled = false;
        foreach (Light2D light in _player.GetComponentsInChildren<Light2D>(true))
        {
            light.intensity = 0f;
            light.enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (_player == null || _body == null || Time.timeScale <= 0f)
            return;
        Vector2 current = _body.position;
        Vector2 next = new Vector2(Mathf.Clamp(current.x, _minimum.x, _maximum.x), Mathf.Clamp(current.y, _minimum.y, _approachAllowed ? 4.1f : _maximum.y));
        if ((next - current).sqrMagnitude > 0.00001f)
            SetPosition(next);
    }
}
