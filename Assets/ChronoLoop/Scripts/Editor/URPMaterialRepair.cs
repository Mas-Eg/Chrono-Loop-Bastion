#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChronoLoop.Editor
{
    /// <summary>
    /// Creates persistent URP materials and repairs empty or incompatible renderer slots.
    /// Imported GLB assets are left untouched; runtime instances receive the Resources materials.
    /// </summary>
    public static class URPMaterialRepair
    {
        private const string OutputFolder = "Assets/ChronoLoop/Resources/ChronoLoop/Materials";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        private struct MaterialSpec
        {
            public readonly string Name;
            public readonly Color Color;
            public readonly float Metallic;
            public readonly float Smoothness;

            public MaterialSpec(string name, Color color, float metallic = 0f, float smoothness = 0.25f)
            {
                Name = name;
                Color = color;
                Metallic = metallic;
                Smoothness = smoothness;
            }
        }

        private static readonly MaterialSpec[] Specs =
        {
            new MaterialSpec("M_Grass_URP", new Color(0.25f, 0.48f, 0.20f)),
            new MaterialSpec("M_Dirt_URP", new Color(0.39f, 0.27f, 0.17f)),
            new MaterialSpec("M_Road_URP", new Color(0.38f, 0.39f, 0.38f)),
            new MaterialSpec("M_Vegetation_URP", new Color(0.13f, 0.34f, 0.16f)),
            new MaterialSpec("M_Rock_URP", new Color(0.43f, 0.45f, 0.48f), 0.05f, 0.3f),
            new MaterialSpec("M_Tower_URP", new Color(0.48f, 0.31f, 0.17f)),
            new MaterialSpec("M_Citadel_URP", new Color(0.53f, 0.49f, 0.41f), 0.08f, 0.35f),
            new MaterialSpec("M_Hero_URP", new Color(0.55f, 0.62f, 0.68f), 0.2f, 0.45f),
            new MaterialSpec("M_Enemy_URP", new Color(0.39f, 0.22f, 0.16f)),
            new MaterialSpec("M_Default_URP", new Color(0.65f, 0.65f, 0.65f))
        };

        [MenuItem("Chrono-Loop/Create-Repair URP Model Materials")]
        public static void CreateMaterialsAndRepairScene()
        {
            if (!EnsureMaterialAssets())
                return;

            int assigned = RepairRenderersInOpenScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid() && scene.isLoaded)
                EditorSceneManager.MarkSceneDirty(scene);

            EditorUtility.DisplayDialog(
                "Chrono-Loop materials ready",
                "Created/verified " + Specs.Length + " URP material assets in:\n" + OutputFolder +
                "\n\nRenderer slots repaired in the open scene: " + assigned +
                "\n\nSave the scene. Runtime-generated grid tiles will receive these materials automatically the next time you enter Play Mode.",
                "OK");
        }

        public static bool EnsureMaterialAssets()
        {
            Shader shader = Shader.Find(UrpLitShaderName);
            if (shader == null)
            {
                EditorUtility.DisplayDialog(
                    "URP/Lit shader not found",
                    "Universal Render Pipeline/Lit is unavailable. Install/enable Universal RP and assign a URP Render Pipeline Asset in Project Settings > Graphics and Quality, then retry.",
                    "OK");
                return false;
            }

            EnsureFolder(OutputFolder);
            foreach (MaterialSpec spec in Specs)
            {
                string path = OutputFolder + "/" + spec.Name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = shader;
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", spec.Color);
                else if (material.HasProperty("_Color"))
                    material.SetColor("_Color", spec.Color);
                if (material.HasProperty("_Metallic"))
                    material.SetFloat("_Metallic", spec.Metallic);
                if (material.HasProperty("_Smoothness"))
                    material.SetFloat("_Smoothness", spec.Smoothness);

                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return true;
        }

        private static int RepairRenderersInOpenScene()
        {
            Shader urpLit = Shader.Find(UrpLitShaderName);
            int assigned = 0;
            Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                    continue;

                string key = GetMaterialKey(renderer.transform);
                Material fallback = AssetDatabase.LoadAssetAtPath<Material>(OutputFolder + "/" + key + ".mat");
                if (fallback == null)
                    fallback = AssetDatabase.LoadAssetAtPath<Material>(OutputFolder + "/M_Default_URP.mat");
                if (fallback == null)
                    continue;

                Material[] slots = renderer.sharedMaterials;
                if (slots == null || slots.Length == 0)
                    slots = new Material[1];

                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material source = slots[i];
                    if (source == null || source.shader == null || !source.shader.isSupported ||
                        source.shader != urpLit)
                    {
                        slots[i] = fallback;
                        changed = true;
                    }
                }

                if (!changed)
                    continue;

                Undo.RecordObject(renderer, "Assign Chrono-Loop URP material");
                renderer.sharedMaterials = slots;
                EditorUtility.SetDirty(renderer);
                assigned++;
            }

            return assigned;
        }

        private static string GetMaterialKey(Transform current)
        {
            while (current != null)
            {
                string name = current.name.ToLowerInvariant();
                if (name.Contains("grass")) return "M_Grass_URP";
                if (name.Contains("dirt") || name.Contains("swamp") || name.Contains("soil")) return "M_Dirt_URP";
                if (name.Contains("road") || name.Contains("cobble")) return "M_Road_URP";
                if (name.Contains("tree") || name.Contains("pine") || name.Contains("forest")) return "M_Vegetation_URP";
                if (name.Contains("rock") || name.Contains("mountain") || name.Contains("crystal")) return "M_Rock_URP";
                if (name.Contains("tower") || name.Contains("archer")) return "M_Tower_URP";
                if (name.Contains("citadel") || name.Contains("castle")) return "M_Citadel_URP";
                if (name.Contains("hero") || name.Contains("knight")) return "M_Hero_URP";
                if (name.Contains("enemy") || name.Contains("goblin") || name.Contains("raider")) return "M_Enemy_URP";
                current = current.parent;
            }

            return "M_Default_URP";
        }

        private static void EnsureFolder(string folder)
        {
            string current = "Assets";
            foreach (string part in folder.Substring("Assets/".Length).Split('/'))
            {
                string next = current + "/" + part;
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }
    }
}
#endif
