#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Actual production adapter + installed CC helpers on an inactive native car.
// This tests presentation lifecycles without TrainCar.Awake or a rail scene.
public static class FairlieCarChangerAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static Assembly game,cc,mod;
    static int checks;
    static readonly List<Object> owned=new List<Object>();
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method,All).Invoke(o,args);
    static void Set(object o,string name,object value)
    {
        var f=o.GetType().GetField(name,All)??o.GetType().GetField("<"+name+">k__BackingField",All);
        if(f!=null){f.SetValue(o,value);return;}o.GetType().GetProperty(name,All).GetSetMethod(true).Invoke(o,new[]{value});
    }
    static Transform Child(Transform root,string path)
    {
        foreach(var name in path.Split('/')){var t=root.Find(name);if(t==null){var go=new GameObject(name);go.transform.SetParent(root,false);t=go.transform;}root=t;}return root;
    }
    static Material Material(string name,Color color){var m=new Material(Shader.Find("Standard")){name=name,color=color};owned.Add(m);return m;}
    static Mesh cube;
    static MeshRenderer Mesh(Transform root,string path,Material mat)
    {var t=Child(root,path);t.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return r;}
    static Component Receiver(Transform root,string path)
    {
        var t=Child(root,path);var box=t.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(.4f,.3f,.4f);box.isTrigger=true;
        return t.gameObject.AddComponent(game.GetType("LocoResourceReceiver",true));
    }
    static GameObject External(Transform host,string name,Material mat,Material interior=null,Material glass=null)
    {
        var root=Child(host,name).gameObject;
        var paths=new[]{"Interactables/Doors/DoorL/C_DoorL","Interactables/Doors/DoorR/C_DoorR","Interactables/Windows/WindowSlideL/WindowSlideL_pivot/C_WindowSlideL","Interactables/Windows/WindowSlideR/WindowSlideR_pivot/C_WindowSlideR","Interactables/Sunroof/Sunroof_pivot/C_Sunroof","Interactables/WaterHatchL/C_WaterHatchL","Interactables/WaterHatchR/C_WaterHatchR"};
        var parts=new[]{new[]{"model","s060_ext_door_L"},new[]{"model","s060_ext_door_R"},new[]{"s060_cab_window_frame_L","s060_cab_window_glass_L"},new[]{"s060_cab_window_frame_R","s060_cab_window_glass_R"},new[]{"s060_ext_sunroof","s060_cab_sunroof"},new[]{"model"},new[]{"model"}};
        for(int i=0;i<paths.Length;i++)foreach(var p in parts[i])
        {bool inner=(i<2&&p=="model")||p.Contains("window_frame")||p=="s060_cab_sunroof";Mesh(root.transform,paths[i]+"/"+p,p.Contains("glass")?(glass??mat):inner?(interior??mat):mat);}
        foreach(var path in new[]{paths[2],paths[3]})
        {
            var window=Child(root.transform,path).gameObject.AddComponent(game.GetType("DV.Rain.Window",true));
            Set(window,"duplicates",Array.CreateInstance(window.GetType(),0));
        }
        var hinge=Child(root.transform,paths[0]).gameObject.AddComponent<HingeJoint>();hinge.useLimits=true;hinge.limits=new JointLimits{min=-5,max=110};
        // Hatch grab collider and closed-lid refill blocker, so retiring the
        // covered left hatch can be checked to keep the blocker only.
        foreach(string side in new[]{"L","R"}){Child(root.transform,"Interactables/WaterHatch"+side+"/C_WaterHatch"+side).gameObject.AddComponent<BoxCollider>();Child(root.transform,"Interactables/WaterHatch"+side+"/C_WaterHatch"+side+"/WaterRefillBlocker"+side).gameObject.AddComponent<BoxCollider>();}
        Child(root.transform,"Interactables/WaterHatchR/C_WaterHatchR/model").localPosition=new Vector3(1.0f,2.85f,.02f);
        Receiver(root.transform,"Interactables/WaterHatchL/WaterRefillTargetL");Receiver(root.transform,"Interactables/WaterHatchR/WaterRefillTargetR");
        Child(root.transform,"Interactables/WaterHatchL/C_WaterHatchL/WaterRefillBlockerL");Child(root.transform,"Interactables/WaterHatchR/C_WaterHatchR/WaterRefillBlockerR");
        Mesh(root.transform,"Indicators/I_WaterStorageL/scaler/water",mat);Mesh(root.transform,"Indicators/I_WaterStorageR/scaler/water",mat);
        var pile=Mesh(root.transform,"Indicators/I_CoalStorage/finite coal",mat);pile.transform.localPosition=new Vector3(0,2.8f,-3.8f);pile.transform.localScale=new Vector3(1.2f,1,.7f);
        var low=Mesh(root.transform,"Indicators/I_CoalStorage/finite coal low",mat);low.transform.localPosition=new Vector3(0,2.6f,-3.8f);low.transform.localScale=new Vector3(1.2f,.6f,.7f);
        var indicator=Child(root.transform,"Indicators/I_CoalStorage").gameObject.AddComponent(game.GetType("IndicatorModelChanger",true));
        Set(indicator,"indicatorModels",new[]{low.gameObject,pile.gameObject});Set(indicator,"switchPercentage",new[]{.5f});Set(indicator,"minValue",0f);Set(indicator,"maxValue",1f);Call(indicator,"Awake");Set(indicator,"Value",.75f);
        Receiver(root.transform,"Interactables/Coal/CoalRefillTarget");
        var pickup=Child(root.transform,"Interactables/Coal/coal pile trigger");pickup.gameObject.AddComponent<BoxCollider>().isTrigger=true;pickup.gameObject.AddComponent(game.GetType("ShovelCoalPile",true));
        Child(root.transform,"Interactables/Coal").localPosition=new Vector3(0,2.8f,-3.8f);
        return root;
    }
    static GameObject Interior(Transform host,string name,Material mat)
    {var root=Child(host,name).gameObject;Mesh(root.transform,"Static/s060_cab",mat);Mesh(root.transform,"Static/s060_cab_extras",mat);Child(root.transform,"Live primary fire sentinel");return root;}
    // Native cab glass, wiper drivers and rain-window anchors for the
    // rear-window replacement (positions from the native S060, 10 Dec 2026).
    static void RearWindowFixture(Transform host,Material mat)
    {
        foreach(string side in new[]{"FL","FR","RL","RR"})
        {
            float x=side[1]=='L'?-.976f:.976f;bool front=side[0]=='F';
            Mesh(host,"LocoS060_Body/windows/s060_cab_window_"+side,mat).transform.localPosition=new Vector3(x,front?3.105f:2.892f,front?-1.316f:-3.483f);
            Child(host,"StuffThatCanBeDisabledWhenNotClose/Wipers/WiperDriver_"+side).localPosition=new Vector3(x,front?3.429f:3.316f,front?-1.296f:-3.503f);
            Child(host,"StuffThatCanBeDisabledWhenNotClose/Windows/Window"+side).localPosition=new Vector3(x,front?3.111f:2.891f,front?-1.353f:-3.448f);
        }
    }
    static void Lights(Transform host,Transform body,Material mat)
    {
        foreach(string side in new[]{"FrontSide","RearSide"})
        {
            string letter=side=="FrontSide"?"F":"R";var root=Child(host,"LocoS060_Headlights/"+side);
            var high=Mesh(root,"s060_headlight_glass_"+letter+"_HI",mat);high.transform.localPosition=new Vector3(0,side=="FrontSide"?3.36f:3.113f,side=="FrontSide"?3.88f:-4.31f);
            var low=Mesh(root,"s060_headlight_glass_"+letter+"_LO",mat);low.transform.localPosition=new Vector3(0,side=="FrontSide"?1.402f:1.556f,side=="FrontSide"?4.006f:-4.216f);
            var type=game.GetType("DV.Simulation.Cars.Headlight",true);
            foreach(string name in new[]{"HeadlightHigh","HeadlightsLowRight","HeadlightsLowLeft"})
            {
                var light=Child(root,name).gameObject.AddComponent(type);var glareField=type.GetField("glare",All);
                var glare=Child(light.transform,"glare");
                object g=glareField.FieldType==typeof(GameObject)?(object)glare.gameObject:glare.gameObject.AddComponent(glareField.FieldType);glareField.SetValue(light,g);
                var beam=type.GetField("beamData",All);if(beam!=null&&beam.GetValue(light)==null)beam.SetValue(light,Activator.CreateInstance(beam.FieldType));
            }
        }
        // LMS supplies both near and distant housings with identical part names.
        foreach(var lod in new[]{"s060_split_body(Clone)","s060_split_body_LOD1(Clone)"})
        {
            var split=Child(body,"Static/body/"+lod);
            Mesh(split,"s060_taillight_lower_left",mat);Mesh(split,"s060_taillight_lower_right",mat);Mesh(split,"s060_taillight_upper",mat);
        }
    }
    [Serializable] class Report{public bool passed;public int checks;public string error;public bool actualCarChanger=true,gameLaunched=false,activeNativeStartup=false;public string limits="Inactive native fixture validates presentation, streaming calls and restoration; James owns loaded-game interaction and rail testing.";}
    public static void RunOnly()
    {
        var output=Environment.GetEnvironmentVariable("FAIRLIE_OUTPUT");Directory.CreateDirectory(output);bool passed=false;
        try
        {
            var managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{var name=new AssemblyName(e.Name).Name+".dll";foreach(var dir in new[]{managed,Path.Combine(managed,"UnityModManager"),@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger",@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVLangHelper"}){var p=Path.Combine(dir,name);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
            Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var runtime=Assembly.LoadFrom(Environment.GetEnvironmentVariable("FAIRLIE_RUNTIME"));
            runtime.GetType("RearrangedS060.Main",true).GetProperty("ModPath",All).GetSetMethod(true).Invoke(null,new object[]{Environment.GetEnvironmentVariable("FAIRLIE_STAGE")});
            FairlieNativeAudit.MeasureBody(runtime,output);Run(runtime,output);
            if(FairlieNativeAudit.regressions.Count>0)throw new Exception("17 Nov in-game Fairlie repairs: "+string.Join("; ",FairlieNativeAudit.regressions.Distinct()));
            passed=true;
        }
        catch(Exception e){File.WriteAllText(Path.Combine(output,"car-changer-validation.json"),JsonUtility.ToJson(new Report{passed=false,checks=checks,error=e.ToString()},true));Debug.LogException(e);}
        UnityEditor.EditorApplication.Exit(passed?0:1);
    }
    public static int Run(Assembly runtime,string output)
    {
        checks=0;mod=runtime;game=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="Assembly-CSharp");
        cc=Assembly.LoadFrom(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger\CarChanger.Game.dll");
        var host=new GameObject("Fairlie CC inactive native fixture");host.SetActive(false);owned.Add(host);
        object appearance=null,cab=null,model=null;
        try
        {
            var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);owned.Add(cube);Object.DestroyImmediate(temp);
            var normal=Material("normal native fixture",Color.green);var alternative=Material("repaint fixture",Color.blue);var damaged=Material("damaged fixture",Color.black);
            var cabinMaterial=Material("native interior atlas",new Color(.6f,.3f,.1f));var glassMaterial=Material("native glass",Color.cyan);
            var car=host.AddComponent(game.GetType("TrainCar",true));var liveryField=car.GetType().GetField("carLivery",All);var livery=ScriptableObject.CreateInstance(liveryField.FieldType);owned.Add(livery);liveryField.SetValue(car,livery);
            var original=External(host.transform,"normal external prefab",normal,cabinMaterial,glassMaterial);var exploded=External(host.transform,"exploded external prefab",damaged,cabinMaterial,glassMaterial);
            var room=Interior(host.transform,"normal interior prefab",cabinMaterial);var damagedRoom=Interior(host.transform,"damaged interior prefab",damaged);
            Set(livery,"externalInteractablesPrefab",original);Set(livery,"explodedExternalInteractablesPrefab",exploded);Set(livery,"interiorPrefab",room);Set(livery,"explodedInteriorPrefab",damagedRoom);
            var external=Object.Instantiate(original,host.transform);external.name="live external";var inside=Object.Instantiate(room,host.transform);inside.name="live interior";
            Set(car,"loadedExternalInteractables",external);Set(car,"loadedInterior",inside);
            var body=Child(host.transform,"LocoS060_Body");var source=Mesh(body,"s060_body",normal);Lights(host.transform,body,normal);RearWindowFixture(host.transform,normal);
            var nativeRigidbodies=host.GetComponentsInChildren<Rigidbody>(true);var hinges=external.GetComponentsInChildren<HingeJoint>(true);
            // The covered front-left hatch lid is deliberately hidden (below).
            var coveredLid=external.transform.Find("Interactables/WaterHatchL/C_WaterHatchL/model");
            var nativeCabRenderers=external.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.transform.IsChildOf(external.transform.Find("Indicators"))&&r.transform!=coveredLid).Concat(inside.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var nativeCabMaterials=nativeCabRenderers.Select(r=>r.sharedMaterials).ToArray();
            var pile=external.transform.Find("Indicators/I_CoalStorage");var pileHome=pile.localPosition;var coal=external.transform.Find("Interactables/Coal");var coalHome=coal.localPosition;
            var indicator=pile.GetComponent(game.GetType("IndicatorModelChanger",true));var originalModels=(GameObject[])indicator.GetType().GetField("indicatorModels",All).GetValue(indicator);
            var explosionType=cc.GetType("CarChanger.Game.Components.CarChangerExplosionManager",true);var manager=host.AddComponent(explosionType);Set(manager,"_explodeParent",Child(host.transform,"[car changer explosion stuff]"));
            appearance=host.AddComponent(mod.GetType("RearrangedS060.S060FairlieCarChanger",true));Call(appearance,"Bind",car,body);
            model=Activator.CreateInstance(mod.GetType("RearrangedS060.S060FairlieModel",true),true);var root=Child(body,"Fairlie CC body").gameObject;model.GetType().GetField("BodyRoot",All).SetValue(model,root);Call(appearance,"AttachFixed",root.transform);
            var detailSource=Mesh(body,"native material-slot fixture",cabinMaterial);detailSource.sharedMaterials=new[]{cabinMaterial,glassMaterial};
            var detailCopy=(MeshRenderer)Call(model,"NativePart",root.transform,cube,detailSource);Call(appearance,"FinishBody",model);
            var renderers=root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r!=detailCopy).ToArray();Check(renderers.Length==21&&renderers.All(r=>r.sharedMaterial==normal),"Real CC processor paints all twenty-one fixed meshes.");
            Check(detailCopy.sharedMaterials.SequenceEqual(detailSource.sharedMaterials),"Native copies retain all distinct donor material slots through CC binding.");
            source.sharedMaterial=alternative;Call(appearance,"Refresh");Check(renderers.All(r=>r.sharedMaterial==alternative),"Native CC repaint refresh applies the new live material.");
            var handler=(Component)appearance.GetType().GetField("explosion",All).GetValue(appearance);Call(handler,"Awake");Call(handler,"HandleExplosionModelChange");Check(renderers.All(r=>r.sharedMaterial==damaged),"Actual native explosion changes all fixed body materials.");
            Check(detailCopy.sharedMaterials[0]==damaged&&detailCopy.sharedMaterials[1]==glassMaterial,"Native rear copy retains damaged-body forwarding without flattening auxiliary slots.");
            Call(handler,"RevertToUnexplodedModel");Check(renderers.All(r=>r.sharedMaterial==alternative),"Actual native recovery retains repaint.");
            Check(detailCopy.sharedMaterials.SequenceEqual(detailSource.sharedMaterials),"Native damage recovery restores the exact donor material slots.");
            cab=host.AddComponent(mod.GetType("RearrangedS060.S060FairlieCab",true));Call(cab,"Bind",car,appearance);
            var models=(GameObject[])indicator.GetType().GetField("indicatorModels",All).GetValue(indicator);
            Check(models.Length==originalModels.Length&&models.All(m=>m.GetComponentsInChildren<MeshFilter>(true).Length==2),"Native indicator stages each contain one front and one rear coal model.");
            foreach(var renderer in models.SelectMany(m=>m.GetComponentsInChildren<Renderer>(true)))
            {
                var bounds=renderer.bounds;bool front=bounds.center.x<0;
                Check((front?bounds.min.x>=-1.256f&&bounds.max.x<=-.779f&&bounds.min.z>=-1.301f&&bounds.max.z<=.321f:bounds.min.x>=.779f&&bounds.max.x<=1.256f&&bounds.min.z>=-5.121f&&bounds.max.z<=-3.499f)&&bounds.min.y>=1.81f&&bounds.max.y<=2.86f,"Native paired coal stage fits its fireman-side external bunker.");
                FairlieNativeAudit.Expect(bounds.size.z>=1.45f,"Native paired coal stage fills the extended bunker length (z "+bounds.size.z.ToString("F2")+" m).");
            }
            Set(indicator,"Value",.25f);Check(models[0].activeSelf&&!models[1].activeSelf,"Native depletion selects the low stage for both bunkers together.");
            Set(indicator,"Value",.75f);Check(!models[0].activeSelf&&models[1].activeSelf,"Native refill selects the full stage for both bunkers together.");
            Set(indicator,"Value",0f);Check(models.All(m=>!m.activeSelf),"Both bunkers become empty through the single native indicator.");Set(indicator,"Value",.75f);
            Check(external.GetComponentsInChildren(game.GetType("IndicatorModelChanger",true),true).Length==1,"Two bunkers retain one original coal indicator and resource reader owner.");
            var pickups=coal.GetComponentsInChildren(game.GetType("ShovelCoalPile",true),true);
            Check(pickups.Length==2&&pickups.All(p=>!(bool)p.GetType().GetField("isInfinite",All).GetValue(p)),"Both shovel targets use native finite coal pickup components.");
            Check(pickups.Any(p=>p.transform.position.x<0&&p.transform.position.z> -1.313f)&&pickups.Any(p=>p.transform.position.x>0&&p.transform.position.z< -3.487f),"Native shovel targets occupy diagonally opposite fireman sides.");
            Check(!coal.Find("CoalRefillTarget").gameObject.activeSelf,"CC receiver helper retires the original coal refill collider.");
            Check(coal.GetComponentsInChildren(game.GetType("LocoResourceReceiver",true),false).Length==2,"One native helper provides a coal receiver at each bunker.");
            foreach(string side in new[]{"L","R"})Check(external.transform.Find("Interactables/WaterHatch"+side+"/WaterRefillTarget"+side).gameObject.activeSelf,"Original native water refill receiver is retained on "+side);
            Check(external.transform.Find("Interactables/Doors/DoorL/C_DoorL/s060_ext_door_L").gameObject.activeSelf,"Original native door renderers remain visible.");
            Check(inside.transform.Find("Static/s060_cab").gameObject.activeSelf&&inside.transform.Find("Live primary fire sentinel")!=null,"Original native cabin and primary fire hierarchy remain in place.");
            Check(nativeCabRenderers.Select((r,i)=>r.gameObject.activeSelf&&r.sharedMaterials.SequenceEqual(nativeCabMaterials[i])).All(x=>x),"Distinct native body/interior/glass material slots and renderer visibility survive Fairlie binding.");
            Check(hinges.All(h=>h!=null&&h.limits.min==-5&&h.limits.max==110),"Original fitting joints and limits remain unchanged.");
            // James (17 Nov): bunker covers the front-left hatch; rear-left
            // opening needs an actual lid.
            var leftHatch=external.transform.Find("Interactables/WaterHatchL/C_WaterHatchL");
            FairlieNativeAudit.Expect(!coveredLid.gameObject.activeSelf,"Front-left water hatch lid is hidden under the extended bunker (CC hide-original path).");
            FairlieNativeAudit.Expect(external.transform.Find("Interactables/WaterHatchR/C_WaterHatchR/model").gameObject.activeSelf,"Front-right native water hatch lid remains visible.");
            FairlieNativeAudit.Expect(!leftHatch.GetComponent<BoxCollider>().enabled&&leftHatch.Find("WaterRefillBlockerL").GetComponent<BoxCollider>().enabled,"Covered hatch grab collider is disabled; its closed-lid refill blocker is retained.");
            var donorLid=original.transform.Find("Interactables/WaterHatchR/C_WaterHatchR/model");
            var rearLids=external.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.transform.parent!=null&&r.transform.parent.name.StartsWith("Fairlie rear decorative water hatch",StringComparison.Ordinal)).ToArray();
            FairlieNativeAudit.Expect(rearLids.Length==1,"One closed decorative water hatch lid is added at the rear (found "+rearLids.Length+").");
            if(rearLids.Length==1)
            {
                var lidPosition=host.transform.InverseTransformPoint(rearLids[0].transform.position);var donorPosition=host.transform.InverseTransformPoint(donorLid.position);
                FairlieNativeAudit.Expect(Vector3.Distance(lidPosition,new Vector3(-donorPosition.x,donorPosition.y,-4.8f-donorPosition.z))<.0001f&&Quaternion.Angle(Quaternion.Inverse(host.transform.rotation)*rearLids[0].transform.rotation,Quaternion.Euler(0,180,0)*Quaternion.Inverse(host.transform.rotation)*donorLid.rotation)<.01f,"Rear lid sits over the opposed native right-hatch opening (rear-left).");
                FairlieNativeAudit.Expect(rearLids[0].GetComponent<MeshFilter>().sharedMesh==donorLid.GetComponent<MeshFilter>().sharedMesh,"Rear lid reuses the native water-hatch mesh.");
                FairlieNativeAudit.Expect(rearLids[0].sharedMaterial==source.sharedMaterial,"Rear lid takes the live body paint through CC.");
                FairlieNativeAudit.Expect(rearLids[0].GetComponentsInParent<Collider>(true).Length==0&&rearLids[0].GetComponentsInChildren<MonoBehaviour>(true).All(c=>c.GetType().Assembly.GetName().Name=="CarChanger.Common"),"Rear lid is render-only: no collider, control or reader.");
            }
            Check(host.GetComponentsInChildren<Rigidbody>(true).Length==nativeRigidbodies.Length,"Presentation creates no rigidbodies.");
            var nativeHigh=host.transform.Find("LocoS060_Headlights/RearSide/s060_headlight_glass_R_HI");var nativeHighRenderer=nativeHigh.GetComponent<MeshRenderer>();var nativeHighMesh=nativeHigh.GetComponent<MeshFilter>().sharedMesh;
            Call(appearance,"BindLights",body);
            var plan=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RearrangedS060.S060FairliePlan",false)).First(t=>t!=null);
            bool rearWindows=(bool)plan.GetField("ReplaceRearWindows").GetValue(null);
            var nativeRear=new[]{"LocoS060_Body/windows/s060_cab_window_RL","LocoS060_Body/windows/s060_cab_window_RR","StuffThatCanBeDisabledWhenNotClose/Wipers/WiperDriver_RL","StuffThatCanBeDisabledWhenNotClose/Wipers/WiperDriver_RR","StuffThatCanBeDisabledWhenNotClose/Windows/WindowRL","StuffThatCanBeDisabledWhenNotClose/Windows/WindowRR"}.Select(n=>host.transform.Find(n)).ToArray();
            Call(appearance,"BindRearWindows");
            var rearGlass=host.transform.Find("LocoS060_Body/windows").Cast<Transform>().Where(t=>t.name.StartsWith("Fairlie rear glass from ")).ToArray();
            if(rearWindows)
            {
                Check(nativeRear.All(t=>t!=null&&!t.gameObject.activeSelf),"Native rear glass, rear wipers and rear rain windows retire.");
                var fromRight=rearGlass.FirstOrDefault(t=>t.name.EndsWith("FR"));
                Check(rearGlass.Length==2&&fromRight!=null&&(host.transform.InverseTransformPoint(fromRight.position)-new Vector3(-.976f,3.105f,-3.484f)).sqrMagnitude<.000001f
                    &&Quaternion.Angle(Quaternion.Inverse(host.transform.rotation)*fromRight.rotation,Quaternion.Euler(0,180,0))<.01f,"Front glass turns about the cab centre onto the rear wall (front right to rear left).");
                // No car prefab offline: each rear wiper fails, is logged, and
                // does not stop the glass or the rest of the presentation.
                Check(!host.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Fairlie rear wiper from ")),"A missing prefab leaves no half-built rear wiper.");
            }
            else Check(rearGlass.Length==0&&nativeRear.All(t=>t!=null&&t.gameObject.activeSelf),"Switched off, the rear windows and wipers are untouched.");
            var upper=body.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="s060_taillight_upper").ToArray();
            Check(upper.Length==2&&upper.All(t=>!t.gameObject.activeSelf),"Both LMS LOD upper lamps retire in favour of the mirrored smokebox lamp.");
            Check((nativeHigh.position-new Vector3(0,3.36f,-8.68f)).sqrMagnitude<.000001f,"CC high lamp glass matches the opposed smokebox position.");
            Check(nativeHigh.GetComponent<MeshRenderer>()==nativeHighRenderer&&nativeHigh.GetComponent<MeshFilter>().sharedMesh==nativeHighMesh&&nativeHigh.gameObject.activeSelf,"Native high glass renderer and mesh references remain under the original light controller.");
            var lower=body.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="s060_taillight_lower_left"||t.name=="s060_taillight_lower_right").ToArray();
            Check(lower.Length==4&&lower.All(t=>!t.gameObject.activeSelf),"Both LODs of both native cab-end lower lamps retire; the rear end carries the front lower lamps.");
            var nativeLow=host.transform.Find("LocoS060_Headlights/RearSide/s060_headlight_glass_R_LO");
            Check((nativeLow.position-new Vector3(0,1.402f,-8.806f)).sqrMagnitude<.000001f,"CC low lamp glass matches the opposed front low lamp.");
            Check(host.GetComponentsInChildren(cc.GetType("CarChanger.Game.Components.AppliedChange",true),true).Length==0,"No independently saved CC arrangement was introduced.");
            // Explicit streaming/repaint calls exercise the same native CC helpers.
            Call(cab,"Refresh");Check(coal.GetComponentsInChildren(game.GetType("LocoResourceReceiver",true),false).Length==2&&coal.GetComponentsInChildren(game.GetType("ShovelCoalPile",true),true).Length==2,"Repaint/reapply retains exactly two finite pickups and two refill receivers.");
            Check(nativeCabRenderers.Select((r,i)=>r.gameObject.activeSelf&&r.sharedMaterials.SequenceEqual(nativeCabMaterials[i])).All(x=>x),"Fairlie refresh does not replace or recolour native doors, frames, glass or interior.");
            var next=Object.Instantiate(original,host.transform);Call(cab,"ApplyExternal",next);Check(pile.localPosition==pileHome&&coal.localPosition==coalHome,"Streaming rebind restores the previous external instance.");
            FairlieNativeAudit.Expect(coveredLid.gameObject.activeSelf&&leftHatch.GetComponent<BoxCollider>().enabled&&!external.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Fairlie rear decorative water hatch",StringComparison.Ordinal)),"Streaming rebind restores the previous instance's hatch lids and colliders.");
            FairlieNativeAudit.Expect(!next.transform.Find("Interactables/WaterHatchL/C_WaterHatchL/model").gameObject.activeSelf,"Streaming rebind hides the covered hatch lid on the new instance.");
            Call(cab,"ApplyExternal",external);Object.DestroyImmediate(next);
            var unloaded=Object.Instantiate(original,host.transform);Call(cab,"ApplyExternal",unloaded);Object.DestroyImmediate(unloaded);
            Call(cab,"ApplyExternal",external);Check(coal.GetComponentsInChildren(game.GetType("LocoResourceReceiver",true),false).Length==2,"Destroyed streamed instance does not prevent binding both next finite coal receivers.");
            Call(cab,"Dispose");Call(cab,"Dispose");Check(pile.localPosition==pileHome&&coal.localPosition==coalHome,"Repeated removal restores original supply transforms immediately.");
            FairlieNativeAudit.Expect(coveredLid.gameObject.activeSelf&&leftHatch.GetComponent<BoxCollider>().enabled&&!external.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Fairlie rear decorative water hatch",StringComparison.Ordinal)),"Removal restores the native left hatch lid and collider and removes the rear lid.");
            Check(ReferenceEquals(indicator.GetType().GetField("indicatorModels",All).GetValue(indicator),originalModels)&&coal.GetComponentsInChildren(game.GetType("ShovelCoalPile",true),true).Length==1,"Removal restores the original indicator stages and removes the extra shovel target.");
            Check(coal.Find("CoalRefillTarget").gameObject.activeSelf&&inside.transform.Find("Static/s060_cab").gameObject.activeSelf,"Native refill and static cabin restore on removal.");
            Check(external.GetComponentsInChildren<HingeJoint>(true).SequenceEqual(hinges),"Cab removal preserves the exact original joint instances.");
            Object.DestroyImmediate(detailCopy.gameObject);Call(appearance,"Dispose");Call(appearance,"Dispose");Check(root.GetComponentsInChildren<MeshRenderer>(true).Length==0,"Repeated removal clears all authored fixed bodywork.");
            Check(nativeRear.All(t=>t.gameObject.activeSelf)&&!host.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Fairlie rear glass from ")),"Removal restores the native rear glass, wipers and rain windows and removes the copies.");
            Check(upper.All(t=>t.gameObject.activeSelf)&&lower.All(t=>t.gameObject.activeSelf&&t.localPosition==Vector3.zero),"CC lamp removal restores both LODs' native visibility and transforms.");
            Check(host.GetComponentsInChildren<Rigidbody>(true).Length==nativeRigidbodies.Length,"Removal preserves physical ownership.");
            File.WriteAllText(Path.Combine(output,"car-changer-validation.json"),JsonUtility.ToJson(new Report{passed=true,checks=checks},true));return checks;
        }
        finally
        {
            if(cab!=null)Call(cab,"Dispose");if(appearance!=null)Call(appearance,"Dispose");if(model!=null)((IDisposable)model).Dispose();
            foreach(var item in owned)if(item!=null)Object.DestroyImmediate(item);owned.Clear();
        }
    }
}
#endif
