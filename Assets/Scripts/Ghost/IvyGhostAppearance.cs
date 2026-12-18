
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class IvyGhostAppearance : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private AnimationClip _transformationClip;
    [SerializeField] private string _animationStateName = "IvyTransformation";
    [SerializeField] private string _idleStateName = "IvyGhostIdle";

    private SpriteRenderer _spriteRenderer;
    private Animator _animator;
    private bool _hasAppeared;
    private bool _isVisible;
    private bool _soundStarted;
    private bool _forestMusicPaused;

    public float TransformationDuration =>
        _transformationClip != null
            ? _transformationClip.length
            : 0f;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();

        _spriteRenderer.enabled = false;
        _animator.enabled = false;
    }

    public void ShowIdle()
    {
        if (_isVisible || _hasAppeared)
        {
            return;
        }

        _isVisible = true;

        _spriteRenderer.enabled = true;
        _animator.enabled = true;

        _animator.Play(_idleStateName, 0, 0f);
        _animator.Update(0f);

        StartGhostAudio();
        StartCoroutine(AppearanceZoom());
    }

    public void Appear()
    {
        if (_hasAppeared || _transformationClip == null)
        {
            return;
        }

        _hasAppeared = true;
        _isVisible = true;

        _spriteRenderer.enabled = true;
        _animator.enabled = true;

        _animator.Play(_animationStateName, 0, 0f);
        _animator.Update(0f);

        StartGhostAudio();

        StartCoroutine(HideAfterAnimation());
    }

    private IEnumerator AppearanceZoom()
    {
        Camera camera=Camera.main;
        if(camera==null || !camera.orthographic) yield break;
        float original=camera.orthographicSize;
        float time=0f;
        while(time<1.25f && camera!=null)
        {
            time+=Time.deltaTime;
            float zoom=Mathf.Sin(Mathf.Clamp01(time/1.25f)*Mathf.PI)*.22f;
            camera.orthographicSize=Mathf.Max(.2f,original-zoom);
            yield return null;
        }
        if(camera!=null)camera.orthographicSize=original;
    }

    private void StartGhostAudio()
    {
        if (_soundStarted)
        {
            return;
        }

        _soundStarted = true;

        if (ForestMusic.Instance != null)
        {
            ForestMusic.Instance.PauseForGhost();
            _forestMusicPaused = true;
        }

        SfxManager.Instance?.PlayIvyGhost();
    }

    private IEnumerator HideAfterAnimation()
    {
        yield return new WaitForSeconds(_transformationClip.length);

        _animator.enabled = false;
        _spriteRenderer.enabled = false;
        _isVisible = false;

        RestoreForestMusic();
    }

    private void RestoreForestMusic()
    {
        if (!_forestMusicPaused)
        {
            return;
        }

        ForestMusic.Instance?.ResumeAfterGhost();
        _forestMusicPaused = false;
    }

    private void OnDisable()
    {
        RestoreForestMusic();
    }

    private void OnDestroy()
    {
        RestoreForestMusic();
    }
}
