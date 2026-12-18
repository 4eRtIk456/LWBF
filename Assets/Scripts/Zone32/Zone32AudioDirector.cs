using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class Zone32AudioDirector : MonoBehaviour
{
    [SerializeField] private AudioClip _bossMusic;
    [SerializeField] private AudioClip _goodMusic;
    [SerializeField] private AudioClip _badMusic;
    [SerializeField] private AudioClip _attack;
    [SerializeField] private AudioClip _hit;
    [SerializeField] private AudioClip _collect;
    [SerializeField] private AudioClip _transform;
    [SerializeField] private AudioClip _whisperWind;
    [SerializeField] private AudioClip _curseCharge;
    [SerializeField] private AudioClip _purificationChime;
    [SerializeField] private AudioClip _heartbeat;
    [SerializeField] private AudioClip _morningBirds;
    [SerializeField] private AudioMixerGroup _musicMixer;
    [SerializeField] private AudioMixerGroup _sfxMixer;
    private AudioSource _music;
    private AudioSource _musicNext;
    private AudioSource _sfx;
    private AudioSource _ambience;
    private AudioSource _pulse;
    private AudioSource _curse;
    private AudioSource _birds;
    private bool _defeatPulse;
    private Coroutine _musicFade;
    private Coroutine _ambienceFade;
    private float _pulseVolume;
    private bool _heartbeatWanted;
    private bool _paused;
    private bool _ambientWanted;
    private const float MusicVolume = 0.45f;

    private void Awake()
    {
        _music = Source(_musicMixer, true);
        _music.volume = MusicVolume;
        _musicNext = Source(_musicMixer, true);
        _musicNext.volume = 0f;
        _sfx = Source(_sfxMixer, false);
        _ambience = Source(_sfxMixer, true);
        _ambience.volume = 0f;
        _pulse = Source(_sfxMixer, true);
        _pulse.volume = 0f;
        _curse = Source(_sfxMixer, false);
        _birds = Source(_sfxMixer, true);
        _birds.volume = 0f;
    }

    private AudioSource Source(AudioMixerGroup mixer, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = mixer;
        return source;
    }

    public void PlayBoss()
    {
        PlayImmediate(_bossMusic);
        _ambientWanted = true;
        if (_whisperWind != null)
        {
            _ambience.clip = _whisperWind;
            _ambience.volume = 0.17f;
            _ambience.Play();
        }
    }

    public void PlayGood()
    {
        EndBattleAudio();
        if (_musicFade != null)
            StopCoroutine(_musicFade);
        _musicFade = StartCoroutine(Crossfade(_goodMusic, 2.1f));
    }

    public void PlayBad()
    {
        EndBattleAudio(true);
        PlayImmediate(_badMusic);
    }

    public void BeginMorning()
    {
        if (_morningBirds != null && !_birds.isPlaying)
            StartCoroutine(MorningFade());
    }

    private IEnumerator MorningFade()
    {
        _birds.clip = _morningBirds;
        _birds.volume = 0f;
        _birds.Play();
        float elapsed = 0f;
        while (elapsed < 2.8f)
        {
            elapsed += Time.unscaledDeltaTime;
            _birds.volume = Mathf.Lerp(0f, 0.38f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 2.8f)));
            yield return null;
        }
        _birds.volume = 0.38f;
    }

    public IEnumerator FadeBadEnding(float duration)
    {
        float startPulse = _pulse.volume;
        float startMusic = _music.volume;
        float startPitch = _pulse.pitch;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _pulse.volume = Mathf.Lerp(startPulse, 0f, t);
            _pulse.pitch = Mathf.Lerp(startPitch, 0.62f, t);
            _music.volume = Mathf.Lerp(startMusic, 0f, t);
            yield return null;
        }
        _pulse.Stop();
        _music.Stop();
        _pulse.volume = 0f;
        _music.volume = 0f;
        _pulse.pitch = 1f;
        _heartbeatWanted = false;
        _pulseVolume = 0f;
        _defeatPulse = false;
    }

    public void PlayAttack() => PlaySound(_attack, 0.25f);
    public void PlayHit() => PlaySound(_hit, 0.65f);
    public void PlayCollect() => PlaySound(_collect, 0.8f);
    public void PlayTransform() => PlaySound(_transform, 0.8f);
    public void PlayPurification() => PlaySound(_purificationChime != null ? _purificationChime : _transform, 0.62f);

    public void PlayCurseCharge(float duration)
    {
        if (_curseCharge == null)
            return;
        _curse.Stop();
        _curse.clip = _curseCharge;
        _curse.pitch = _curseCharge.length / Mathf.Max(0.1f, duration);
        _curse.volume = 0.52f;
        _curse.Play();
    }

    public void StopCurseCharge()
    {
        if (_curse != null)
            _curse.Stop();
    }

    public void SetLowLantern(float current, float maximum)
    {
        float ratio = maximum > 0f ? current / maximum : 1f;
        _heartbeatWanted = ratio > 0f && ratio < 0.20f && _heartbeat != null;
        _pulseVolume = _heartbeatWanted ? Mathf.Lerp(0.25f, 0.56f, 1f - ratio / 0.20f) : 0f;
        if (_heartbeatWanted && _pulse.clip != _heartbeat)
            _pulse.clip = _heartbeat;
    }

    public void EndBattleAudio(bool preserveDefeatPulse = false)
    {
        _defeatPulse = preserveDefeatPulse && _heartbeat != null;
        _heartbeatWanted = _defeatPulse;
        _pulseVolume = 0f;
        if (_defeatPulse)
        {
            _pulse.clip = _heartbeat;
            _pulse.pitch = 1f;
            _pulse.volume = 0.50f;
            if (!_pulse.isPlaying)
                _pulse.Play();
        }
        else
        {
            _pulse.Stop();
            _pulse.volume = 0f;
        }
        _ambientWanted = false;
        StopCurseCharge();
        if (_ambienceFade == null && _ambience != null && _ambience.isPlaying)
            _ambienceFade = StartCoroutine(FadeAmbience());
    }

    private IEnumerator FadeAmbience()
    {
        float start = _ambience.volume;
        float time = 0f;
        while (time < 0.9f)
        {
            time += Time.unscaledDeltaTime;
            _ambience.volume = Mathf.Lerp(start, 0f, Mathf.Clamp01(time / 0.9f));
            yield return null;
        }
        _ambience.Stop();
        _ambience.volume = 0f;
        _ambienceFade = null;
    }

    private void PlayImmediate(AudioClip clip)
    {
        if (_musicFade != null)
        {
            StopCoroutine(_musicFade);
            _musicFade = null;
        }
        _musicNext.Stop();
        _music.Stop();
        _music.volume = MusicVolume;
        if (clip == null)
            return;
        _music.clip = clip;
        _music.Play();
    }

    private IEnumerator Crossfade(AudioClip next, float duration)
    {
        if (next == null)
        {
            _musicFade = null;
            yield break;
        }
        _musicNext.Stop();
        _musicNext.clip = next;
        _musicNext.volume = 0f;
        _musicNext.Play();
        float startVolume = _music.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _music.volume = Mathf.Lerp(startVolume, 0f, t);
            _musicNext.volume = Mathf.Lerp(0f, MusicVolume, t);
            yield return null;
        }
        _music.Stop();
        _music.volume = 0f;
        _musicNext.volume = MusicVolume;
        AudioSource previous = _music;
        _music = _musicNext;
        _musicNext = previous;
        _musicFade = null;
    }

    private void Update()
    {
        bool paused = Time.timeScale <= 0f;
        if (paused != _paused)
        {
            _paused = paused;
            if (_paused)
            {
                _ambience.Pause();
                _pulse.Pause();
                _curse.Pause();
                _birds.Pause();
            }
            else
            {
                if (_ambientWanted)
                    _ambience.UnPause();
                if (_heartbeatWanted)
                    _pulse.UnPause();
                _curse.UnPause();
                _birds.UnPause();
            }
        }
        if (_paused || _defeatPulse)
            return;
        if (_heartbeatWanted && !_pulse.isPlaying)
            _pulse.Play();
        _pulse.volume = Mathf.MoveTowards(_pulse.volume, _pulseVolume, Time.deltaTime * 1.8f);
        if (!_heartbeatWanted && _pulse.volume <= 0.001f && _pulse.isPlaying)
            _pulse.Stop();
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null)
            _sfx.PlayOneShot(clip, volume);
    }
}
