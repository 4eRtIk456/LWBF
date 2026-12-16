using System.Collections;
using UnityEngine;

public class Zone31AudioDirector : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _effectsSource;

    [Header("Music")]
    [SerializeField] private AudioClip _zone31BackgroundMusic;
    [SerializeField] private AudioClip _memory12Music;
    [SerializeField] private AudioClip _memory3Music;
    [SerializeField] private AudioClip _memory4Music;
    [SerializeField] private AudioClip _ivyChasingMusic;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip _glassShardSound;
    [SerializeField] private AudioClip _flashbackTransitionSound;
    [SerializeField] private AudioClip _memory5GhostReveal;
    [SerializeField] private AudioClip _memory5Rage;
    [SerializeField] private AudioClip _memory5FinalImpact;
    [SerializeField] private AudioClip _crowSound;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float _effectsVolume = 0.75f;
    [SerializeField] private float _musicFadeDuration = 0.4f;

    private Coroutine _musicRoutine;

    private void Awake()
    {
        if (_musicSource != null)
        {
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0f;
            _musicSource.Stop();
        }

        if (_effectsSource != null)
        {
            _effectsSource.playOnAwake = false;
            _effectsSource.loop = false;
            _effectsSource.spatialBlend = 0f;
        }
    }

    private void Start()
    {
        PlayExplorationMusic();
    }

    public void PlayExplorationMusic()
    {
        ChangeMusic(_zone31BackgroundMusic);
    }

    public void PlayMemoryMusic(int memoryIndex)
    {
        switch (memoryIndex)
        {
            case 0:
            case 1:
                ChangeMusic(_memory12Music);
                break;
            case 2:
                ChangeMusic(_memory3Music);
                break;
            case 3:
                ChangeMusic(_memory4Music);
                break;
            case 4:
                ChangeMusic(_zone31BackgroundMusic);
                break;
        }
    }

    public void PlayChaseMusic()
    {
        ChangeMusic(_ivyChasingMusic);
    }

    public void StopMusic()
    {
        if (_musicRoutine != null)
        {
            StopCoroutine(_musicRoutine);
            _musicRoutine = null;
        }

        if (_musicSource != null)
            _musicRoutine = StartCoroutine(FadeOutMusic());
    }

    public void PlayGlassShard()
    {
        PlayEffect(_glassShardSound);
    }

    public void PlayFlashbackTransition()
    {
        PlayEffect(_flashbackTransitionSound);
    }

    public void PlayGhostReveal()
    {
        PlayEffect(_memory5GhostReveal);
    }

    public void PlayRage()
    {
        PlayEffect(_memory5Rage);
    }

    public void PlayFinalImpact()
    {
        PlayEffect(_memory5FinalImpact);
    }

    public void PlayCrow()
    {
        PlayEffect(_crowSound);
    }

    private void ChangeMusic(AudioClip clip)
    {
        if (_musicSource == null || clip == null)
            return;

        if (_musicSource.clip == clip && _musicSource.isPlaying)
            return;

        if (_musicRoutine != null)
        {
            StopCoroutine(_musicRoutine);
            _musicRoutine = null;
        }

        _musicRoutine = StartCoroutine(ChangeMusicRoutine(clip));
    }

    private IEnumerator ChangeMusicRoutine(AudioClip nextClip)
    {
        float duration = Mathf.Max(0.01f, _musicFadeDuration);
        float initialVolume = _musicSource.volume;

        if (_musicSource.isPlaying)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(initialVolume, 0f,
                    Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
        }

        _musicSource.Stop();
        _musicSource.clip = nextClip;
        _musicSource.volume = 0f;
        _musicSource.Play();

        float fadeElapsed = 0f;

        while (fadeElapsed < duration)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(0f, _musicVolume,
                Mathf.Clamp01(fadeElapsed / duration));
            yield return null;
        }

        _musicSource.volume = _musicVolume;
        _musicRoutine = null;
    }

    private IEnumerator FadeOutMusic()
    {
        float duration = Mathf.Max(0.01f, _musicFadeDuration);
        float startVolume = _musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f,
                Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        _musicSource.Stop();
        _musicSource.volume = 0f;
        _musicRoutine = null;
    }

    private void PlayEffect(AudioClip clip)
    {
        if (_effectsSource != null && clip != null)
            _effectsSource.PlayOneShot(clip, _effectsVolume);
    }
}

