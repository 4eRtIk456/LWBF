using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum MemoryChibiAction
{
    None,
    IvyJump,
    IvyWalkDown,
    PhoebeFaceDown,
    IvyFaceLeft,
    IvyFaceDown
}

public class MemoryChibiDirector : MonoBehaviour
{
    [Header("Characters")]
    [SerializeField] private Image _phoebeImage;
    [SerializeField] private Image _ivyImage;

    [Header("Phoebe Sprites")]
    [SerializeField] private Sprite _phoebeIdleRight;
    [SerializeField] private Sprite _phoebeIdleDown;

    [Header("Ivy Sprites")]
    [SerializeField] private Sprite _ivyIdleLeft;
    [SerializeField] private Sprite _ivyIdleDown;
    [SerializeField] private Sprite[] _ivyWalkDown = new Sprite[3];

    [Header("Ivy Jump")]
    [SerializeField] private float _jumpHeight = 25f;
    [SerializeField] private float _jumpDuration = 0.35f;

    [Header("Ivy Walk")]
    [SerializeField] private Vector2 _ivyWalkOffset =
        new Vector2(0f, -210f);
    [SerializeField] private float _ivyWalkDuration = 1.5f;
    [SerializeField] private float _walkFrameDuration = 0.14f;

    private RectTransform _phoebeRect;
    private RectTransform _ivyRect;

    private Vector2 _phoebeStartPosition;
    private Vector2 _ivyStartPosition;

    private void Awake()
    {
        if (_phoebeImage != null)
        {
            _phoebeRect = _phoebeImage.rectTransform;
            _phoebeStartPosition = _phoebeRect.anchoredPosition;
        }

        if (_ivyImage != null)
        {
            _ivyRect = _ivyImage.rectTransform;
            _ivyStartPosition = _ivyRect.anchoredPosition;
        }
    }

    public void ResetStage()
    {
        if (_phoebeRect != null)
            _phoebeRect.anchoredPosition = _phoebeStartPosition;

        if (_ivyRect != null)
            _ivyRect.anchoredPosition = _ivyStartPosition;

        if (_phoebeImage != null)
            _phoebeImage.sprite = _phoebeIdleRight;

        if (_ivyImage != null)
            _ivyImage.sprite = _ivyIdleLeft;
    }

    public IEnumerator PlayAction(MemoryChibiAction action)
    {
        switch (action)
        {
            case MemoryChibiAction.IvyJump:
                yield return IvyJump();
                break;

            case MemoryChibiAction.IvyWalkDown:
                yield return IvyWalkDown();
                break;

            case MemoryChibiAction.PhoebeFaceDown:
                if (_phoebeImage != null)
                    _phoebeImage.sprite = _phoebeIdleDown;
                break;

            case MemoryChibiAction.IvyFaceLeft:
                if (_ivyImage != null)
                    _ivyImage.sprite = _ivyIdleLeft;
                break;

            case MemoryChibiAction.IvyFaceDown:
                if (_ivyImage != null)
                    _ivyImage.sprite = _ivyIdleDown;
                break;
        }
    }

    private IEnumerator IvyJump()
    {
        if (_ivyRect == null)
            yield break;

        Vector2 startPosition = _ivyRect.anchoredPosition;
        float duration = Mathf.Max(0.01f, _jumpDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float height = Mathf.Sin(t * Mathf.PI) * _jumpHeight;

            _ivyRect.anchoredPosition =
                startPosition + Vector2.up * height;

            yield return null;
        }

        _ivyRect.anchoredPosition = startPosition;
    }

    private IEnumerator IvyWalkDown()
    {
        if (_ivyRect == null || _ivyImage == null)
            yield break;

        Vector2 startPosition = _ivyRect.anchoredPosition;
        Vector2 targetPosition = startPosition + _ivyWalkOffset;

        float duration = Mathf.Max(0.01f, _ivyWalkDuration);
        float frameDuration = Mathf.Max(0.01f, _walkFrameDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            _ivyRect.anchoredPosition =
                Vector2.Lerp(startPosition, targetPosition, t);

            if (_ivyWalkDown != null &&
                _ivyWalkDown.Length > 0)
            {
                int frame = Mathf.FloorToInt(
                    elapsed / frameDuration
                ) % _ivyWalkDown.Length;

                if (_ivyWalkDown[frame] != null)
                    _ivyImage.sprite = _ivyWalkDown[frame];
            }

            yield return null;
        }

        _ivyRect.anchoredPosition = targetPosition;
        _ivyImage.sprite = _ivyIdleDown;
    }
}
