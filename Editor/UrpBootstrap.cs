using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sheru.EditorTools
{
    /// <summary>
    /// Ensures a URP pipeline asset exists and is assigned when the project opens.
    /// The URP *package* ships with the project, but without an assigned pipeline asset
    /// Unity falls back to Built-in RP and every URP material renders magenta.
    /// Runs once on project open (InitializeOnLoad) and again before every build.
    /// </summary>
    public static class UrpBootstrap
    {
        private const string SettingsFolder = "Assets/_Game/Settings";
        private const string RendererPath = SettingsFolder + "/SheruRendererData.asset";
        private const string PipelinePath = SettingsFolder + "/SheruURPAsset.asset";

        [InitializeOnLoadMethod]
        private static void AutoRun()
        {
            EditorApplication.delayCall += Ensure;
        }

        public static void Ensure()
        {
            try
            {
                if (!AssetDatabase.IsValidFolder(SettingsFolder))
                    AssetDatabase.CreateFolder("Assets/_Game", "Settings");

                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, RendererPath);
                }

                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline == null)
                {
                    pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();

                    // Wire the renderer list (m_RendererDataList[0]) to our renderer data.
                    var so = new SerializedObject(pipeline);
                    var list = so.FindProperty("m_RendererDataList");
                    if (list != null)
                    {
                        if (list.arraySize == 0) list.arraySize = 1;
                        list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }

                    AssetDatabase.CreateAsset(pipeline, PipelinePath);
                    Debug.Log("[SHERU] Created URP pipeline asset (rendering would otherwise be magenta).");
                }

                if (GraphicsSettings.renderPipelineAsset != pipeline)
                {
                    GraphicsSettings.renderPipelineAsset = pipeline;
                    EditorUtility.SetDirty(pipeline);
                    Debug.Log("[SHERU] Assigned URP pipeline to Graphics Settings.");
                }

                AssetDatabase.SaveAssets();
            }
            catch (System.Exception ex)
            {
                // Never block project open / builds on the render-pipeline nicety.
                Debug.LogWarning("[SHERU] URP bootstrap skipped: " + ex.Message);
            }
        }
    }
}
