using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class LWBFUI
{
    public static readonly Color Gold = new Color(0.965f,0.78f,0.54f);
    public static readonly Color Brown = new Color(0.184f,0.078f,0.078f,0.97f);

    public static Canvas Canvas(string name, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public static Image Image(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        Image img = Rect(name,parent,anchor,pos,size).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
    }

    private static TMP_FontAsset _font;
    public static TMP_FontAsset Font()
    {
        if(_font!=null)return _font;
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if (text.font != null && text.font.name.ToLowerInvariant().Contains("alagard")) return _font=text.font;
        TMP_Text other = UnityEngine.Object.FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);
        return _font=other != null && other.font!=null ? other.font : TMP_Settings.defaultFontAsset;
    }

    public static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string value, float fontSize, Color color)
    {
        TMP_Text t = Rect(name,parent,anchor,pos,size).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font();
        t.text=value; t.fontSize=fontSize; t.color=color; t.alignment=TextAlignmentOptions.Center;
        t.raycastTarget=false;
        return t;
    }

    public static Button Button(Transform parent, Vector2 pos, Vector2 size, string label, Action action)
    {
        Image box=Image(label,parent,new Vector2(.5f,.5f),pos,size,Gold);
        box.raycastTarget=true;
        Image center=Image("Interior",box.transform,new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(5,5),Brown);
        Button button=box.gameObject.AddComponent<Button>();
        button.targetGraphic=center;
        ColorBlock colors=button.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1f,.81f,.64f);
        colors.pressedColor=new Color(.7f,.55f,.45f); button.colors=colors;
        Text("Label",box.transform,new Vector2(.5f,.5f),Vector2.zero,size,label,32,Gold);
        button.onClick.AddListener(()=>action());
        return button;
    }

    public static RectTransform Panel(Canvas canvas, Vector2 size)
    {
        Image dim=Image("Dark overlay",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,new Color(0,0,0,.65f));
        Stretch(dim.rectTransform); dim.raycastTarget=true;
        Image edge=Image("Panel frame",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,size,Gold);
        Image inner=Image("Panel",edge.transform,new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(5,5),Brown);
        return inner.rectTransform;
    }

    public static IEnumerator Fade(Image image,float from,float to,float seconds)
    {
        float elapsed=0f;
        Color c=image.color;
        while(elapsed<seconds && image!=null)
        {
            elapsed+=Time.unscaledDeltaTime;
            c.a=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/seconds)));
            image.color=c; yield return null;
        }
        if(image!=null){c.a=to;image.color=c;}
    }
}
