using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop
{
    /// <summary>
    /// Assigns a real URP material to imported model instances whose GLB renderers
    /// have empty material slots. Materials are project assets under Resources.
    /// </summary>
    public static class ModelMaterialBinder
    {
        private const string ResourceFolder = "ChronoLoop/Materials/";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static void Apply(GameObject modelInstance, string modelOrRole)
        {
            if (modelInstance == null)
                return;

            string key = GetMaterialKey(modelOrRole);
            Material fallback = GetMaterial(key);
            if (fallback == null)
            {
                Debug.LogError("ModelMaterialBinder: missing material resource '" + ResourceFolder + key + "'. Run Chrono-Loop > Create/Repair URP Model Materials in the Editor.", modelInstance);
                return;
            }

            Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                    continue;

                Material[] slots = renderer.sharedMaterials;
                if (slots == null || slots.Length == 0)
                    slots = new Material[1];

                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material current = slots[i];
                    if (current == null || current.shader == null ||
                        !current.shader.isSupported || current.shader.name != UrpLitShaderName)
                    {
                        slots[i] = fallback;
                        changed = true;
                    }
                }

                if (changed)
                    renderer.sharedMaterials = slots;
            }
        }

        /// <summary>Assigns the role's material to every renderer, replacing whatever the object had.</summary>
        public static void ApplyForced(GameObject instance, string role)
        {
            if (instance == null) return;
            Material material = GetMaterial(GetMaterialKey(role));
            if (material == null) return;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                if (renderer != null) renderer.sharedMaterial = material;
        }

        private static Material GetMaterial(string key)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Material material = Resources.Load<Material>(ResourceFolder + key);
            if (material != null)
                Cache[key] = material;

            return material;
        }

        private static string GetMaterialKey(string value)
        {
            string name = (value ?? string.Empty).ToLowerInvariant();
            if (name.Contains("grass")) return "M_Grass_URP";
            if (name.Contains("dirt") || name.Contains("swamp") || name.Contains("soil")) return "M_Dirt_URP";
            if (name.Contains("road") || name.Contains("cobble")) return "M_Road_URP";
            if (name.Contains("tree") || name.Contains("pine") || name.Contains("forest") || name.Contains("vegetation")) return "M_Vegetation_URP";
            if (name.Contains("rock") || name.Contains("mountain") || name.Contains("crystal")) return "M_Rock_URP";
            if (name.Contains("tower") || name.Contains("archer")) return "M_Tower_URP";
            if (name.Contains("citadel") || name.Contains("castle")) return "M_Citadel_URP";
            if (name.Contains("hero") || name.Contains("knight")) return "M_Hero_URP";
            if (name.Contains("enemy") || name.Contains("goblin") || name.Contains("raider")) return "M_Enemy_URP";
            return "M_Default_URP";
        }
    }
}
