using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(BoxCollider2D))]
public class Zone1EveningTrigger : MonoBehaviour
{
    [Header("Environment Light")]
    [SerializeField] private Light2D _globalLight;

    [Header("Evening Appearance")]
    [SerializeField] private float _eveningIntensity = 0.07f;
    [SerializeField] private Color _eveningColor = new Color(0.82f, 0.78f, 0.96f, 1f);
    [SerializeField] private float _fadeDuration = 3f;

    private bool _hasTriggered;

    private void Start()
    {
        if (GameState.HasFirstIngredient && CheckpointSaveManager.Restoring && _globalLight != null)
        {
            _hasTriggered=true;
            _globalLight.intensity=_eveningIntensity;
            _globalLight.color=_eveningColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryStartEvening(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryStartEvening(other);
    }

    private void TryStartEvening(Collider2D other)
    {
        if (_hasTriggered)
        {
            return;
        }

        if (other.GetComponentInParent<PlayerInput>() == null)
        {
            return;
        }

        if (!GameState.HasFirstIngredient)
        {
            return;
        }

        if (_globalLight == null)
        {
            Debug.LogError("Zone1EveningTrigger: Global Light2D is not assigned.", this);
            return;
        }

        _hasTriggered = true;
        StartCoroutine(FadeToEvening());
    }

    private IEnumerator FadeToEvening()
    {
        float startIntensity = _globalLight.intensity;
        Color startColor = _globalLight.color;
        float duration = Mathf.Max(4.5f, _fadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            _globalLight.intensity = Mathf.Lerp(
                startIntensity,
                _eveningIntensity,
                t
            );

            _globalLight.color = Color.Lerp(
                startColor,
                _eveningColor,
                t
            );

            yield return null;
        }

        _globalLight.intensity = _eveningIntensity;
        _globalLight.color = _eveningColor;

        Debug.Log("Zone1EveningTrigger: Lunar Leaf collected. Evening lighting completed.");
    }
}
