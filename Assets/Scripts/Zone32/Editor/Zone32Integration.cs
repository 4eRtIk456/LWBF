using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Zone32Integration
{
    private const string _scene = "Assets/Scenes/Level3.2.unity";
    private const string _cutscene = "Assets/Scripts/Zone31/Zone31Cutscene.cs";

    [MenuItem("LWBF/Zone 3.2/1. Register scene in Build Settings")]
    private static void RegisterScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(_scene) == null)
        {
            EditorUtility.DisplayDialog("Zone 3.2", "Level3.2.unity was not imported.", "OK");
            return;
        }
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int index = scenes.FindIndex(s => s.path == _scene);
        if (index >= 0)
            scenes[index] = new EditorBuildSettingsScene(_scene, true);
        else
            scenes.Add(new EditorBuildSettingsScene(_scene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("LWBF: Level3.2 registered in the scene list. If using a custom Build Profile, also check its scene list.");
    }

    [MenuItem("LWBF/Zone 3.2/2. Connect after Memory 5")]
    private static void ConnectMemory5()
    {
        if (!File.Exists(_cutscene))
        {
            EditorUtility.DisplayDialog("Zone 3.2", "Zone31Cutscene.cs was not found.", "OK");
            return;
        }
        string original = File.ReadAllText(_cutscene);
        if (original.Contains("LoadScene(\"Level3.2\")"))
        {
            RegisterScene();
            EditorUtility.DisplayDialog("Zone 3.2", "The transition already exists.", "OK");
            return;
        }
        string anchor = @"(?<block>else\s+if\s*\(_phoebeMovement\s*!=\s*null\)\s*\{\s*_phoebeMovement\.enabled\s*=\s*false;\s*\})(?<ending>\s*\}\s*\}\s*)\z";
        Match match = Regex.Match(original, anchor);
        if (!match.Success)
        {
            EditorUtility.DisplayDialog("Zone 3.2", "The Memory 5 script differs from the supplied snapshot. Nothing was overwritten. Add the transition manually after PlayMemory finishes, or ask for a merge.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Connect final battle", "This adds Level3.2 to the scene list and adds a scene-load block after Memory 5 in Zone31Cutscene.cs. A backup will be kept outside Assets. No other script or scene is modified.", "Connect", "Cancel"))
            return;
        RegisterScene();
        string backup = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Zone31Cutscene.before-zone32.cs.txt");
        if (!File.Exists(backup))
            File.WriteAllText(backup, original, new UTF8Encoding(false));
        string newline = original.Contains("\r\n") ? "\r\n" : "\n";
        string addition = string.Join(newline, new[] { "", "", "        if (index >= 4)", "        {", "            if (_blackFadeGroup != null)", "                _blackFadeGroup.alpha = 1f;", "            if (Application.CanStreamedLevelBeLoaded(\"Level3.2\"))", "                UnityEngine.SceneManagement.SceneManager.LoadScene(\"Level3.2\");", "            else", "                Debug.LogError(\"Register Level3.2 in Build Settings.\");", "        }" });
        string result = original.Substring(0, match.Groups["block"].Index + match.Groups["block"].Length) + addition + match.Groups["ending"].Value;
        File.WriteAllText(_cutscene, result, new UTF8Encoding(false));
        AssetDatabase.Refresh();
        Debug.Log("LWBF: Memory 5 connected to Level3.2. Backup: " + backup);
    }

    [MenuItem("LWBF/Zone 3.2/3. Open final battle scene")]
    private static void OpenScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(_scene);
    }
}
