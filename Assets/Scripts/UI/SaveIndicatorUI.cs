using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SaveIndicatorUI : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private Image _iconImage;
    [SerializeField] private float _blinkInterval = 0.12f;
    [SerializeField] private int _blinkCount = 6;
    [SerializeField] private float _showDuration = 0.35f;

    private Coroutine _showRoutine;
    private bool _subscribed;

    private void Awake()
    {
        if (_root != null)
        {
            _root.SetActive(false);
        }
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (_subscribed || CheckpointSaveManager.Instance == null)
        {
            return;
        }

        CheckpointSaveManager.Instance.Saved += ShowIndicator;
        _subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_subscribed || CheckpointSaveManager.Instance == null)
        {
            return;
        }

        CheckpointSaveManager.Instance.Saved -= ShowIndicator;
        _subscribed = false;
    }

    private void ShowIndicator()
    {
        if (FindFirstObjectByType<LWBFScenePolish>() != null || LWBFGoodEnding.IsActive) return;
        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
        }

        _showRoutine = StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        if (_root == null || _iconImage == null)
        {
            yield break;
        }

        _root.SetActive(true);
        _iconImage.enabled = true;
        float elapsed = 0f;
        const float duration = 3.6f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float wave = .5f - .5f * Mathf.Cos(6f * Mathf.PI * Mathf.Clamp01(elapsed / duration));
            Color color = _iconImage.color;
            color.a = wave;
            _iconImage.color = color;
            yield return null;
        }
        _root.SetActive(false);
        _showRoutine = null;
    }
}