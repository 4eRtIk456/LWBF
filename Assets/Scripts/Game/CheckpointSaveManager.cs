using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class CheckpointSaveManager : MonoBehaviour
{
    [Serializable]
    private class SaveData
    {
        public int version = 2;
        public string scene;
        public Vector3 position;
        public float energy;
        public GameState.Progress progress;
    }

    private const string Key = "LWBF.Checkpoint.v2";
    private const string MemoriesKey = "LWBF.SeenMemories.v2";
    public static CheckpointSaveManager Instance { get; private set; }
    public event Action Saved;
    private SaveData _pending;
    private Coroutine _autosave;
    private Vector3? _requestedPosition;
    private bool _restoring;
    private bool _bossReady;
    private int _seenMemories;
    public static bool Restoring => Instance != null && Instance._restoring;
    public static bool BossRetry => Restoring && Instance._pending != null && Instance._pending.scene == "Level3.2";
    public bool HasSave => Read() != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSingleton() { Instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("LWBF Checkpoint Manager").AddComponent<CheckpointSaveManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _seenMemories = PlayerPrefs.GetInt(MemoriesKey, 0);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameState.OnStateChanged -= OnProgress;
        Instance = null;
    }

    private SaveData Read()
    {
        try
        {
            if (!PlayerPrefs.HasKey(Key)) return null;
            SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
            return data != null && data.version == 2 && data.progress != null &&
                !string.IsNullOrEmpty(data.scene) && data.scene != "Menu" &&
                Application.CanStreamedLevelBeLoaded(data.scene) ? data : null;
        }
        catch (Exception) { return null; }
    }

    public void NewGame()
    {
        ClearSave();
        GameState.StartNewGame();
        Time.timeScale = 1f;
        SceneManager.LoadScene("PhoebeHouseInterior");
    }

    public void LoadSavedScene()
    {
        SaveData data = Read();
        if (data == null) return;
        if (_autosave != null) StopCoroutine(_autosave);
        _autosave = null;
        _pending = data;
        _restoring = true;
        GameState.RestoreProgress(data.progress);
        Time.timeScale = 1f;
        SceneManager.LoadScene(data.scene);
    }

    public void ClearSave()
    {
        if (_autosave != null) StopCoroutine(_autosave);
        _autosave = null;
        _pending = null;
        _requestedPosition = null;
        _restoring = false;
        _bossReady = false;
        _seenMemories = 0;
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey(MemoriesKey);
        foreach (string key in new[]{"Checkpoint.HasSave","Checkpoint.Scene","Checkpoint.X","Checkpoint.Y","Checkpoint.Z","Checkpoint.LanternEnergy"})
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    public bool HasSeenMemory(int index) => index >= 0 && index < 5 && (_seenMemories & (1 << index)) != 0;

    public void MarkMemorySeen(int index)
    {
        if (LWBFGoodEnding.IsActive || index < 0 || index >= 5) return;
        _seenMemories |= 1 << index;
        PlayerPrefs.SetInt(MemoriesKey, _seenMemories);
        PlayerPrefs.Save();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_autosave != null) StopCoroutine(_autosave);
        _autosave = null;
        _bossReady = false;
        _requestedPosition=null;
        GameState.OnStateChanged -= OnProgress;
        GameState.OnStateChanged += OnProgress;
        if (scene.name == "Menu" || LWBFGoodEnding.IsActive) return;
        if (_restoring && _pending != null && scene.name == _pending.scene)
        {
            StartCoroutine(RestoreAfterStart(_pending));
            return;
        }
        _pending = null;
        _restoring = false;
        if (scene.name != "Level3.2") RequestAutosave();
    }

    private IEnumerator RestoreAfterStart(SaveData data)
    {
        yield return null;
        PhoebeMovement player = FindFirstObjectByType<PhoebeMovement>();
        if (player != null && data.scene != "Level3.2")
        {
            Vector3 position = data.position;
            position.z = player.transform.position.z;
            player.transform.position = position;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
            LanternEnergy energy = player.GetComponent<LanternEnergy>();
            if (energy != null) energy.ApplySavedEnergy(data.energy);
            Physics2D.SyncTransforms();
        }
        if (data.scene != "Level3.2")
        {
            _pending = null;
            _restoring = false;
        }
    }

    public void SaveBossStart()
    {
        _pending = null;
        _restoring = false;
        _bossReady = true;
        PhoebeMovement player = FindFirstObjectByType<PhoebeMovement>();
        if (player != null) SaveCheckpoint(player.transform.position);
    }

    private void OnProgress()
    {
        if (_restoring || LWBFGoodEnding.IsActive) return;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Level3.1" || scene == "Level3.2" || scene == "Menu") return;
        if (scene == "Level2" && GameState.GhostMushroomCount == 3) return;
        RequestAutosave();
    }

    public void RequestAutosaveAt(Vector3 position)
    {
        _requestedPosition=position;
        ScheduleAutosave();
    }

    public void RequestAutosave()
    {
        _requestedPosition=null;
        ScheduleAutosave();
    }

    private void ScheduleAutosave()
    {
        if (_restoring || LWBFGoodEnding.IsActive) return;
        if (_autosave != null) StopCoroutine(_autosave);
        _autosave = StartCoroutine(WaitForSafePoint());
    }

    private IEnumerator WaitForSafePoint()
    {
        string scene = SceneManager.GetActiveScene().name;
        yield return null;
        yield return new WaitForSecondsRealtime(0.25f);
        while (SceneManager.GetActiveScene().name == scene)
        {
            PhoebeMovement player = FindFirstObjectByType<PhoebeMovement>();
            bool dialogue = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
            Zone31Encounter encounter = FindFirstObjectByType<Zone31Encounter>();
            bool safe = player != null && player.enabled && !player.IsMovementLocked && !dialogue &&
                (encounter == null || encounter.CanCollectShard) && Time.timeScale > 0f;
            if (scene == "PhoebeHouseInterior" && !GameState.HasFinishedMorningIntro) safe = false;
            if (scene == "Level2")
            {
                LanternEnergy energy=player!=null?player.GetComponent<LanternEnergy>():null;
                if (!GameState.Zone2IntroSeen || GameState.GhostMushroomCount == 3 || energy==null || energy.NormalizedEnergy<.2f) safe=false;
                if(player!=null) foreach(IvyForestEnemy ivy in FindObjectsByType<IvyForestEnemy>(FindObjectsSortMode.None))
                    if(Vector2.Distance(ivy.transform.position, player.transform.position)<3f)safe=false;
            }
            if (scene == "Level3.1" && !GameState.Zone31IntroSeen) safe = false;
            if (safe)
            {
                Vector3 position=_requestedPosition??player.transform.position;
                position.z=player.transform.position.z;
                _requestedPosition=null;
                SaveCheckpoint(position);
                break;
            }
            yield return null;
        }
        _autosave = null;
    }

    public void SaveCheckpoint(Vector3 position)
    {
        if (_restoring || LWBFGoodEnding.IsActive) return;
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "Menu" || (scene == "Level3.2" && !_bossReady)) return;
        LanternEnergy energy = FindFirstObjectByType<LanternEnergy>();
        float charge = energy != null ? energy.CurrentEnergy : 100f;
        if (scene == "Level2" && (charge <= 0f || GameState.GhostMushroomCount == 3)) return;
        if (scene == "Level3.2") charge = 100f;
        SaveData data = new SaveData
        {
            scene = scene, position = position, energy = charge,
            progress = GameState.CaptureProgress()
        };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        Saved?.Invoke();
    }
}
