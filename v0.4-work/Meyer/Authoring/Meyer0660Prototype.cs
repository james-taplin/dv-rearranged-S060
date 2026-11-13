using System;
using System.IO;
using System.Linq;
using CCL.Types.Components;
using CCL.Types.Proxies.Ports;
using CCL.Types.Proxies.Wheels;
using RearrangedS060;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

// Isolated authoring experiment. This creates a separate editor-only prefab;
// it does not alter the shipping 0-4+4-0 donor or register a game arrangement.
// The result must be inspected and collision-tested before runtime integration.
public static class Meyer0660Prototype
{
    private const string Source = "Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab";
    private const string Folder = "Assets/_Meyer0660Prototype";
    private const string Target = Folder + "/Meyer0660Prototype.prefab";
    private const float Scale = S060Meyer0660Plan.DriverScale;
    private const float Radius = S060Meyer0660Plan.DriverRadius;
    private const float Pitch = S060Meyer0660Plan.AxlePitch;
    private const float Crank = S060Meyer0660Plan.CrankRadius;
    private static readonly string[] AxleNames = { "[axle] rear", "[axle] middle", "[axle] front" };

    public static void Build()
    {
        string output = Environment.GetEnvironmentVariable("MEYER_0660_OUTPUT");
        if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("MEYER_0660_OUTPUT is required.");
        Directory.CreateDirectory(output);
        GameObject root = null;
        try
        {
            RequireMeasuredFit();
            if (AssetDatabase.IsValidFolder(Folder)) throw new InvalidOperationException("Prototype folder already exists; preserve it before a new build.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if (source == null) throw new InvalidOperationException("Original Meyer donor missing.");
            AssetDatabase.CreateFolder("Assets", "_Meyer0660Prototype");
            root = Object.Instantiate(source); root.name = "Meyer 0-6+6-0 editor prototype";
            var front = root.transform.Find("BogieF/bogie_car");
            var rear = root.transform.Find("BogieR/bogie_car");
            if (front == null || rear == null) throw new InvalidOperationException("Two original Meyer frames required.");
            foreach (var frame in new[] { front, rear }) FitFrame(frame);
            var wheels = root.GetComponentsInChildren<PoweredWheelProxy>(true);
            if (wheels.Length != 6) throw new InvalidOperationException("Expected six powered-wheel authoring proxies.");
            var manager = root.GetComponent<PoweredWheelsManagerProxy>();
            if (manager == null) throw new InvalidOperationException("Donor powered-wheel manager missing.");
            manager.GetWheelsFromDefaultBogies = false; manager.poweredWheels = wheels;
            var codeRotation = root.GetComponent<PoweredWheelRotationViaCodeProxy>();
            if (codeRotation != null) Object.DestroyImmediate(codeRotation);
            AuthorMotion(front, rear);
            PrefabUtility.SaveAsPrefabAsset(root, Target);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(output, "prototype-result.txt"),
                "Experimental six-axle editor prefab created: " + Target + "\n" +
                "Three native wheel aliases per engine; radial scale 0.70; centres +/-1.12m.\n" +
                "Not registered in runtime; no physics, steam calibration, dynamic pipe, collision or game acceptance.\n");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(output, "prototype-error.txt"), ex.ToString());
            EditorApplication.Exit(1);
        }
        finally { if (root != null) Object.DestroyImmediate(root); }
    }

    private static void RequireMeasuredFit()
    {
        // The current proposal fails native front-cylinder/wheel and body
        // intersection probes. Do not emit a broken prefab as if it were fit.
        throw new InvalidOperationException("0-6+6-0 geometry is not accepted: resolve the documented cylinder/wheel and cylinder/body contacts first.");
    }

    private static void FitFrame(Transform frame)
    {
        var rear = frame.Find(AxleNames[0]); var front = frame.Find(AxleNames[2]);
        if (rear == null || front == null || frame.Find(AxleNames[1]) != null) throw new InvalidOperationException("Expected the original two-axle Meyer donor.");
        var middle = Object.Instantiate(front.gameObject, frame).transform; middle.name = AxleNames[1];
        var axles = new[] { rear, middle, front };
        for (int i = 0; i < axles.Length; i++)
        {
            axles[i].localPosition = new Vector3(0, Radius, S060Meyer0660Plan.AxleStation(i));
            axles[i].localScale = S060Meyer0660Plan.RadialScale(axles[i].localScale);
            foreach (string side in new[] { "L", "R" })
            {
                var wheel = axles[i].Find("S060 driver " + side + " (native alias)");
                if (wheel == null) throw new InvalidOperationException("Native driver alias missing.");
                var alias = wheel.GetComponent<MeshGrabberFilter>();
                if (alias == null) throw new InvalidOperationException("Native wheel mesh alias missing.");
                alias.ReplacementName = i == S060Meyer0660Plan.MainRodAxle ? "s060_Wheels_01" : "s060_Wheels_02";
            }
        }
        var contacts = frame.Find("ContactPoints");
        if (contacts != null)
            foreach (Transform contact in contacts)
            { var p = contact.localPosition; p.z = contact.name.StartsWith("F", StringComparison.Ordinal) ? Pitch : -Pitch; contact.localPosition = p; }

        // The full-size cylinder barrels remain full size. Their axes, pipe
        // sockets and drain effects move down to the smaller-wheel piston axis.
        float down = Radius - (float)MeyerPlan.DriverRadius;
        var move = frame.GetComponentsInChildren<Transform>(true).Where(t =>
            t.name.StartsWith("[Round cylinders ", StringComparison.Ordinal) ||
            t.name == "[Native S060 cylinders]" || t.name.StartsWith("[S060 manifold ", StringComparison.Ordinal) ||
            t.name.StartsWith("Cock front ", StringComparison.Ordinal) || t.name.StartsWith("Cock rear ", StringComparison.Ordinal) ||
            t.name.StartsWith("Water drip ", StringComparison.Ordinal) || t.name.StartsWith("Cock audio ", StringComparison.Ordinal)).ToArray();
        foreach (var t in move.Where(t => !move.Any(parent => parent != t && t.IsChildOf(parent))))
            t.localPosition += new Vector3(0, down, S060Meyer0660Plan.CylinderShiftZ);

        var oldFrame = frame.Find("[Powered bogie frame]");
        if (oldFrame == null) throw new InvalidOperationException("Original powered frame missing.");
        Object.DestroyImmediate(oldFrame.gameObject);
        SteamBogieVisuals.Frame(frame, 2 * Pitch, Radius, Folder);
        var frameRoot = frame.Find("[Powered bogie frame]");
        // Copy the existing rear horn and four leaves to the third (middle) axle.
        foreach (var part in frameRoot.Cast<Transform>().Where(t => t.name.StartsWith("Axle horn ") || t.name.StartsWith("Leaf spring ")).Where(t => t.localPosition.z < -.1f).ToArray())
        { var middlePart = Object.Instantiate(part.gameObject, frameRoot).transform; middlePart.name = part.name + " middle"; var p = middlePart.localPosition; p.z = 0; middlePart.localPosition = p; }
        foreach (string side in new[] { "L", "R" })
        { var old = frame.Find("[Meyer rods " + side + "]"); if (old == null) throw new InvalidOperationException("Original rod group missing."); Object.DestroyImmediate(old.gameObject); }
    }

    private static Vector3 Pin(float t, int side, int axle)
    {
        float angle = t * 2 * Mathf.PI;
        return new Vector3(side * S060OilCupGeometry.CouplingRodPlaneX, Radius - Crank * Mathf.Sin(angle),
            S060Meyer0660Plan.AxleStation(axle) + Crank * Mathf.Cos(angle));
    }
    private static Vector3 MainPin(float t, int side)
    { var p = Pin(t, side, S060Meyer0660Plan.MainRodAxle); p.x = side * S060OilCupGeometry.MainRodPlaneX; return p; }
    private static Vector3 Crosshead(float t, int side)
    {
        var p = MainPin(t, side); float dy = p.y - Radius;
        return new Vector3(p.x, Radius, p.z + Mathf.Sqrt(MeyerPlan.MainRodLength * MeyerPlan.MainRodLength - dy * dy));
    }
    private static void AuthorMotion(Transform front, Transform rear)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_CCL_CARS/Rearranged S060 Meyer/RodSteel.mat");
        if (material == null) throw new InvalidOperationException("Original rod material missing.");
        var rodMesh = S060RodMesh.Build("Meyer0660 three-pin coupling rod", new[] { new Vector2(0, -Pitch), Vector2.zero, new Vector2(0, Pitch) }, .085f, .0595f);
        AssetDatabase.CreateAsset(rodMesh, Folder + "/CouplingRod.asset");
        var mainMesh = SteamRodGeometry.Create(Folder, "Meyer0660Main", MeyerPlan.MainRodLength);
        var clip = new AnimationClip { frameRate = 60, wrapMode = WrapMode.Loop };
        AssetDatabase.CreateAsset(clip, Folder + "/Meyer0660Drive.anim");
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
        foreach (int side in new[] { -1, 1 })
        {
            string suffix = side < 0 ? "L" : "R"; float quarter = side < 0 ? .25f : 0;
            foreach (var unit in new[] { rear, front }) CreateRods(unit, suffix, side, material, rodMesh, mainMesh);
            foreach (string axle in AxleNames)
                Curve(clip, axle + "/S060 driver " + suffix + " (native alias)", "localEulerAnglesRaw.x", t => 360 * t + (side > 0 ? -90 : 0));
            string path = "[Meyer rods " + suffix + "]/";
            Position(clip, path + "Coupling rod", t => Pin(t + quarter, side, 1));
            Position(clip, path + "Main rod", t => (MainPin(t + quarter, side) + Crosshead(t + quarter, side)) / 2);
            Curve(clip, path + "Main rod", "localEulerAnglesRaw.x", t => -Mathf.Asin(Crank * Mathf.Sin((t + quarter) * 2 * Mathf.PI) / MeyerPlan.MainRodLength) * Mathf.Rad2Deg);
            Position(clip, path + "Crosshead", t => Crosshead(t + quarter, side));
            var gland = new Vector3(side * S060OilCupGeometry.PistonAxisX, Radius, S060Meyer0660Plan.CylinderZ + .05f);
            Position(clip, path + "Piston rod", t => { var p = Crosshead(t + quarter, side); p.x = gland.x; return (p + gland) / 2; });
            Curve(clip, path + "Piston rod", "m_LocalScale.z", t => gland.z - Crosshead(t + quarter, side).z);
            foreach (string axis in new[] { "x", "y" }) Curve(clip, path + "Piston rod", "m_LocalScale." + axis, t => .035f);
        }
        clip.EnsureQuaternionContinuity(); EditorUtility.SetDirty(clip);
        var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(Folder + "/Meyer0660Drive.controller", clip);
        var state = controller.layers[0].stateMachine.states.Single().state;
        state.motion = clip; state.speed = 0; state.writeDefaultValues = false; EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
        foreach (var unit in new[] { rear, front })
        {
            var animator = unit.GetComponent<Animator>() ?? unit.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; animator.keepAnimatorControllerStateOnDisable = true;
            var reader = unit.GetComponent<AnimatorPortReaderProxy>();
            if (reader == null) throw new InvalidOperationException("Existing independent engine crank reader missing.");
            reader.portId = (unit == front ? MeyerSteamAuthoring.Hp : MeyerSteamAuthoring.Lp) + ".CRANK_ROTATION";
            reader.updateType = AnimatorPortReaderProxy.UpdateType.SET_NORMALIZED_TIME; reader.valueMultiplier = 1; reader.valueOffset = 0;
        }
    }
    private static void CreateRods(Transform unit, string suffix, int side, Material metal, Mesh coupling, Mesh main)
    {
        var root = SteamBogieVisuals.Group(unit, "[Meyer rods " + suffix + "]");
        void Rod(string name, Mesh mesh, float length)
        { var part = new GameObject(name); part.transform.SetParent(root, false); part.transform.localScale = new Vector3(1, 1, length); part.AddComponent<MeshFilter>().sharedMesh = mesh; part.AddComponent<MeshRenderer>().sharedMaterial = metal; }
        Rod("Coupling rod", coupling, 1); Rod("Main rod", main, MeyerPlan.MainRodLength);
        SteamBogieVisuals.Part(root, "Crosshead", PrimitiveType.Cube, Vector3.zero, new Vector3(.13f, .09f, .13f), metal);
        SteamBogieVisuals.Part(root, "Piston rod", PrimitiveType.Cube, Vector3.zero, new Vector3(.035f, .035f, 1), metal);
        foreach (int sign in new[] { -1, 1 })
            SteamBogieVisuals.Part(root, "Crosshead guide " + sign, PrimitiveType.Cube, new Vector3(side * S060OilCupGeometry.MainRodPlaneX, Radius + sign * .075f, MeyerPlan.MainRodLength), new Vector3(.08f, .025f, .90f), metal);
    }
    private static void Position(AnimationClip clip, string path, Func<float, Vector3> value)
    { for (int axis = 0; axis < 3; axis++) { int i = axis; Curve(clip, path, "m_LocalPosition." + "xyz"[axis], t => value(t)[i]); } }
    private static void Curve(AnimationClip clip, string path, string property, Func<float, float> value)
    {
        var keys = Enumerable.Range(0, 257).Select(i => new Keyframe(i / 256f, value(i / 256f))).ToArray();
        var curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++) { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
    }
}
