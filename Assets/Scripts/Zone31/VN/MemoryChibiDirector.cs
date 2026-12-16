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
    IvyFaceDown,
    BothStartWalking,
    BothStopWalking,
    IvyRunToSign,
    PhoebeRunAfterIvy
}

public class MemoryChibiDirector : MonoBehaviour
{
    [Header("Characters")]
    [SerializeField] private Image _phoebeImage;
    [SerializeField] private Image _ivyImage;

    [Header("Phoebe Sprites")]
    [SerializeField] private Sprite _phoebeIdleRight;
    [SerializeField] private Sprite _phoebeIdleDown;
    [SerializeField] private Sprite[] _phoebeWalkDown = new Sprite[3];
    [SerializeField] private Sprite[] _phoebeRun = new Sprite[3];

    [Header("Ivy Sprites")]
    [SerializeField] private Sprite _ivyIdleLeft;
    [SerializeField] private Sprite _ivyIdleDown;
    [SerializeField] private Sprite[] _ivyWalkDown = new Sprite[3];

    [Header("Memory 1")]
    [SerializeField] private float _jumpHeight = 25f;
    [SerializeField] private float _jumpDuration = 0.35f;
    [SerializeField] private Vector2 _ivyWalkOffset =
        new Vector2(0f, -210f);
    [SerializeField] private float _ivyWalkDuration = 1.5f;

    [Header("Memory 2 Approach")]
    [SerializeField] private Vector2 _memory2StartOffset =
        new Vector2(0f, 600f);
    [SerializeField] private Vector2 _memory2PhoebeSignOffset =
        Vector2.zero;
    [SerializeField] private Vector2 _memory2IvySignOffset =
        new Vector2(-40f, 0f);
    [SerializeField] private float _approachDuration = 20f;
    [SerializeField] private float _stopDuration = 0.8f;

    [Header("Memory 2 Running")]
    [SerializeField] private Vector2 _ivyRunOffset =
        new Vector2(0f, -340f);
    [SerializeField] private Vector2 _phoebeRunOffset =
        new Vector2(0f, -340f);
    [SerializeField] private float _ivyRunDuration = 1.2f;
    [SerializeField] private float _phoebeRunDuration = 1.2f;

    [Header("Animation")]
    [SerializeField] private float _walkFrameDuration = 0.25f;
    [SerializeField] private float _runFrameDuration = 0.14f;
    [SerializeField] private float _walkingBobHeight = 0f;

    private RectTransform _phoebeRect;
    private RectTransform _ivyRect;

    private Vector2 _phoebeHome;
    private Vector2 _ivyHome;

    private Coroutine _walkingRoutine;
    private int _memoryIndex;

    private void Awake()
    {
        if (_phoebeImage != null)
        {
            _phoebeRect = _phoebeImage.rectTransform;
            _phoebeHome = _phoebeRect.anchoredPosition;
        }

        if (_ivyImage != null)
        {
            _ivyRect = _ivyImage.rectTransform;
            _ivyHome = _ivyRect.anchoredPosition;
        }
    }

    public void ResetStage()
    {
        ResetStage(0);
    }

    public void ResetStage(int memoryIndex)
    {
        StopWalking();

        _memoryIndex = memoryIndex;

        Vector2 startOffset = memoryIndex == 1
            ? _memory2StartOffset
            : Vector2.zero;

        if (_phoebeRect != null)
            _phoebeRect.anchoredPosition =
                _phoebeHome + startOffset;

        if (_ivyRect != null)
            _ivyRect.anchoredPosition =
                _ivyHome + startOffset;

        if (_phoebeImage != null)
        {
            _phoebeImage.gameObject.SetActive(true);
            SetPhoebeSprite(memoryIndex == 0
                ? _phoebeIdleRight
                : _phoebeIdleDown);
        }

        if (_ivyImage != null)
        {
            _ivyImage.gameObject.SetActive(true);
            SetIvySprite(memoryIndex == 0
                ? _ivyIdleLeft
                : _ivyIdleDown);
        }
    }

    public IEnumerator PlayAction(MemoryChibiAction action)
    {
        switch (action)
        {
            case MemoryChibiAction.IvyJump:
                yield return IvyJump();
                break;

            case MemoryChibiAction.IvyWalkDown:
                yield return MoveCharacter(
                    _ivyImage,
                    _ivyRect,
                    _ivyWalkDown,
                    _ivyIdleDown,
                    _ivyWalkOffset,
                    _ivyWalkDuration,
                    _walkFrameDuration,
                    false);
                break;

            case MemoryChibiAction.PhoebeFaceDown:
                SetPhoebeSprite(_phoebeIdleDown);
                break;

            case MemoryChibiAction.IvyFaceLeft:
                SetIvySprite(_ivyIdleLeft);
                break;

            case MemoryChibiAction.IvyFaceDown:
                SetIvySprite(_ivyIdleDown);
                break;

            case MemoryChibiAction.BothStartWalking:
                StartWalking();
                break;

            case MemoryChibiAction.BothStopWalking:
                yield return FinishWalking();
                break;

            case MemoryChibiAction.IvyRunToSign:
                StopWalking();
                yield return MoveCharacter(
                    _ivyImage,
                    _ivyRect,
                    _ivyWalkDown,
                    _ivyIdleDown,
                    _ivyRunOffset,
                    _ivyRunDuration,
                    _runFrameDuration,
                    true);
                break;

            case MemoryChibiAction.PhoebeRunAfterIvy:
                StopWalking();

                Sprite[] phoebeFrames = HasFrames(_phoebeRun)
                    ? _phoebeRun
                    : _phoebeWalkDown;

                yield return MoveCharacter(
                    _phoebeImage,
                    _phoebeRect,
                    phoebeFrames,
                    _phoebeIdleDown,
                    _phoebeRunOffset,
                    _phoebeRunDuration,
                    _runFrameDuration,
                    true);
                break;
        }
    }

    private void StartWalking()
    {
        StopWalking();

        SetPhoebeSprite(_phoebeIdleDown);
        SetIvySprite(_ivyIdleDown);

        _walkingRoutine = StartCoroutine(WalkingRoutine());
    }

    private void StopWalking()
    {
        if (_walkingRoutine != null)
        {
            StopCoroutine(_walkingRoutine);
            _walkingRoutine = null;
        }
    }

    private Vector2 GetPhoebeSignPosition()
    {
        return _phoebeHome + _memory2PhoebeSignOffset;
    }

    private Vector2 GetIvySignPosition()
    {
        return _ivyHome + _memory2IvySignOffset;
    }

    private IEnumerator WalkingRoutine()
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _approachDuration);

        Vector2 phoebeStart = _phoebeRect != null
            ? _phoebeRect.anchoredPosition
            : Vector2.zero;

        Vector2 ivyStart = _ivyRect != null
            ? _ivyRect.anchoredPosition
            : Vector2.zero;

        Vector2 phoebeTarget = _memoryIndex == 1
            ? GetPhoebeSignPosition()
            : phoebeStart;

        Vector2 ivyTarget = _memoryIndex == 1
            ? GetIvySignPosition()
            : ivyStart;

        while (true)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float phoebeBob =
                Mathf.Abs(Mathf.Sin(elapsed * 7f)) *
                _walkingBobHeight;

            float ivyBob =
                Mathf.Abs(Mathf.Sin(elapsed * 7f + 1.5f)) *
                _walkingBobHeight;

            if (_phoebeRect != null)
            {
                _phoebeRect.anchoredPosition =
                    Vector2.Lerp(phoebeStart, phoebeTarget, t)
                    + Vector2.up * phoebeBob;
            }

            if (_ivyRect != null)
            {
                _ivyRect.anchoredPosition =
                    Vector2.Lerp(ivyStart, ivyTarget, t)
                    + Vector2.up * ivyBob;
            }

            UpdateFrame(
                _phoebeImage,
                _phoebeWalkDown,
                _phoebeIdleDown,
                elapsed,
                _walkFrameDuration);

            UpdateFrame(
                _ivyImage,
                _ivyWalkDown,
                _ivyIdleDown,
                elapsed,
                _walkFrameDuration);

            if (t >= 1f)
            {
                SetPhoebeSprite(_phoebeIdleDown);
                SetIvySprite(_ivyIdleDown);
                _walkingRoutine = null;
                yield break;
            }

            yield return null;
        }
    }

    private IEnumerator FinishWalking()
    {
        StopWalking();

        Vector2 phoebeStart = _phoebeRect != null
            ? _phoebeRect.anchoredPosition
            : Vector2.zero;

        Vector2 ivyStart = _ivyRect != null
            ? _ivyRect.anchoredPosition
            : Vector2.zero;

        Vector2 phoebeTarget = _memoryIndex == 1
            ? GetPhoebeSignPosition()
            : phoebeStart;

        Vector2 ivyTarget = _memoryIndex == 1
            ? GetIvySignPosition()
            : ivyStart;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, _stopDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            if (_phoebeRect != null)
                _phoebeRect.anchoredPosition =
                    Vector2.Lerp(phoebeStart, phoebeTarget, t);

            if (_ivyRect != null)
                _ivyRect.anchoredPosition =
                    Vector2.Lerp(ivyStart, ivyTarget, t);

            UpdateFrame(
                _phoebeImage,
                _phoebeWalkDown,
                _phoebeIdleDown,
                elapsed,
                _walkFrameDuration);

            UpdateFrame(
                _ivyImage,
                _ivyWalkDown,
                _ivyIdleDown,
                elapsed,
                _walkFrameDuration);

            yield return null;
        }

        if (_phoebeRect != null)
            _phoebeRect.anchoredPosition = phoebeTarget;

        if (_ivyRect != null)
            _ivyRect.anchoredPosition = ivyTarget;

        SetPhoebeSprite(_phoebeIdleDown);
        SetIvySprite(_ivyIdleDown);
    }

    private IEnumerator IvyJump()
    {
        if (_ivyRect == null)
            yield break;

        Vector2 start = _ivyRect.anchoredPosition;
        float duration = Mathf.Max(0.01f, _jumpDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            _ivyRect.anchoredPosition =
                start + Vector2.up *
                (Mathf.Sin(t * Mathf.PI) * _jumpHeight);

            yield return null;
        }

        _ivyRect.anchoredPosition = start;
    }

    private IEnumerator MoveCharacter(
        Image image,
        RectTransform rect,
        Sprite[] frames,
        Sprite idle,
        Vector2 offset,
        float duration,
        float frameDuration,
        bool hideAtEnd)
    {
        if (image == null || rect == null)
            yield break;

        Vector2 start = rect.anchoredPosition;
        Vector2 target = start + offset;

        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            rect.anchoredPosition =
                Vector2.Lerp(start, target, t);

            UpdateFrame(
                image,
                frames,
                idle,
                elapsed,
                frameDuration);

            yield return null;
        }

        rect.anchoredPosition = target;

        if (idle != null)
            image.sprite = idle;

        if (hideAtEnd)
            image.gameObject.SetActive(false);
    }

    private void UpdateFrame(
        Image image,
        Sprite[] frames,
        Sprite fallback,
        float elapsed,
        float duration)
    {
        if (image == null)
            return;

        if (!HasFrames(frames))
        {
            if (fallback != null)
                image.sprite = fallback;

            return;
        }

        int index = Mathf.FloorToInt(
            elapsed / Mathf.Max(0.01f, duration)
        ) % frames.Length;

        image.sprite = frames[index] != null
            ? frames[index]
            : fallback;
    }

    private bool HasFrames(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0)
            return false;

        foreach (Sprite frame in frames)
        {
            if (frame != null)
                return true;
        }

        return false;
    }

    private void SetPhoebeSprite(Sprite sprite)
    {
        if (_phoebeImage != null && sprite != null)
            _phoebeImage.sprite = sprite;
    }

    private void SetIvySprite(Sprite sprite)
    {
        if (_ivyImage != null && sprite != null)
            _ivyImage.sprite = sprite;
    }
}
