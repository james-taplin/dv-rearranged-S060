#if B99_S060_ARTICULATED
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CarChanger.Common.Components;
using CarChanger.Game;
using DV.Customization.Paint;
using UnityEngine;

namespace RearrangedS060
{
    // Experimental visual lease only. ChangeObject processes the authored
    // Car Changer markers without registering a radio option or AppliedChange,
    // so the existing S060 arrangement save remains the only authority.
    internal sealed class S060CarChangerBodywork : MonoBehaviour, IDisposable
    {
        internal const string PrefabAddress = "assets/meyerbodyworkprototype/meyer_bodywork.prefab";
        private static AssetBundle bundle;
        private static GameObject prefab;
        private static readonly Type Processor = typeof(ChangeObject).Assembly.GetType("CarChanger.Game.ComponentProcessor", true);
        private static readonly MethodInfo Process = Processor.GetMethod("ProcessComponents", BindingFlags.Public | BindingFlags.Static);
        private static readonly Type ExplosionManager = typeof(ChangeObject).Assembly.GetType("CarChanger.Game.Components.CarChangerExplosionManager", true);
        private static readonly MethodInfo PrepareExplosion = ExplosionManager.GetMethod("PrepareExplosionHandler", BindingFlags.Public | BindingFlags.Static);
        private static readonly FieldInfo UsingExploded = typeof(ExplosionModelHandler).GetField("usingExplodedModel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private TrainCar car;
        private Renderer source;
        private MaterialHolder materials;
        private ChangeObject change;
        private ExplosionModelHandler explosion;
        private Material lastMaterial;
        private TrainCarPaint exteriorPaint, interiorPaint;
        private bool lastExploded, pending, disposed, reported;
        internal Transform Root => change?.Instanced != null ? change.Instanced.transform : null;

        internal static S060CarChangerBodywork Attach(TrainCar car, Transform sourceBody) => AttachPrefab(car, sourceBody, LoadPrefab(), "Meyer R2 bodywork");
        internal static S060CarChangerBodywork AttachPrefab(TrainCar car, Transform sourceBody, GameObject prefab, string label)
        {
            if (car == null || sourceBody == null) throw new ArgumentNullException("Meyer Car Changer bodywork requires its native car and body.");
            var filter = sourceBody.GetComponentsInChildren<MeshFilter>(true)
                .First(f => f.name == "s060_body" && f.sharedMesh != null);
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null)
                throw new InvalidOperationException("Native Meyer body material is unavailable.");
            var container = new GameObject("[Meyer Car Changer bodywork lease]");
            container.layer = car.gameObject.layer;
            var owner = container.AddComponent<S060CarChangerBodywork>();
            owner.car = car; owner.source = renderer;
            owner.exteriorPaint = car.PaintExterior; owner.interiorPaint = car.PaintInterior;
            try
            {
                owner.materials = new MaterialHolder(car) { Body = renderer.sharedMaterial, BodyExploded = owner.ExplodedMaterial() };
                // The native constructor can instantiate before a marker fails.
                // Keep that work inside our own active parent until it succeeds.
                owner.change = new ChangeObject(container.transform, prefab, Array.Empty<GameObject>(), false, owner.materials);
                if (owner.Root == null) throw new InvalidOperationException("Car Changer did not instantiate the Meyer bodywork.");
                owner.Root.name = "[" + label + "]";
                container.transform.SetParent(car.transform, false);
                owner.Refresh();
                if (owner.exteriorPaint != null) owner.exteriorPaint.OnThemeChanged += owner.PaintChanged;
                if (owner.interiorPaint != null) owner.interiorPaint.OnThemeChanged += owner.PaintChanged;
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }
        private static GameObject LoadPrefab()
        {
            if (prefab != null) return prefab;
            var path = Path.Combine(Main.ModPath, "assets", "MeyerBodywork", "meyer_bodywork");
            bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null) throw new InvalidOperationException("Meyer Car Changer prototype bundle is missing: " + path);
            try
            {
                var candidate = bundle.LoadAsset<GameObject>(PrefabAddress);
                if (candidate == null) throw new InvalidOperationException("Meyer bodywork prototype prefab is missing.");
                if (!candidate.activeSelf || candidate.GetComponentsInChildren<MeshFilter>(true).Length != 10 ||
                    candidate.GetComponentsInChildren<Collider>(true).Length != 0 || candidate.GetComponentsInChildren<Rigidbody>(true).Length != 0)
                    throw new InvalidOperationException("Meyer prototype must contain ten active render meshes and no physics components.");
                foreach (var component in candidate.GetComponentsInChildren<MonoBehaviour>(true))
                    if (!(component is UseDefaultMaterial) && !(component is SwapMaterialOnExplosion))
                        throw new InvalidOperationException("Meyer prototype contains a missing or non-bodywork marker.");
                prefab = candidate;
                S060NativeSteel.ApplyToPrefab(prefab); S060StereoShaders.Apply(prefab);
            }
            catch { bundle.Unload(true); bundle = null; throw; }
            return prefab;
        }
        private Material ExplodedMaterial()
        {
            // This is the same native S060 source used by AppliedChange. Read
            // sharedMaterial without instantiating or modifying the prefab.
            var livery = car.carLivery;
            var external = livery != null ? livery.explodedExternalInteractablesPrefab : null;
            var part = external != null ? external.transform.Find("Interactables/Doors/DoorL/C_DoorL/s060_ext_door_L") : null;
            var renderer = part != null ? part.GetComponent<Renderer>() : null;
            if (renderer == null || renderer.sharedMaterial == null)
                throw new InvalidOperationException("Native S060 exploded body material is unavailable for the prototype.");
            return renderer.sharedMaterial;
        }
        private void PaintChanged(TrainCarPaint _) => pending = true;
        private void LateUpdate()
        {
            if (disposed || car == null || source == null) return;
            if (!pending && ReferenceEquals(lastMaterial, source.sharedMaterial) && lastExploded == car.isExploded) return;
            try { Refresh(); }
            catch (Exception error)
            {
                if (!reported) { reported = true; Main.Logger.LogException("Meyer Car Changer bodywork refresh failed", error); }
                enabled = false;
            }
        }
        internal void Refresh()
        {
            if (disposed) return;
            if (car == null || source == null || Root == null) throw new InvalidOperationException("Meyer bodywork lease lost its native source.");
            RemoveExplosion();
            materials.Body = source.sharedMaterial;
            materials.BodyExploded = ExplodedMaterial();
            Process.Invoke(null, new object[] { Root.gameObject, materials });
            explosion = (ExplosionModelHandler)PrepareExplosion.Invoke(null, new object[] { Root.gameObject, materials });
            lastMaterial = source.sharedMaterial; lastExploded = car.isExploded; pending = reported = false;
        }
        private void RemoveExplosion()
        {
            if (explosion == null) return;
            var handler = explosion; var root = handler.gameObject; explosion = null;
            try
            {
                // Native Revert logs an error if called on an already-normal
                // handler. CC's global unexplosion patch may have run first.
                if ((bool)UsingExploded.GetValue(handler)) handler.RevertToUnexplodedModel();
            }
            finally { root.SetActive(false); DestroyOwned(root); }
        }
        private static void DestroyOwned(UnityEngine.Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Destroy(item); else DestroyImmediate(item);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Native car teardown can precede this component's callback. Keep
            // the exact managed event owners rather than rediscovering through
            // a destroyed Unity car/paint component.
            if (!ReferenceEquals(exteriorPaint, null)) exteriorPaint.OnThemeChanged -= PaintChanged;
            if (!ReferenceEquals(interiorPaint, null)) interiorPaint.OnThemeChanged -= PaintChanged;
            exteriorPaint = interiorPaint = null;
            try { RemoveExplosion(); }
            finally
            {
                if (Root != null)
                {
                    Root.gameObject.SetActive(false);
                    // Native Clear uses delayed Destroy, which is not available
                    // in an Editor-only render. Runtime always uses native Clear.
                    if (!Application.isPlaying) DestroyImmediate(Root.gameObject);
                }
                change?.Clear(); change = null;
                if (gameObject != null) { gameObject.SetActive(false); DestroyOwned(gameObject); }
            }
        }
        private void OnDestroy() => Dispose();
    }
}
#endif
