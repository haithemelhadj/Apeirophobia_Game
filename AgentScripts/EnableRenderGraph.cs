using UnityEditor;
using UnityEngine;

public static class EnableRenderGraph
{
    // Unity 6.3 uses Render Graph but the upgraded asset can retain the hidden legacy flag.
    public static string Run()
    {
        var asset = AssetDatabase.LoadMainAssetAtPath("Assets/UniversalRenderPipelineGlobalSettings.asset");
        using var settings = new SerializedObject(asset);
        var property = settings.GetIterator();
        while (property.Next(true))
        {
            if (property.name != "m_EnableRenderCompatibilityMode") continue;
            var path = property.propertyPath;
            if (property.boolValue)
            {
                Undo.RecordObject(asset, "Use URP Render Graph");
                property.boolValue = false;
                settings.ApplyModifiedProperties();

            }
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            settings.Update();
            if (settings.FindProperty(path).boolValue) throw new System.Exception("Legacy flag still set");
            return path + " = false";
        }
        throw new System.Exception("Missing Render Graph settings");
    }
}
