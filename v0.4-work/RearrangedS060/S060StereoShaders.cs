using System;
using System.Collections.Generic;
using System.IO;
using DV.ThingTypes;
using DV.ThingTypes.TransitionHelpers;
using UnityEngine;

namespace RearrangedS060
{
    // Every S060 bundle (Shay, Meyer, Dockside and, on 0.4, Dryope, Fairlie and
    // Meyer bodywork) was built with VR disabled, so the
    // Standard shader copy inside each has no single-pass stereo variants. In
    // VR those materials sample with the wrong eye transform and appear to swim
    // with head movement. The same Unity 2019.4.40f1 Standard, built once with
    // single-pass stereo enabled, ships in assets/Shared; the bundle materials
    // are pointed at it. Material properties, textures and keywords are kept.
    internal static class S060StereoShaders
    {
        internal const string Relative = "assets/Shared/s060_stereo_standard";
        private const string MaterialPath = "assets/s060stereo/s060 stereo standard.mat";
        private static AssetBundle bundle;
        private static Shader stereo; // static reference keeps it through UnloadUnusedAssets
        private static bool unavailable;
        private static readonly HashSet<GameObject> applied = new HashSet<GameObject>();

        internal static Shader Stereo
        {
            get
            {
                if (stereo != null || unavailable) return stereo;
                try
                {
                    if (bundle == null) bundle = AssetBundle.LoadFromFile(Path.Combine(Main.ModPath, "assets", "Shared", "s060_stereo_standard"));
                    var material = bundle != null ? bundle.LoadAsset<Material>(MaterialPath) : null;
                    stereo = material != null ? material.shader : null;
                    if (stereo == null || stereo.name != "Standard" || !stereo.isSupported)
                        throw new InvalidOperationException("The stereo Standard shader bundle is missing or invalid.");
                }
                catch (Exception ex)
                {
                    unavailable = true; stereo = null;
                    Main.Logger?.LogException("S060 VR shader bundle unavailable; S060 bundle materials keep their original shader", ex);
                }
                return stereo;
            }
        }

        // A bundle's own Standard copy is used by its few materials only. Any shader
        // used by more loaded materials than this is the game's, never ours.
        private const int MaxBundleMaterials = 200;
        private static HashSet<Shader> vanilla;

        // Shaders of the stock S060. CCL material grabbers put the game's own
        // LocoS060Green_Body material into the Meyer and Dockside donors, so the
        // game's Standard appears in those prefabs and must never be re-pointed:
        // doing so changed every Standard material in the world (0.3.7 report:
        // fences and other textures broke after loading the Meyer).
        private static HashSet<Shader> Vanilla()
        {
            if (vanilla != null) return vanilla;
            GameObject prefab;
            // Outside a loaded game (editor fixtures) the type registry is absent:
            // treat that like unreadable stock shaders and skip the swap.
            try { prefab = TrainCarType.LocoS060.ToV2()?.prefab; } catch (Exception) { return null; }
            if (prefab == null) return null;
            var set = new HashSet<Shader>();
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material != null && material.shader != null) set.Add(material.shader);
            if (set.Count == 0) return null;
            return vanilla = set;
        }

        // Each asset root is scanned once per session (Preflight runs often).
        // Re-point only materials that use a bundle-local Standard copy found in
        // the given asset roots. The game's own shaders are never touched.
        internal static void Apply(params GameObject[] roots)
        {
            try { ApplyCore(roots); }
            catch (Exception ex) { Main.Logger?.LogException("S060 VR shaders skipped after an error", ex); }
        }

        private static void ApplyCore(GameObject[] roots)
        {
            var shader = Stereo;
            if (shader == null) return;
            var game = Vanilla();
            if (game == null) { Main.Logger?.Log("S060 VR shaders skipped: the stock S060 shaders could not be read."); return; }
            var sources = new HashSet<Shader>();
            foreach (var root in roots)
            {
                if (root == null || !applied.Add(root)) continue;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null && material.shader != null && material.shader != shader &&
                            material.shader.name == "Standard" && !game.Contains(material.shader))
                            sources.Add(material.shader);
            }
            if (sources.Count == 0) return;
            var users = new Dictionary<Shader, List<Material>>();
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material == null || material.shader == null || !sources.Contains(material.shader)) continue;
                if (!users.TryGetValue(material.shader, out var list)) users.Add(material.shader, list = new List<Material>());
                list.Add(material);
            }
            int changed = 0;
            foreach (var pair in users)
            {
                if (pair.Value.Count > MaxBundleMaterials)
                {
                    Main.Logger?.Log("S060 VR shaders: left a Standard shader used by " + pair.Value.Count + " materials unchanged; it is not an S060 bundle copy.");
                    continue;
                }
                foreach (var material in pair.Value) { Rebind(material, shader); changed++; }
            }
            Main.Logger?.Log("S060 VR shaders: " + changed + " bundle materials now use the single-pass stereo Standard shader.");
        }

        // Also used for run-time copies made from a bundle template.
        internal static void Rebind(Material material, Shader shader)
        {
            int queue = material.renderQueue;
            var keywords = material.shaderKeywords;
            material.shader = shader;
            material.shaderKeywords = keywords;
            material.renderQueue = queue;
        }
    }
}
