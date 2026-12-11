using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public class GhostMushroomGlow : MonoBehaviour
{
    [SerializeField] private float _baseIntensity = 0.6f;
    [SerializeField] private float _intensityAmplitude = 0.15f;
    [SerializeField] private float _pulseSpeed = 2f;

    [SerializeField] private float _baseOuterRadius = 1.8f;
    [SerializeField] private float _radiusAmplitude = 0.12f;

    private Light2D _light2D;
    private float _timeOffset;

    private void Awake()
    {
        _light2D = GetComponent<Light2D>();
        _timeOffset = Random.Range(0f, 10f);
    }

    private void Update()
    {
        float wave = Mathf.Sin((Time.time + _timeOffset) * _pulseSpeed);
        float normalizedWave = (wave + 1f) * 0.5f;

        _light2D.intensity =
            _baseIntensity +
            _intensityAmplitude * normalizedWave;

        _light2D.pointLightOuterRadius =
            _baseOuterRadius +
            _radiusAmplitude * normalizedWave;
    }
}