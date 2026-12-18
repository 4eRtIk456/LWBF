using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LWBFGoodEnding : MonoBehaviour
{
    public static bool IsActive { get; private set; }
    private Canvas _canvas;
    private Image _fade;
    private const string House = "PhoebeHouseInterior";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        IsActive = false;
    }

    public static void Begin()
    {
        if (IsActive) return;
        IsActive = true;
        SceneEntryState.SetEnteringHouse();
        Canvas canvas = LWBFUI.Canvas("LWBF Good Ending Director", 900);
        DontDestroyOnLoad(canvas.gameObject);
        LWBFGoodEnding director = canvas.gameObject.AddComponent<LWBFGoodEnding>();
        director.StartCoroutine(director.Play());
    }

    private IEnumerator Play()
    {
        Time.timeScale = 1f;
        _canvas = GetComponent<Canvas>();
        _fade = LWBFUI.Image("Epilogue fade", _canvas.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Color.black);
        LWBFUI.Stretch(_fade.rectTransform);
        yield return SceneManager.LoadSceneAsync(House);
        yield return null;
        PhoebeMovement player = FindFirstObjectByType<PhoebeMovement>(FindObjectsInactive.Include);
        GameObject kettle = GameObject.Find("Kettle");
        foreach (PauseMenu menu in FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) menu.enabled = false;
        foreach (QuestUI quest in FindObjectsByType<QuestUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) quest.gameObject.SetActive(false);
        foreach (LanternEnergyUI hud in FindObjectsByType<LanternEnergyUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
        if (player != null)
        {
            player.SetMovementLocked(true);
            player.enabled = false;
            PlayerInput input = player.GetComponent<PlayerInput>();
            if (input != null) input.DeactivateInput();
            LanternAim aim = player.GetComponent<LanternAim>();
            if (aim != null) aim.enabled = false;
            if (kettle != null)
            {
                Vector3 position = kettle.transform.position + Vector3.down * 2.05f;
                position.z = player.transform.position.z;
                player.transform.position = position;
                Rigidbody2D body = player.GetComponent<Rigidbody2D>();
                if (body != null)
                {
                    body.position = position;
                    body.linearVelocity = Vector2.zero;
                    body.simulated = false;
                }
                Physics2D.SyncTransforms();
                Camera camera = Camera.main;
                if (camera != null)
                {
                    NewCameraFollow follow = camera.GetComponent<NewCameraFollow>();
                    if (follow != null) follow.SetTarget(player.transform);
                    camera.transform.position = new Vector3(Mathf.Clamp(position.x, -6f, 6f), Mathf.Clamp(position.y, 2f, 5f), camera.transform.position.z);
                }
            }
            Animator animator = player.GetComponent<Animator>();
            if (animator != null) animator.Play("Idle_Up", 0, 0f);
        }
        if (kettle != null)
        {
            Animator animator = kettle.GetComponent<Animator>();
            if (animator != null) animator.Play("Kettle_Potion", 0, 0f);
        }
        yield return new WaitForSecondsRealtime(.35f);
        yield return LWBFUI.Fade(_fade, 1f, 0f, 1.35f);
        yield return new WaitForSecondsRealtime(.6f);
        DialogueManager dialogue = DialogueManager.Instance;
        if (dialogue != null)
        {
            dialogue.ShowDialogue("Phoebe", "Lunar Leaf, Ghost Mushrooms... and Anima. All three ingredients are here.", PhoebeExpression.Worried);
            yield return new WaitUntil(() => dialogue == null || !dialogue.IsOpen);
            if (dialogue != null)
            {
                dialogue.ShowDialogue("Phoebe", "I wanted a potion to bring you back, Ivy. But some things can't be brought back.", PhoebeExpression.SeriousClosed);
                yield return new WaitUntil(() => dialogue == null || !dialogue.IsOpen);
            }
            if (dialogue != null)
            {
                dialogue.ShowDialogue("Phoebe", "Thank you for your last gift. I'll keep your light alive, one day at a time.", PhoebeExpression.Happy);
                yield return new WaitUntil(() => dialogue == null || !dialogue.IsOpen);
            }
        }
        else yield return new WaitForSecondsRealtime(1.5f);
        yield return new WaitForSecondsRealtime(.7f);
        yield return Credits();
    }

    private IEnumerator Credits()
    {
        CheckpointSaveManager.Instance?.ClearSave();
        yield return LWBFUI.Fade(_fade, 0f, .78f, 1.25f);
        TMP_Text title = LWBFUI.Text("Good ending", _canvas.transform, new Vector2(.5f, .5f), new Vector2(0f, 100f), new Vector2(1700f, 130f), "GOOD ENDING", 80f, LWBFUI.Gold);
        TMP_Text subtitle = LWBFUI.Text("Ending title", _canvas.transform, new Vector2(.5f, .5f), new Vector2(0f, -15f), new Vector2(1700f, 80f), "A LIGHT IN THE DARKNESS", 38f, LWBFUI.Gold);
        TMP_Text skip = LWBFUI.Text("Skip", _canvas.transform, new Vector2(.5f, 0f), new Vector2(0f, 55f), new Vector2(1000f, 60f), "Press SPACE to skip credits", 27f, LWBFUI.Gold);
        title.alpha = subtitle.alpha = skip.alpha = 0f;
        float elapsed = 0f;
        bool skipRequested = false;
        while (elapsed < 3.8f)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .9f));
            title.alpha = subtitle.alpha = skip.alpha = alpha;
            if (elapsed > .35f && SkipPressed()) { skipRequested = true; break; }
            yield return null;
        }
        Destroy(title.gameObject);
        Destroy(subtitle.gameObject);
        if (!skipRequested)
        {
            TMP_Text roll = LWBFUI.Text("Credits roll", _canvas.transform, new Vector2(.5f, 0f), new Vector2(0f, -450f), new Vector2(1600f, 820f),
                "<size=58>Little Witch Big Forest</size>\n\n<size=32>CREATED BY</size>\nKanatkyzy Sabina\nKim Alina\n\n<size=32>ENGINE</size>\nMade with Unity 6.3 LTS\n\n<size=42>Thank you for playing!</size>", 42f, LWBFUI.Gold);
            elapsed = 0f;
            while (elapsed < 19f)
            {
                elapsed += Time.unscaledDeltaTime;
                roll.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-450f, 1510f, Mathf.Clamp01(elapsed / 19f)));
                if (SkipPressed()) break;
                yield return null;
            }
            Destroy(roll.gameObject);
        }
        Destroy(skip.gameObject);
        _fade.transform.SetAsLastSibling();
        yield return LWBFUI.Fade(_fade, .78f, 1f, .65f);
        CheckpointSaveManager.Instance?.ClearSave();
        GameState.StartNewGame();
        IsActive = false;
        yield return SceneManager.LoadSceneAsync("Menu");
        Destroy(gameObject);
    }

    private bool SkipPressed()
    {
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
    }
}
