using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EditableStartPanelBuilder
{
    [MenuItem("LWBF/Create Editable Start Panel")]
    private static void CreatePanel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Start Panel","Exit Play Mode first.","OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        MainMenu menu = null;
        foreach (MainMenu candidate in Object.FindObjectsByType<MainMenu>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if (candidate.gameObject.scene == scene) { menu = candidate; break; }

        if (menu == null)
        {
            EditorUtility.DisplayDialog("Start Panel","Open the Menu scene first.","OK");
            return;
        }

        SerializedObject menuData = new SerializedObject(menu);
        SerializedProperty existing = menuData.FindProperty("_startPanel");
        if (existing.objectReferenceValue != null)
        {
            GameObject oldPanel = existing.objectReferenceValue as GameObject;
            if (oldPanel != null)
            {
                Selection.activeGameObject = oldPanel;
                EditorGUIUtility.PingObject(oldPanel);
            }
            EditorUtility.DisplayDialog("Start Panel","The editable panel already exists. Edit it in the Hierarchy; it will not be replaced.","OK");
            return;
        }

        Transform options = FindNamed(scene,"OptionPanelUi");
        Image optionImage = options != null ? options.GetComponent<Image>() : null;
        RectTransform optionRect = options as RectTransform;
        Canvas canvas = optionRect != null ? optionRect.GetComponentInParent<Canvas>(true) : null;
        Button sourceButton = null;
        TMP_Text sourceTitle = null;

        if (options != null)
        {
            foreach (Button button in options.GetComponentsInChildren<Button>(true))
                if (button.name == "BackButton") { sourceButton = button; break; }
            foreach (TMP_Text title in options.GetComponentsInChildren<TMP_Text>(true))
                if (title.text.Trim().ToLowerInvariant() == "options") { sourceTitle = title; break; }
        }

        if (sourceButton == null)
        {
            Transform start = FindNamed(scene,"StartButton");
            if (start != null) sourceButton = start.GetComponent<Button>();
        }
        if (optionImage == null || optionRect == null || canvas == null || sourceButton == null || sourceTitle == null)
        {
            EditorUtility.DisplayDialog("Start Panel","Could not find OptionPanelUi, its Options title, or the BackButton. Keep their original names and try again.","OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Create editable Start Panel");

        GameObject root = new GameObject("StartPanelRoot",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup),typeof(CanvasRenderer),typeof(Image));
        root.layer = canvas.gameObject.layer;
        root.transform.SetParent(canvas.transform,false);
        root.transform.SetAsLastSibling();
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.pivot = new Vector2(.5f,.5f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        Canvas overlayCanvas = root.GetComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = Mathf.Min(32767,canvas.sortingOrder + 200);
        Image dim = root.GetComponent<Image>();
        dim.color = new Color(0f,0f,0f,.65f);
        dim.raycastTarget = true;

        GameObject window = new GameObject("StartPanel",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        window.layer = options.gameObject.layer;
        window.transform.SetParent(root.transform,false);
        RectTransform windowRect = (RectTransform)window.transform;
        CopyRect(optionRect,windowRect);
        CopyImage(optionImage,window.GetComponent<Image>());

        TMP_Text titleText = Object.Instantiate(sourceTitle,window.transform,false);
        titleText.gameObject.name = "Title";
        titleText.text = "Journey";
        titleText.raycastTarget = false;
        CopyRect(sourceTitle.rectTransform,titleText.rectTransform);

        TMP_Text confirmTitle = Object.Instantiate(titleText,window.transform,false);
        confirmTitle.gameObject.name = "ConfirmTitle";
        confirmTitle.text = "New Game";
        confirmTitle.raycastTarget = false;

        RectTransform buttonRect = (RectTransform)sourceButton.transform;
        float h = Mathf.Max(1f,optionRect.rect.height);
        float x = buttonRect.anchoredPosition.x;
        Button continueButton = CreateButton(sourceButton,window.transform,"ContinueButton","Continue",new Vector2(x,h*.155f));
        Button newGameButton = CreateButton(sourceButton,window.transform,"NewGameButton","Start New Game",new Vector2(x,-h*.065f));
        Button backButton = CreateButton(sourceButton,window.transform,"BackButton","Back",new Vector2(x,-h*.278f));

        TMP_Text warning = Object.Instantiate(sourceTitle,window.transform,false);
        warning.gameObject.name = "ConfirmWarning";
        warning.text = "Your previous checkpoint will be erased.";
        warning.raycastTarget = false;
        warning.alignment = TextAlignmentOptions.Center;
        warning.enableAutoSizing = false;
        warning.fontSize = 52f;
        RectTransform warningRect = warning.rectTransform;
        warningRect.anchorMin = warningRect.anchorMax = new Vector2(.5f,.5f);
        warningRect.pivot = new Vector2(.5f,.5f);
        warningRect.localScale = Vector3.one;
        warningRect.anchoredPosition = new Vector2(x,h*.155f);
        warningRect.sizeDelta = new Vector2(Mathf.Max(100,optionRect.rect.width*.75f),h*.17f);
        confirmTitle.gameObject.SetActive(false);
        warning.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(root,"Create editable Start Panel");
        menuData.Update();
        menuData.FindProperty("_startPanel").objectReferenceValue = root;
        menuData.FindProperty("_startPanelTitle").objectReferenceValue = titleText.gameObject;
        menuData.FindProperty("_startPanelConfirmTitle").objectReferenceValue = confirmTitle.gameObject;
        menuData.FindProperty("_startPanelWarning").objectReferenceValue = warning.gameObject;
        menuData.FindProperty("_startContinueButton").objectReferenceValue = continueButton;
        menuData.FindProperty("_startNewGameButton").objectReferenceValue = newGameButton;
        menuData.FindProperty("_startBackButton").objectReferenceValue = backButton;
        menuData.ApplyModifiedProperties();
        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = window;
        EditorGUIUtility.PingObject(window);
        EditorUtility.DisplayDialog("Start Panel","Created under Canvas / StartPanelRoot / StartPanel. Edit the images, RectTransforms and labels, then save the Menu scene. The root is hidden automatically in Play Mode until Start is clicked with a saved game.","OK");
    }

    private static Button CreateButton(Button source,Transform parent,string name,string label,Vector2 position)
    {
        Button button = Object.Instantiate(source,parent,false);
        button.gameObject.name = name;
        button.gameObject.SetActive(true);
        button.onClick = new Button.ButtonClickedEvent();
        RectTransform rect = (RectTransform)button.transform;
        CopyRect((RectTransform)source.transform,rect);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
        rect.anchoredPosition = position;
        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.raycastTarget = false;
            if(label.Length > 10)
            {
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = text.fontSize * .65f;
                text.enableAutoSizing = true;
            }
        }
        return button;
    }

    private static void CopyRect(RectTransform source,RectTransform target)
    {
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition3D = source.anchoredPosition3D;
        target.localRotation = source.localRotation;
        target.localScale = source.localScale;
    }

    private static void CopyImage(Image source,Image target)
    {
        target.sprite = source.sprite;
        target.color = source.color;
        target.material = source.material;
        target.type = source.type;
        target.preserveAspect = source.preserveAspect;
        target.fillCenter = source.fillCenter;
        target.fillMethod = source.fillMethod;
        target.fillAmount = source.fillAmount;
        target.fillOrigin = source.fillOrigin;
        target.fillClockwise = source.fillClockwise;
        target.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
        target.useSpriteMesh = source.useSpriteMesh;
        target.raycastTarget = true;
    }

    private static Transform FindNamed(Scene scene,string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                if (transform.name == name) return transform;
        return null;
    }
}
