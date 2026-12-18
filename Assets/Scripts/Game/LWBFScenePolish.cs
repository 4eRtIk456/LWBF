using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class LWBFScenePolish : MonoBehaviour
{
    private class Particle { public Image image; public Vector2 position; public float speed, phase, size; }
    private class Glow { public SpriteRenderer renderer; public Color color; public float phase; public SpriteRenderer sparkle; }
    private class Lamp { public Light2D light; public float intensity, phase; }
    private class OutlineSet { public SpriteRenderer source; public SpriteRenderer[] copies; }
    private readonly List<Particle> _particles = new List<Particle>();
    private readonly List<Glow> _glows = new List<Glow>();
    private readonly List<Lamp> _lamps = new List<Lamp>();
    private readonly List<OutlineSet> _outlines = new List<OutlineSet>();
    private Canvas _ambient, _hud;
    private Image _saving;
    private TMP_Text _count;
    private Coroutine _showSave;
    private PhoebeMovement _player;
    private Zone31Encounter _encounter;
    private Zone31VNController _vn;
    private readonly List<Transform> _swayPlants=new List<Transform>();
    private readonly List<Quaternion> _swayBase=new List<Quaternion>();
    private string _scene;
    private AudioSource _uiAudio;
    private AudioClip _hover, _click;
    private Tilemap _water;
    private readonly List<SpriteRenderer> _waterShimmer = new List<SpriteRenderer>();
    private Sprite _pixel;
    private float _waterTick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        if (scene.name!="Menu" && scene.name!="PhoebeHouseInterior" && scene.name!="OutsideScene" &&
            scene.name!="Level1" && scene.name!="Level2" && scene.name!="Level3.1" && scene.name!="Level3.2") return;
        GameObject go=new GameObject("LWBF Scene Polish");
        LWBFScenePolish polish=go.AddComponent<LWBFScenePolish>();
        polish._scene=scene.name;
    }

    private IEnumerator Start()
    {
        _player=FindFirstObjectByType<PhoebeMovement>();
        if(_player!=null)
            gameObject.AddComponent<LWBFLanternFeedback>().Initialize(_player,_scene);
        if(_scene!="Level3.2") BuildAmbient();
        if(_scene!="Menu") BuildHUD();
        if(CheckpointSaveManager.Instance!=null) CheckpointSaveManager.Instance.Saved+=Saved;
        if(_scene=="Menu")
        {
            WireMenuAudio();
            foreach(Settings settings in FindObjectsByType<Settings>(FindObjectsInactive.Include,FindObjectsSortMode.None)) settings.ApplySavedAudio();
#if !UNITY_EDITOR
            if(PlayerPrefs.HasKey("ResolutionWidth") && PlayerPrefs.HasKey("ResolutionHeight"))
                Screen.SetResolution(PlayerPrefs.GetInt("ResolutionWidth"),PlayerPrefs.GetInt("ResolutionHeight"),
                    PlayerPrefs.GetInt("Fullscreen",1)==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
#endif
        }
        if(_scene=="PhoebeHouseInterior")
        {
            foreach(Light2D light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if(light.lightType!=Light2D.LightType.Global && (_player==null || !light.transform.IsChildOf(_player.transform)))
                    _lamps.Add(new Lamp{light=light,intensity=light.intensity,phase=Random.value*6});
            foreach(RecipeBookInteraction item in FindObjectsByType<RecipeBookInteraction>(FindObjectsSortMode.None)) AddOutline(item.transform);
            foreach(LanternPickup item in FindObjectsByType<LanternPickup>(FindObjectsSortMode.None)) AddOutline(item.transform);
        }
        if(_scene=="OutsideScene")
        {
            GameObject plants=GameObject.Find("Plants");
            if(plants!=null) foreach(SpriteRenderer plant in plants.GetComponentsInChildren<SpriteRenderer>())
                if(plant.GetComponent<Collider2D>()==null && _swayPlants.Count<40)
                { _swayPlants.Add(plant.transform); _swayBase.Add(plant.transform.localRotation); }

        }
        if(_scene=="OutsideScene" || _scene=="Level1") BuildWater();
        if(_scene=="Level2")
        {
            foreach(GhostMushroomInteraction mushroom in FindObjectsByType<GhostMushroomInteraction>(FindObjectsSortMode.None))
                AddGlow(mushroom.transform);
        }
        if(_scene=="Level3.1")
        {
            _encounter=FindFirstObjectByType<Zone31Encounter>();
            _vn=FindFirstObjectByType<Zone31VNController>();
            foreach(GlassShard shard in FindObjectsByType<GlassShard>(FindObjectsSortMode.None))AddGlow(shard.transform);
        }
        if(_scene=="Menu" || _scene=="OutsideScene" || _scene=="Level1" || _scene=="Level2" || (_scene=="PhoebeHouseInterior" && GameState.HasFinishedMorningIntro))
        {
            Canvas canvas=LWBFUI.Canvas("Scene reveal",170);
            Image fade=LWBFUI.Image("Fade",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,Color.black);
            LWBFUI.Stretch(fade.rectTransform); fade.raycastTarget=false;
            yield return LWBFUI.Fade(fade,1,0,.8f);
            Destroy(canvas.gameObject);
        }
    }

    private void BuildHUD()
    {
        _hud=LWBFUI.Canvas("Progress feedback",35);
        LWBFCheckpointVisuals visuals=Resources.Load<LWBFCheckpointVisuals>("LWBF/CheckpointVisuals");
        if(visuals!=null && visuals.Icon!=null)
        {
            _saving=LWBFUI.Image("Checkpoint crystal",_hud.transform,new Vector2(1,0),new Vector2(-75,70),new Vector2(90,90),Color.white);
            _saving.sprite=visuals.Icon;
            _saving.preserveAspect=true;
            _saving.gameObject.SetActive(false);
        }
        else Debug.LogWarning("LWBF: Checkpoint crystal sprite is not assigned.");
        if(_scene=="Level3.1")
        {
            Image edge=LWBFUI.Image("Shard counter frame",_hud.transform,new Vector2(1,1),new Vector2(-190,-58),new Vector2(300,74),LWBFUI.Gold);
            LWBFUI.Image("Interior",edge.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(294,68),LWBFUI.Brown);
            _count=LWBFUI.Text("Shards",edge.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(294,68),"SHARDS  0 / 5",29,LWBFUI.Gold);
        }
    }

    private void Saved()
    {
        if(_saving==null)return;
        if(_showSave!=null)StopCoroutine(_showSave);
        _showSave=StartCoroutine(Saving());
    }

    private IEnumerator Saving()
    {
        _saving.color=new Color(1f,1f,1f,1f);
        _saving.rectTransform.localScale=Vector3.one;
        _saving.gameObject.SetActive(true);
        const float blinkDuration=1.2f;
        float elapsed=0f;
        while(elapsed<blinkDuration)
        {
            elapsed+=Time.unscaledDeltaTime;
            float wave=.5f+.5f*Mathf.Cos(Mathf.PI*6f*Mathf.Clamp01(elapsed/blinkDuration));
            _saving.color=new Color(1f,1f,1f,Mathf.Lerp(.25f,1f,wave));
            _saving.rectTransform.localScale=Vector3.one*Mathf.Lerp(.94f,1.07f,wave);
            yield return null;
        }
        elapsed=0f;
        while(elapsed<.35f)
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/.35f);
            _saving.color=new Color(1f,1f,1f,1f-t);
            _saving.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.07f,1f,t);
            yield return null;
        }
        _saving.gameObject.SetActive(false);
        _showSave=null;
    }

    private void BuildAmbient()
    {
        _ambient=LWBFUI.Canvas("Ambient motes",2);
        int count=_scene=="PhoebeHouseInterior"?18:_scene=="Menu"?24:_scene=="OutsideScene"?23:_scene=="Level1"?28:0;
        for(int i=0;i<count;i++)
        {
            float size=Random.Range(3f,8f);
            Color c=_scene=="OutsideScene"?new Color(.67f,.48f,.24f,.35f):_scene=="Level1"?new Color(.83f,.68f,1f,.3f):new Color(1f,.83f,.49f,.27f);
            Image dot=LWBFUI.Image("Mote",_ambient.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(size,size*.65f),c);
            dot.rectTransform.localRotation=Quaternion.Euler(0,0,Random.Range(-40f,40f));
            _particles.Add(new Particle{image=dot,position=new Vector2(Random.Range(-980f,980f),Random.Range(-550f,550f)),speed=Random.Range(8f,30f),phase=Random.Range(0,6.3f),size=size});
        }
    }

    private void WireMenuAudio()
    {
        _uiAudio=gameObject.AddComponent<AudioSource>();
        _uiAudio.playOnAwake=false;
        _hover=Tone("Hover",620,.06f);
        _click=Tone("Click",440,.10f);
        foreach(Button button in FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            EventTrigger trigger=button.GetComponent<EventTrigger>();
            if(trigger==null)trigger=button.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry entry=new EventTrigger.Entry{eventID=EventTriggerType.PointerEnter};
            entry.callback.AddListener(_=>Play(_hover));
            trigger.triggers.Add(entry);
            button.onClick.AddListener(()=>Play(_click));
        }
    }

    private void Play(AudioClip clip)
    {
        if(_uiAudio!=null&&clip!=null)_uiAudio.PlayOneShot(clip,PlayerPrefs.GetFloat("SFXVolume",.7f)*.14f);
    }

    private static AudioClip Tone(string name,float pitch,float seconds)
    {
        const int rate=22050;int n=Mathf.CeilToInt(rate*seconds);
        float[] samples=new float[n];
        for(int i=0;i<n;i++) {float t=i/(float)rate;float envelope=Mathf.Sin(Mathf.PI*i/n);samples[i]=Mathf.Sin(2*Mathf.PI*pitch*t)*envelope*.4f;}
        AudioClip clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(samples,0);return clip;
    }

    private void AddGlow(Transform target)
    {
        SpriteRenderer renderer=target.GetComponentInChildren<SpriteRenderer>();
        if(renderer!=null)
        {
            Texture2D tex=new Texture2D(5,5,TextureFormat.RGBA32,false);
            Color[] pixels=new Color[25];
            for(int j=0;j<5;j++)for(int i=0;i<5;i++)if((i==2||j==2)&&Mathf.Abs(i-2)+Mathf.Abs(j-2)<=2)pixels[j*5+i]=Color.white;
            tex.SetPixels(pixels);tex.Apply();tex.filterMode=FilterMode.Point;
            Sprite spark=Sprite.Create(tex,new Rect(0,0,5,5),new Vector2(.5f,.5f),32f);
            GameObject go=new GameObject("Item shimmer");
            go.transform.SetParent(renderer.transform,false);
            go.transform.localPosition=Vector3.up*.15f;
            SpriteRenderer sparkle=go.AddComponent<SpriteRenderer>();
            sparkle.sprite=spark;sparkle.sortingLayerID=renderer.sortingLayerID;sparkle.sortingOrder=renderer.sortingOrder+1;
            _glows.Add(new Glow{renderer=renderer,color=renderer.color,phase=Random.value*6,sparkle=sparkle});
        }
    }

    private void AddOutline(Transform target)
    {
        SpriteRenderer renderer=target.GetComponentInChildren<SpriteRenderer>();
        if(renderer==null||renderer.sprite==null)return;
        SpriteRenderer[] copies=new SpriteRenderer[4];
        Vector2[] offsets={Vector2.up,Vector2.down,Vector2.left,Vector2.right};
        for(int i=0;i<4;i++)
        {
            GameObject go=new GameObject("Interaction outline");
            go.transform.SetParent(renderer.transform,false);
            float unit=.028f/Mathf.Max(.1f,Mathf.Abs(renderer.transform.lossyScale.x));
            go.transform.localPosition=(Vector3)(offsets[i]*unit);
            SpriteRenderer copy=go.AddComponent<SpriteRenderer>();
            copy.sprite=renderer.sprite;copy.sharedMaterial=renderer.sharedMaterial;copy.sortingLayerID=renderer.sortingLayerID;
            copy.sortingOrder=renderer.sortingOrder-1;copy.color=new Color(1f,.78f,.44f,.75f);copy.enabled=false;copies[i]=copy;
        }
        _outlines.Add(new OutlineSet{source=renderer,copies=copies});
    }

    private void BuildWater()
    {
        foreach(Tilemap map in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            if(map.name.ToLowerInvariant().Contains("water")){_water=map;break;}
        if(_water==null)return;
        Texture2D texture=new Texture2D(4,1,TextureFormat.RGBA32,false);
        texture.SetPixels(new[]{new Color(1,1,1,0),Color.white,Color.white,new Color(1,1,1,0)});texture.Apply();texture.filterMode=FilterMode.Point;
        _pixel=Sprite.Create(texture,new Rect(0,0,4,1),new Vector2(.5f,.5f),16);
        for(int i=0;i<30;i++)
        {
            SpriteRenderer renderer=new GameObject("Water glint").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform);renderer.sprite=_pixel;
            TilemapRenderer tileRenderer=_water.GetComponent<TilemapRenderer>();
            if(tileRenderer!=null){renderer.sortingLayerID=tileRenderer.sortingLayerID;renderer.sortingOrder=tileRenderer.sortingOrder+1;}
            renderer.enabled=false;_waterShimmer.Add(renderer);
        }
    }

    private void UpdateWater()
    {
        if(_water==null||Camera.main==null)return;
        if(Time.time>_waterTick)
        {
            _waterTick=Time.time+.75f;
            Camera camera=Camera.main;
            foreach(SpriteRenderer renderer in _waterShimmer)
            {
                if(renderer.enabled && Random.value>.25f)continue;
                Vector3 p=camera.ViewportToWorldPoint(new Vector3(Random.value,Random.value,Mathf.Abs(camera.transform.position.z)));
                p.z=_water.transform.position.z;
                renderer.enabled=_water.HasTile(_water.WorldToCell(p));
                renderer.transform.position=p;
            }
        }
        for(int i=0;i<_waterShimmer.Count;i++)
            if(_waterShimmer[i].enabled)_waterShimmer[i].color=new Color(.83f,.95f,1,.25f*(.5f+.5f*Mathf.Sin(Time.time*2+i)));
    }

    private void Update()
    {
        float t=Time.unscaledTime;
        float dt=_scene=="Menu"?Time.unscaledDeltaTime:Time.deltaTime;
        foreach(Particle p in _particles)
        {
            p.position+=new Vector2(Mathf.Sin(t*.7f+p.phase)*14+(_scene=="OutsideScene"?22:5),_scene=="OutsideScene"?-p.speed:p.speed*.3f)*dt;
            if(p.position.x>990)p.position.x=-990;
            if(p.position.x< -990)p.position.x=990;
            if(p.position.y>560)p.position.y=-560;
            if(p.position.y< -560)p.position.y=560;
            p.image.rectTransform.anchoredPosition=p.position;
            p.image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t+p.phase)*35);
        }
        foreach(Lamp lamp in _lamps)
            if(lamp.light!=null)lamp.light.intensity=lamp.intensity*(1+.045f*Mathf.Sin(t*5+lamp.phase)+.025f*Mathf.Sin(t*11+lamp.phase));
        foreach(Glow glow in _glows)
            if(glow.renderer!=null && glow.renderer.gameObject.activeInHierarchy)
            {float pulse=.9f+.1f*Mathf.Sin(t*3+glow.phase);glow.renderer.color=new Color(glow.color.r*pulse,glow.color.g*pulse,glow.color.b*pulse,glow.color.a);
                if(glow.sparkle!=null){float alpha=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.5f+glow.phase)),5);glow.sparkle.color=new Color(.9f,.95f,1f,alpha*.8f);}}
        if(_count!=null)
        {
            _count.text="SHARDS  "+GameState.ShardCount+" / 5";
            _count.transform.parent.gameObject.SetActive(GameState.ShardCount<5 && (_vn==null||!_vn.IsPlayingMemory));
        }
        if(_player!=null)
        {
            bool dialogue=DialogueManager.Instance!=null&&DialogueManager.Instance.IsOpen;
            foreach(OutlineSet outline in _outlines)
            {
                if(outline.source==null)continue;
                bool show=outline.source.enabled && !dialogue && Vector2.Distance(_player.transform.position,outline.source.bounds.center)<1.4f;
                foreach(SpriteRenderer copy in outline.copies)
                    if(copy!=null){copy.enabled=show;copy.sprite=outline.source.sprite;copy.sortingOrder=outline.source.sortingOrder-1;}
            }

        }
        for(int i=0;i<_swayPlants.Count;i++)
            if(_swayPlants[i]!=null) _swayPlants[i].localRotation=_swayBase[i]*Quaternion.Euler(0,0,Mathf.Sin(Time.time*1.3f+i*.8f)*2.2f);
        UpdateWater();
    }

    private void OnDestroy()
    {
        if(CheckpointSaveManager.Instance!=null)CheckpointSaveManager.Instance.Saved-=Saved;
        if(_hover!=null)Destroy(_hover);if(_click!=null)Destroy(_click);
        if(_pixel!=null){Destroy(_pixel.texture);Destroy(_pixel);}
    }
}
