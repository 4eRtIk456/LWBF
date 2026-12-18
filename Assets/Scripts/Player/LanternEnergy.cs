
using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LanternEnergy : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private LanternAim _lanternAim;
    [SerializeField] private Light2D _normalLight;
    [SerializeField] private Light2D _focusedLight;

    [Header("Energy")]
    [SerializeField] private float _maximumEnergy = 100f;
    [SerializeField] private float _focusCostPerSecond = 8f;
    [SerializeField] private float _recoveryPerSecond = 4f;
    [SerializeField] private float _recoveryDelay = 2f;
    [SerializeField] private float _minimumFocusEnergy = 5f;

    [Header("Light Strength")]
    [SerializeField] private float _normalIntensity = 0.8f;
    [SerializeField] private float _focusedIntensity = 1.2f;

    private float _currentEnergy;
    private float _lastDrainTime;

    public event Action<float, float> OnEnergyChanged;
    public event Action<float> OnDiscreteEnergyChanged;

    public float CurrentEnergy => _currentEnergy;
    public float MaximumEnergy => _maximumEnergy;
    public float NormalizedEnergy => _maximumEnergy > 0f ? _currentEnergy / _maximumEnergy : 0f;
    public bool CanFocus => _currentEnergy >= _minimumFocusEnergy;

    private void Awake()
    {
        if (_phoebeMovement == null)
        {
            _phoebeMovement = GetComponent<PhoebeMovement>();
        }

        if (_lanternAim == null)
        {
            _lanternAim = GetComponent<LanternAim>();
        }

        _maximumEnergy = Mathf.Max(1f, _maximumEnergy);
        _currentEnergy = _maximumEnergy;
        _lastDrainTime = Time.time;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (_lanternAim != null && _lanternAim.IsAiming)
        {
            _lastDrainTime = Time.time;
            SetEnergy(_currentEnergy - Mathf.Max(0f, _focusCostPerSecond) * Time.deltaTime);
        }
        else if (Time.time >= _lastDrainTime + Mathf.Max(0f, _recoveryDelay))
        {
            SetEnergy(_currentEnergy + Mathf.Max(0f, _recoveryPerSecond) * Time.deltaTime);
        }
    }

    private void LateUpdate()
    {
        if (_phoebeMovement == null || !_phoebeMovement.IsLanternEquipped)
        {
            return;
        }

        float brightness = NormalizedEnergy;
        bool isAiming = _lanternAim != null && _lanternAim.IsAiming;

        if (isAiming)
        {
            if (_normalLight != null)
            {
                _normalLight.enabled = false;
            }

            if (_focusedLight != null)
            {
                _focusedLight.enabled = CanFocus;
                _focusedLight.intensity = _focusedIntensity * brightness;
            }
        }
        else
        {
            if (_focusedLight != null)
            {
                _focusedLight.enabled = false;
            }

            if (_normalLight != null)
            {
                _normalLight.enabled = _currentEnergy > 0f;
                _normalLight.intensity = _normalIntensity * brightness;
            }
        }
    }

    public void ApplyDamage(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _lastDrainTime = Time.time;
        float before = _currentEnergy;
        SetEnergy(_currentEnergy - amount);
        if (before > _currentEnergy) OnDiscreteEnergyChanged?.Invoke(_currentEnergy - before);
    }

    public void Recharge(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        float before = _currentEnergy;
        SetEnergy(_currentEnergy + amount);
        if (_currentEnergy > before) OnDiscreteEnergyChanged?.Invoke(_currentEnergy - before);
    }

    public void ApplySavedEnergy(float value)
    {
        _lastDrainTime = Time.time;
        SetEnergy(value);
    }

    private void SetEnergy(float value)
    {
        float next = Mathf.Clamp(value, 0f, _maximumEnergy);

        if (Mathf.Approximately(_currentEnergy, next))
        {
            return;
        }

        _currentEnergy = next;
        OnEnergyChanged?.Invoke(_currentEnergy, _maximumEnergy);
    }
}
