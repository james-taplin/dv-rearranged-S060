using System;
using System.Collections.Generic;
using System.Linq;
using DV.ThingTypes;
using DV.ThingTypes.TransitionHelpers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // New meshes wear the stock S060 valve-gear finish rather than flat, shiny
    // Standard metal (James, 2026-11-27). The native rods, crossheads and links
    // use LocoS060Green_Body; generated and bundle-authored steel parts take the
    // same live material, with their UVs on the native coupling rod's own side
    // face in LocoS060_Body_01d. That is the atlas's flattest valve-gear steel,
    // measured at about RGB 41/39/37 across an 11-pixel window.
    internal static class S060NativeSteel
    {
        internal const float U = .7163f, V = .7526f, SpanU = .0004f, SpanV = .012f;
        private const string MeshSuffix = " [S060 native valve-gear steel]";
        private static Material material;
        private static readonly HashSet<GameObject> applied = new HashSet<GameObject>();
        private static readonly Dictionary<string, Mesh> copies = new Dictionary<string, Mesh>();
        private static readonly Dictionary<Material, Material> docksideFinishes = new Dictionary<Material, Material>();

        // The stock coupling rod's live material. Null outside a loaded game
        // (editor fixtures), where callers keep their previous finish.
        internal static Material Material
        {
            get
            {
                if (material != null && material.shader != null) return material;
                try
                {
                    var prefab = TrainCarType.LocoS060.ToV2()?.prefab;
                    var rod = prefab == null ? null : prefab.GetComponentsInChildren<MeshFilter>(true)
                        .FirstOrDefault(f => f.sharedMesh != null && f.sharedMesh.name == "s060_mech_wheels_connect");
                    material = rod != null ? rod.GetComponent<Renderer>()?.sharedMaterial : null;
                }
                catch (Exception) { material = null; }
                return material;
            }
        }

        internal static Vector2 Uv(Vector3 p) =>
            new Vector2(U - SpanU / 2 + Mathf.Repeat(p.x * .15f + p.y * .15f, SpanU), V - SpanV / 2 + Mathf.Repeat(p.z * .15f, SpanV));

        // Generated meshes: every vertex on the native rod steel.
        internal static void Map(Mesh mesh)
        {
            if (mesh == null) return;
            mesh.uv = mesh.vertices.Select(Uv).ToArray();
            mesh.RecalculateTangents();
        }

        internal static bool UsesMappedMesh(MeshFilter filter) =>
            filter != null && filter.sharedMesh != null && filter.sharedMesh.name.Contains(MeshSuffix);

        // Untextured metallic Standard materials authored in our bundles. Brass,
        // copper, coloured equipment and placeholders keep their own finish.
        internal static bool IsFlatMetal(Material m)
        {
            if (m == null || m.shader == null || m.shader.name != "Standard") return false;
            string name = m.name.ToLowerInvariant();
            if (name.Contains("brass") || name.Contains("copper") || name.Contains("placeholder") || name.StartsWith("locos060", StringComparison.Ordinal)) return false;
            if (!m.HasProperty("_Metallic") || m.GetFloat("_Metallic") < .2f) return false;
            if (m.mainTexture != null) return false;
            if (m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") != null) return false;
            if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) return false;
            return true;
        }

        // Once per loaded prefab: re-point flat metal submeshes to the native
        // valve-gear material, on mesh copies whose affected UVs sit on the
        // rod steel. Runs before the VR shader swap, so these parts leave the
        // bundle shader entirely. Copies live as long as the prefab.
        internal static void ApplyToPrefab(GameObject root) => Apply(root, false);

        private static readonly HashSet<GameObject> machinedApplied = new HashSet<GameObject>();
        private static readonly Dictionary<Mesh, Mesh> machinedCopies = new Dictionary<Mesh, Mesh>();

        // The Dryope's moving parts (rods, crosshead, piston rods, crank, shaft and
        // gears) ship in the bundle on an authored Shay-steel material, which
        // reads as plain shiny metal. Put them on the stock S060 valve-gear steel
        // too, on mesh copies mapped to its rod island, like the rest of the loco.
        // Runs once per loaded prefab; leaves the native wheel placeholders alone.
        internal static void ApplyToMachined(GameObject root)
        {
            try
            {
                if (root == null || machinedApplied.Contains(root)) return;
                var native = Material;
                if (native == null) { Main.Logger?.Log("S060 native steel skipped for machined parts: the stock S060 valve-gear material could not be read."); return; }
                machinedApplied.Add(root);
                int parts = 0, skipped = 0;
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var filter = renderer.GetComponent<MeshFilter>(); var mesh = filter != null ? filter.sharedMesh : null;
                    if (mesh == null || renderer.transform.parent == null) continue;
                    if (renderer.transform.parent.name != "Moving" && !renderer.name.StartsWith("Driven gear ", StringComparison.Ordinal)) continue;
                    if (!mesh.isReadable) { skipped++; continue; }
                    if (!machinedCopies.TryGetValue(mesh, out var copy) || copy == null)
                    {
                        copy = Object.Instantiate(mesh); copy.name = mesh.name + MeshSuffix;
                        Map(copy); machinedCopies[mesh] = copy;
                    }
                    filter.sharedMesh = copy;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = native;
                    renderer.sharedMaterials = materials; parts++;
                }
                Main.Logger?.Log("S060 native steel: " + parts + " Dryope machined parts now use the S060 valve-gear material" +
                    (skipped > 0 ? "; " + skipped + " unreadable meshes kept their finish." : "."));
            }
            catch (Exception ex) { Main.Logger?.LogException("S060 native steel could not finish refinishing the machined parts", ex); }
        }
        internal static void ApplyToDockside(GameObject root) => Apply(root, true);

        private static void Apply(GameObject root, bool dockside)
        {
            try { ApplyCore(root, dockside); }
            catch (Exception ex) { Main.Logger?.LogException("S060 native steel could not finish applying", ex); }
        }

        private static void ApplyCore(GameObject root, bool dockside)
        {
            if (root == null || applied.Contains(root)) return;
            var native = Material;
            if (native == null) { Main.Logger?.Log("S060 native steel skipped: the stock S060 valve-gear material could not be read."); return; }
            applied.Add(root);
            int parts = 0, skipped = 0, brass = 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>(); var mesh = filter != null ? filter.sharedMesh : null;
                var materials = renderer.sharedMaterials;
                if (mesh == null || materials == null) continue;
                // The baked Dockside still uses its authoring placeholder on
                // the guide frame and other real moving parts. Native aliases
                // have their own CCL material grabbers and remain excluded.
                bool DocksideSteel(Material candidate) => dockside && candidate != null &&
                    candidate.name == "DocksidePlaceholder" && !renderer.name.EndsWith("(native alias)", StringComparison.Ordinal);
                var metal = Enumerable.Range(0, Math.Min(materials.Length, mesh.subMeshCount))
                    .Where(i => IsFlatMetal(materials[i]) || DocksideSteel(materials[i])).ToArray();
                if (dockside)
                {
                    bool changed = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var finish = materials[i];
                        if (finish == null || finish.name != "CockBrass") continue;
                        if (!docksideFinishes.TryGetValue(finish, out var brassMaterial) || brassMaterial == null || brassMaterial.shader != native.shader)
                        {
                            brassMaterial = new Material(finish) { name = "S060 Dockside cock brass" };
                            S060StereoShaders.Rebind(brassMaterial, native.shader);
                            docksideFinishes[finish] = brassMaterial;
                        }
                        materials[i] = brassMaterial; changed = true;
                    }
                    if (changed) { renderer.sharedMaterials = materials; brass++; }
                }
                if (metal.Length == 0) continue;
                if (!mesh.isReadable) { skipped++; continue; }
                string key = mesh.GetInstanceID() + ":" + string.Join(",", metal);
                if (!copies.TryGetValue(key, out var copy) || copy == null)
                {
                    copy = Object.Instantiate(mesh); copy.name = mesh.name + MeshSuffix;
                    var vertices = copy.vertices; var uv = copy.uv;
                    if (uv == null || uv.Length != vertices.Length) uv = new Vector2[vertices.Length];
                    foreach (int sub in metal) foreach (int index in copy.GetTriangles(sub)) uv[index] = Uv(vertices[index]);
                    copy.uv = uv; copy.RecalculateTangents();
                    copies[key] = copy;
                }
                filter.sharedMesh = copy;
                foreach (int i in metal) materials[i] = native;
                renderer.sharedMaterials = materials; parts++;
            }
            Main.Logger?.Log("S060 native steel: " + parts + " bundle parts now use the S060 valve-gear material" +
                (skipped > 0 ? "; " + skipped + " unreadable meshes kept their finish." : "."));
            if (dockside) Main.Logger?.Log("S060 Dockside: " + brass + " brass outlet renderers use the native Standard shader.");
        }
    }
}
