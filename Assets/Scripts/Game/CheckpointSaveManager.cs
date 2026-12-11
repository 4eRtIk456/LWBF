using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class CheckpointSaveManager : MonoBehaviour
{
    public static CheckpointSaveManager Instance { get; private set; }

    public event Action Saved;

    private const string _hasSaveKey = "Checkpoint.HasSave";
    private const string _sceneKey = "Checkpoint.Scene";
    private const string _xKey = "Checkpoint.X";
    private const string _yKey = "Checkpoint.Y";
    private const string _zKey = "Checkpoint.Z";
    private const string _lanternEnergyKey = "Checkpoint.LanternEnergy";

    public bool HasSave => PlayerPrefs.GetInt(_hasSaveKey, 0) == 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    public void SaveCheckpoint(Vector3 position)
    {
        PlayerPrefs.SetInt(_hasSaveKey, 1);
        PlayerPrefs.SetString(_sceneKey, SceneManager.GetActiveScene().name);
        PlayerPrefs.SetFloat(_xKey, position.x);
        PlayerPrefs.SetFloat(_yKey, position.y);
        PlayerPrefs.SetFloat(_zKey, position.z);

        LanternEnergy lanternEnergy = FindFirstObjectByType<LanternEnergy>();

        if (lanternEnergy != null)
        {
            PlayerPrefs.SetFloat(_lanternEnergyKey, lanternEnergy.CurrentEnergy);
        }

        PlayerPrefs.Save();

        Saved?.Invoke();
    }

    public void LoadSavedScene()
    {
        if (!HasSave)
        {
            return;
        }

        string sceneName = PlayerPrefs.GetString(_sceneKey, string.Empty);

        if (string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    public void ClearSave()
    {
        PlayerPrefs.DeleteKey(_hasSaveKey);
        PlayerPrefs.DeleteKey(_sceneKey);
        PlayerPrefs.DeleteKey(_xKey);
        PlayerPrefs.DeleteKey(_yKey);
        PlayerPrefs.DeleteKey(_zKey);
        PlayerPrefs.DeleteKey(_lanternEnergyKey);
        PlayerPrefs.Save();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!HasSave)
        {
            return;
        }

        string savedScene = PlayerPrefs.GetString(_sceneKey, string.Empty);

        if (scene.name != savedScene)
        {
            return;
        }

        StartCoroutine(ApplyCheckpointNextFrame());
    }

    private IEnumerator ApplyCheckpointNextFrame()
    {
        yield return null;

        PhoebeMovement phoebe = FindFirstObjectByType<PhoebeMovement>();

        if (phoebe == null)
        {
            yield break;
        }

        Vector3 savedPosition = new Vector3(
            PlayerPrefs.GetFloat(_xKey, phoebe.transform.position.x),
            PlayerPrefs.GetFloat(_yKey, phoebe.transform.position.y),
            PlayerPrefs.GetFloat(_zKey, phoebe.transform.position.z)
        );

        phoebe.transform.position = savedPosition;

        Rigidbody2D rb = phoebe.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.position = new Vector2(savedPosition.x, savedPosition.y);
            rb.linearVelocity = Vector2.zero;
        }

        LanternEnergy lanternEnergy = phoebe.GetComponent<LanternEnergy>();

        if (lanternEnergy != null && PlayerPrefs.HasKey(_lanternEnergyKey))
        {
            lanternEnergy.ApplySavedEnergy(PlayerPrefs.GetFloat(_lanternEnergyKey));
        }
    }
}