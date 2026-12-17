using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SfxManager : MonoBehaviour
{
    public static SfxManager Instance { get; private set; }

    [Header("Mailbox")]
    [SerializeField] private AudioClip _mailboxOpen;
    [SerializeField] private AudioClip _mailboxClose;

    [Header("Door")]
    [SerializeField] private AudioClip _doorEnter;
    [SerializeField] private AudioClip _doorExit;

    [Header("Ghost")]
    [SerializeField] private AudioClip _ivyGhost;
    [SerializeField] private AudioClip _ivyTransformationBackground;
    [SerializeField] private AudioClip _ivyBloodSplatter;
    [SerializeField] private AudioClip _phoebeHeartbeat;

    [Header("Zone 2 Sounds")]
    [SerializeField] private AudioClip _lanternBreak;
    [Range(0f, 1f)]
    [SerializeField] private float _lanternBreakVolume = 0.9f;
    [SerializeField] private AudioClip _ingredientPickup;
    [Range(0f, 1f)]
    [SerializeField] private float _ingredientPickupVolume = 0.7f;
    [SerializeField] private AudioClip _ivyDispel;
    [Range(0f, 1f)]
    [SerializeField] private float _ivyDispelVolume = 0.7f;

    [SerializeField] private AudioClip _ivySilhouetteAppear;
    [Range(0f, 1f)]
    [SerializeField] private float _ivySilhouetteAppearVolume = 0.85f;

    private AudioSource _audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
        _audioSource.spatialBlend = 0f;

        DontDestroyOnLoad(gameObject);
    }

    public void PlayMailboxOpen()
    {
        Play(_mailboxOpen);
    }

    public void PlayMailboxClose()
    {
        Play(_mailboxClose);
    }

    public void PlayDoorEnter()
    {
        Play(_doorEnter);
    }

    public void PlayDoorExit()
    {
        Play(_doorExit);
    }

    public void PlayIvyGhost()
    {
        Play(_ivyGhost);
    }

    public void PlayIvyTransformationBackground()
    {
        Play(_ivyTransformationBackground);
    }

    public void PlayIvyBloodSplatter()
    {
        Play(_ivyBloodSplatter);
    }

    public void PlayPhoebeHeartbeat()
    {
        Play(_phoebeHeartbeat);
    }

    public void PlayLanternBreak()
    {
        Play(_lanternBreak, _lanternBreakVolume);
    }

    public void PlayIngredientPickup()
    {
        Play(_ingredientPickup, _ingredientPickupVolume);
    }

    public void PlayIvyDispel()
    {
        Play(_ivyDispel, _ivyDispelVolume);
    }

    public void PlayIvySilhouetteAppear()
    {
        Play(_ivySilhouetteAppear, _ivySilhouetteAppearVolume);
    }

    private void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || _audioSource == null)
        {
            return;
        }

        _audioSource.PlayOneShot(clip, volume);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
