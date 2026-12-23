using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class CutsceneLocalizationCheck
{
    private const string CsvPath = "Assets/Localization/A_Boy_and_His_God_Localized.csv";
    private static readonly HashSet<TMP_Text> Pending = new HashSet<TMP_Text>();
    private static readonly HashSet<string> CutsceneNames = new HashSet<string>
    {
        "Cutscene1", "Cutscene2", "Cutscene3Silly", "Ep2Cut1", "EndingReal", "EndingSilly", "JoeyThroneRoom"
    };
    private static readonly Dictionary<string, string> English = new Dictionary<string, string>();
    private static string cachedCsv;

    static CutsceneLocalizationCheck()
    {
        Undo.postprocessModifications += OnTextEdited;
    }

    private static UndoPropertyModification[] OnTextEdited(UndoPropertyModification[] edits)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return edits;

        foreach (var edit in edits)
        {
            var property = edit.currentValue;
            if (property.propertyPath == "m_text" && property.target is TMP_Text text && text.gameObject.scene.IsValid())
                Pending.Add(text);
            else if (property.propertyPath == "localizationKey" && property.target is LocalizedText localized &&
                localized.TryGetComponent<TMP_Text>(out var entry))
                Pending.Add(entry);
        }

        if (Pending.Count > 0)
        {
            EditorApplication.delayCall -= ReportEdits;
            EditorApplication.delayCall += ReportEdits;
        }
        return edits;
    }

    private static void ReportEdits()
    {
        foreach (var text in Pending)
            Report(text);
        Pending.Clear();
    }

    [MenuItem("Tools/Localization/Check Open Cutscenes")]
    private static void CheckOpenCutscenes()
    {
        int issues = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded)
                continue;

            foreach (var root in scene.GetRootGameObjects())
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                    if (Report(text))
                        issues++;
        }
        Debug.Log($"Cutscene localization check found {issues} issue(s) in open scenes.");
    }

    private static bool Report(TMP_Text text)
    {
        string issue = GetIssue(text);
        if (issue == null)
            return false;

        Debug.LogWarning($"[{text.gameObject.scene.name}] {text.name} — {issue}", text);
        return true;
    }

    internal static string GetIssue(TMP_Text text)
    {
        if (text == null || !IsCutsceneText(text.transform) || string.IsNullOrWhiteSpace(text.text))
            return null;
        if (!text.TryGetComponent<LocalizedText>(out var localized))
            return "Cutscene text has no LocalizedText component.";
        string key = new SerializedObject(localized).FindProperty("localizationKey").stringValue.Trim();
        if (key.Length == 0)
            return "Cutscene text has no localization key.";

        RefreshEnglish();
        if (!English.TryGetValue(key, out var expected))
            return $"Localization key {key} is missing from the CSV.";
        return Canonical(text.text) == Canonical(expected)
            ? null
            : $"English text for {key} differs from the CSV. Review the English row and its translations.";
    }

    private static bool IsCutsceneText(Transform item)
    {
        string scene = item.gameObject.scene.name;
        if (CutsceneNames.Contains(scene))
            return true;

        for (Transform parent = item; parent != null; parent = parent.parent)
            if ((scene == "Title" && parent.name == "DramaticTurn_0") ||
                (scene == "Level1" && parent.name == "BikeParked_0") ||
                (scene == "Level5" && parent.name == "SkullItem"))
                return true;
        return false;
    }

    private static void RefreshEnglish()
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvPath);
        string csv = asset != null ? asset.text : "";
        if (string.Equals(cachedCsv, csv, StringComparison.Ordinal))
            return;

        cachedCsv = csv;
        English.Clear();
        foreach (var row in LocalizationManager.ParseCSV(csv).Skip(1))
            if (row.Length >= 2)
                English[row[0].Trim()] = row[1];
    }

    private static string Canonical(string text)
    {
        string lines = text.Replace("\\n", "\n").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        return string.Join("\n", lines.Split('\n').Select(line => line.TrimEnd()));
    }
}

[CustomEditor(typeof(LocalizedText))]
internal sealed class CutsceneLocalizedTextInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var localized = (LocalizedText)target;
        if (localized.TryGetComponent<TMP_Text>(out var text))
        {
            string issue = CutsceneLocalizationCheck.GetIssue(text);
            if (issue != null)
                EditorGUILayout.HelpBox(issue, MessageType.Warning);
        }
    }
}
