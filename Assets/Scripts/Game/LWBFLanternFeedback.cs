using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LWBFLanternFeedback : MonoBehaviour
{
    private LanternEnergy _energy;
    private PhoebeMovement _player;
    private Canvas _canvas;
    private float _pendingDamage;
    private float _pendingAge;
    private Coroutine _flash;
    private SpriteRenderer _visual;
    private Color _original;
    private float _nextHeartbeat;
    private bool _defeated;
    private bool _armed;
    private string _scene;

    public void Initialize(PhoebeMovement player, string scene)
    {
        _player=player; _scene=scene;
        _energy=player.GetComponent<LanternEnergy>();
        if(_energy==null){Destroy(this);return;}
        _visual=player.GetComponent<SpriteRenderer>();
        _canvas=LWBFUI.Canvas("Lantern feedback",45);
        _energy.OnDiscreteEnergyChanged+=Changed;
        StartCoroutine(Arm());
    }

    private IEnumerator Arm()
    {
        yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        _armed=true;
    }

    private void Changed(float amount)
    {
        if (amount<0 && Mathf.Abs(amount)<1f)
        {
            _pendingDamage+=amount;
            return;
        }
        Show(amount);
    }

    private void Show(float amount)
    {
        if(Mathf.Abs(amount)<.5f || _canvas==null || _player==null) return;
        TMP_Text text=LWBFUI.Text("Lantern amount",_canvas.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(180,70),
            (amount>0?"+":"")+Mathf.RoundToInt(amount),40,amount<0?new Color(1,.34f,.4f):new Color(1,.89f,.46f));
        text.outlineWidth=.15f;
        StartCoroutine(Float(text,_player.transform.position));
        if(amount<0 && _scene!="Level3.2" && _visual!=null)
        {
            if(_flash!=null){StopCoroutine(_flash);_visual.color=_original;}
            _flash=StartCoroutine(Flash());
        }
    }

    private IEnumerator Flash()
    {
        _original=_visual.color;
        _visual.color=new Color(1f,.35f,.35f,_original.a);
        yield return new WaitForSeconds(.16f);
        if(_visual!=null)_visual.color=_original;
        _flash=null;
    }

    private IEnumerator Float(TMP_Text text,Vector3 origin)
    {
        Color color=text.color;
        float elapsed=0;
        while(text!=null && elapsed<.85f)
        {
            elapsed+=Time.unscaledDeltaTime;
            Camera camera=Camera.main;
            if(camera!=null)
            {
                Vector3 screen=camera.WorldToScreenPoint(origin+Vector3.up*(.6f+elapsed*1.2f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_canvas.transform,screen,null,out Vector2 local);
                text.rectTransform.anchoredPosition=local;
            }
            color.a=1-Mathf.SmoothStep(0,1,elapsed/.85f); text.color=color;
            yield return null;
        }
        if(text!=null)Destroy(text.gameObject);
    }

    private void Update()
    {
        if(_energy==null || !_armed || Time.timeScale<=0) return;
        if(_pendingDamage<0)
        {
            _pendingAge+=Time.deltaTime;
            if(_pendingAge>=.7f || _pendingDamage<=-5f)
            {
                Show(_pendingDamage);_pendingAge=0;_pendingDamage=0;
            }
        }
        if(_scene=="Level2" && GameState.Zone2IntroSeen && GameState.GhostMushroomCount<3)
        {
            if(_energy.NormalizedEnergy<.2f && _energy.CurrentEnergy>0 && Time.unscaledTime>=_nextHeartbeat)
            {
                _nextHeartbeat=Time.unscaledTime+2.5f;
                SfxManager.Instance?.PlayPhoebeHeartbeat();
            }
            if(_energy.CurrentEnergy<=0 && !_defeated)
            {
                if(DialogueManager.Instance!=null && DialogueManager.Instance.IsOpen)return;
                StartCoroutine(Defeat());
            }
        }
    }

    private IEnumerator Defeat()
    {
        _defeated=true;
        _player.SetMovementLocked(true);
        _player.TryPutAwayLantern();
        PauseMenu pause=FindFirstObjectByType<PauseMenu>();
        if(pause!=null){pause.ResumeGame();pause.enabled=false;}
        IvySpawnManager spawner=FindFirstObjectByType<IvySpawnManager>();
        if(spawner!=null)spawner.enabled=false;
        IvyForestEnemy approaching=null;
        foreach(IvyForestEnemy ivy in FindObjectsByType<IvyForestEnemy>(FindObjectsSortMode.None)){ivy.enabled=false; if(approaching==null) approaching=ivy;}
        if(approaching==null&&spawner!=null)approaching=spawner.CreateDefeatIvy(_player.transform.position+Vector3.up*3f);
        LanternAim aim=_player.GetComponent<LanternAim>();
        if(aim!=null)aim.enabled=false;
        Canvas canvas=LWBFUI.Canvas("Lantern extinguished",250);
        Image fade=LWBFUI.Image("Darkness",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,new Color(0,0,0,0));
        LWBFUI.Stretch(fade.rectTransform);fade.raycastTarget=true;
        float elapsed=0;
        Vector3 start=approaching!=null?approaching.transform.position:Vector3.zero;
        Vector3 end=_player.transform.position+Vector3.up*.65f;
        while(elapsed<1.4f)
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/1.4f);
            if(approaching!=null)approaching.transform.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t));
            fade.color=new Color(0,0,0,Mathf.SmoothStep(0,.95f,t));
            yield return null;
        }
        Time.timeScale=0;
        RectTransform panel=LWBFUI.Panel(canvas,new Vector2(740,380));
        LWBFUI.Text("Title",panel,new Vector2(.5f,.5f),new Vector2(0,112),new Vector2(680,64),"THE LIGHT HAS FADED",42,LWBFUI.Gold);
        LWBFUI.Text("Line",panel,new Vector2(.5f,.5f),new Vector2(0,35),new Vector2(680,80),"Ivy: The forest will keep your light, just as it kept mine.",29,LWBFUI.Gold);
        LWBFUI.Button(panel,new Vector2(0,-70),new Vector2(400,65),"Try Again",()=>{Time.timeScale=1;if(CheckpointSaveManager.Instance!=null&&CheckpointSaveManager.Instance.HasSave)CheckpointSaveManager.Instance.LoadSavedScene();else UnityEngine.SceneManagement.SceneManager.LoadScene("Level2");});
        LWBFUI.Button(panel,new Vector2(0,-145),new Vector2(400,65),"Main Menu",()=>{Time.timeScale=1;UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");});
    }

    private void OnDestroy()
    {
        if(_energy!=null)_energy.OnDiscreteEnergyChanged-=Changed;
    }
}
