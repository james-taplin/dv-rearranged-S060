using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using DV;
using DV.PointSet;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// Tests Unity's actual automatic LateUpdate scheduling, not manual ApplyPose.
// The car is an active transform proxy. Native rail/bogie components remain
// inactive, with no TrainCar, ECS, force application or gameplay scene.
public sealed class XvHtvMotionPlayerProbe : MonoBehaviour
{
    private const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private readonly List<string> checks=new List<string>();
    private readonly List<GameObject> owned=new List<GameObject>();
    private readonly Behaviour[] owners=new Behaviour[2];
    private readonly Transform[] frames=new Transform[2];
    private readonly Bogie[] carriers=new Bogie[2];
    private readonly PointSetTraveller[] travellers=new PointSetTraveller[2];
    private readonly Port[] phases=new Port[2];
    private readonly JArray samples=new JArray();
    private Transform car;
    private RailTrack track;
    private EquiPointSet points;
    private string output,runtimeHash;
    private Type motionType;
    private object Get(object o,string name)=>o.GetType().GetProperty(name,All)?.GetValue(o)??o.GetType().GetField(name,All)?.GetValue(o);
    private void Set(object o,string name,object value)=>o.GetType().GetField(name,All).SetValue(o,value);
    private void Call(object o,string method,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(o,args);
    private void Check(bool value,string label){if(!value)throw new Exception(label);checks.Add(label);}
    private static Transform Child(Transform parent,string path)
    {foreach(string name in path.Split('/')){var child=parent.Find(name);if(child==null){var go=new GameObject(name);go.transform.SetParent(parent,false);child=go.transform;}parent=child;}return parent;}
    public void Begin(string path){output=path;StartCoroutine(Run());}
    private IEnumerator Run()
    {
        Exception failure=null;
        try{Initialize();}catch(Exception error){failure=error;}
        if(failure!=null){Finish(failure);yield break;}
        string[] labels={"positive curve","negative curve","missing phase held","translated pitched rolled body","missing track neutral"};
        for(int step=0;step<labels.Length;step++)
        {
            try{Configure(step);}catch(Exception error){failure=error;}
            if(failure!=null){Finish(failure);yield break;}
            // A next-frame continuation works in the headless player; it
            // observes the previous frame's real automatic LateUpdate.
            yield return null;
            try{Verify(step,labels[step]);}catch(Exception error){failure=error;}
            if(failure!=null){Finish(failure);yield break;}
        }
        Finish(null);
    }
    private void Initialize()
    {
        string runtime=Environment.GetEnvironmentVariable("XVHTV_RUNTIME");
        using(var sha=SHA256.Create())using(var file=File.OpenRead(runtime))runtimeHash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
        motionType=Assembly.LoadFrom(runtime).GetType("RearrangedS060.S060XvHtvMotion",true);
        var host=new GameObject("[XV active car-level transform proxy]");owned.Add(host);car=host.transform;
        var rail=new GameObject("[XV inactive native rail inputs]");rail.SetActive(false);owned.Add(rail);track=rail.AddComponent<RailTrack>();
        points=new EquiPointSet();
        for(int group=0;group<2;group++)
        {
            frames[group]=Child(car,group==0?"Rear HP fixed engine":"Front LP fixed engine");BuildFrame(frames[group],group);frames[group].gameObject.SetActive(false);
            carriers[group]=Child(rail.transform,"native bogie "+group).gameObject.AddComponent<Bogie>();
            phases[group]=new Port("fixture"+group,new PortDefinition(PortType.READONLY_OUT,PortValueType.STATE,"CRANK_ROTATION"),.1f+group*.125f);
        }
        ConfigureTrack(1);
        for(int group=0;group<2;group++)
        {
            owners[group]=(Behaviour)host.AddComponent(motionType);
            Call(owners[group],"Bind",frames[group],car,carriers[group],phases[group],group);
        }
    }
    private void BuildFrame(Transform frame,int group)
    {
        var moving=Child(frame,"Moving");
        for(int axle=0;axle<3;axle++)
        {
            float z=(group==0?-1.35f:6.45f)+(axle-1)*1.65f;var a=Child(moving,"Axle "+axle);a.localPosition=new Vector3(0,.7f,z);
            foreach(int side in new[]{-1,1})
            {
                var wheel=Child(a,"Wheel "+side);
                if(axle==1)Child(wheel,"Native return pin").localPosition=new Vector3(side*1.3f,.03f,.15f);
            }
        }
        int outer=group==0?0:2;var drive=Child(moving,"Fixed drive "+outer);drive.localPosition=new Vector3(0,.7f,group==0?-3:8.1f);
        foreach(int side in new[]{-1,1})
        {
            Child(drive,"Crank "+side);
            foreach(string name in new[]{"Crosshead ","Piston rod ","Eccentric rod ","Radius rod ","Combination lever ","Valve spindle "})Child(moving,name+side);
            var main=Child(moving,"Main rod "+side+"/Native main rod");main.localPosition=Vector3.forward*.5f;
            for(int end=0;end<2;end++)Child(main,"Native big-end surface "+end).localPosition=new Vector3(0,.135675f,end==0?-.5f:.5f);
            for(int link=0;link<2;link++)
            {
                var rod=Child(moving,"Coupling rod "+side+" "+link+"/Native coupling rod");rod.localPosition=Vector3.forward*.5f;
                for(int end=0;end<2;end++)Child(rod,"Native big-end surface "+end).localPosition=new Vector3(0,.114063f,end==0?-.5f:.5f);
            }
        }
    }
    private void ConfigureTrack(int sign)
    {
        var data=new EquiPointSet.Point[201];double r=170;
        for(int i=0;i<data.Length;i++)
        {
            float q=-15+i*.15f,z=q+2.55f;double baseRoot=Math.Sqrt(r*r-3.9*3.9),root=Math.Sqrt(r*r-q*q);
            var local=new Vector3((float)((baseRoot-root)*sign),0,z);var forward=new Vector3((float)(q/r*sign),0,(float)(root/r));
            data[i]=new EquiPointSet.Point(new Vector3d(car.TransformPoint(local)),car.TransformDirection(forward),car.up,i);
        }
        points.points=data;points.RecalculateSpans();Set(track,"pointSet",points);
        for(int group=0;group<2;group++)
        {
            travellers[group]=new PointSetTraveller(points);travellers[group].MoveToSpan(data[group==0?74:126].span);
            Set(carriers[group],"track",track);Set(carriers[group],"traveller",travellers[group]);Set(carriers[group],"trackDirection",1);
            carriers[group].transform.position=(Vector3)travellers[group].worldPosition;
        }
    }
    private void Configure(int step)
    {
        if(step==3)car.SetPositionAndRotation(new Vector3(242.49f,113.29f,135.54f),new Quaternion(.0025818334f,.0716490149f,.004833732f,.9974218f));
        ConfigureTrack(step==1||step==3?-1:1);
        for(int group=0;group<2;group++)
        {
            if(step==2)Set(owners[group],"phase",null);
            else{phases[group].Value=.2f+step*.1f+group*.125f;Set(owners[group],"phase",phases[group]);}
            if(step==4)Set(carriers[group],"track",null);
        }
    }
    private void Verify(int step,string label)
    {
        for(int group=0;group<2;group++)
        {
            Check(owners[group].gameObject==car.gameObject&&owners[group].isActiveAndEnabled,"Motion owner is active at car level: "+label);
            Check(!frames[group].gameObject.activeInHierarchy,"Render activation does not gate motion owner: "+label);
            var updates=Get(owners[group],"Updates");Check(updates!=null&&(int)updates>=step+1,"Unity automatically invoked LateUpdate: "+label);
            Check((int)Get(owners[group],"LastFrame")>=Time.frameCount-1,"Latest automatic motion frame is current: "+label);
            int outer=group==0?0:2;var axle=frames[group].Find("Moving/Axle "+outer);float yaw=Mathf.DeltaAngle(0,axle.localEulerAngles.y);
            if(step==4)Check(Mathf.Abs(yaw)<.001f&&(int)Get(owners[group],"SampledAxles")==0,"Unavailable native track yields neutral steering");
            else
            {
                int sign=step==1||step==3?-1:1;float expected=(group==0?-1:1)*sign*1.87065f;
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw,expected))<.01f&&(int)Get(owners[group],"SampledAxles")==2,"Automatic native-track yaw is correct: "+label);
                Check(Mathf.Abs(axle.localPosition.x)>.001f&&Mathf.Abs(axle.localPosition.x)<=.185f+.0001f,"Automatic native-track sideplay respects end limit: "+label);
            }
            float expectedTurns=step==2?.3f+group*.125f:phases[group].Value;
            Check(Mathf.Abs((float)Get(owners[group],"LastTurns")-expectedTurns)<.0001f,"Native phase or held phase reaches automatic motion: "+label);
            var drive=frames[group].Find("Moving/Fixed drive "+outer);Check(Quaternion.Angle(drive.localRotation,Quaternion.identity)<.001f,"Fixed drive bearings stay rigid: "+label);
            for(int a=0;a<3;a++)foreach(int side in new[]{-1,1})
            {
                var seat=(Transform)motionType.GetMethod("OilSeat",All).Invoke(owners[group],new object[]{a,side});
                Check(seat!=null&&Vector3.Dot(seat.up,frames[group].up)>.9999f,"Moving big-end oil seat stays upright: "+label);
            }
            samples.Add(new JObject{["case"]=label,["group"]=group,["frame"]=Time.frameCount,["updates"]=(int)updates,["yawDeg"]=yaw,["sideplayM"]=axle.localPosition.x,["turns"]=(float)Get(owners[group],"LastTurns")});
        }
    }
    private void Finish(Exception failure)
    {
        var report=new JObject{["passed"]=failure==null,["runtimeSha256"]=runtimeHash,["checks"]=checks.Count,["nativeMonoBehaviourFrames"]=samples.Count/2,["samples"]=samples,["error"]=failure?.ToString(),["gameLaunched"]=false,["installed"]=false,["limits"]="Reused private Unity player. Actual candidate MonoBehaviour and native Port/Bogie/PointSet types. Active car transform proxy with inactive render frames and native rail inputs. No meshes, TrainCar.Awake, rail forces or gameplay scene. Separate exact-mesh audit covers render geometry."};
        File.WriteAllText(output,report.ToString());foreach(var item in owned)if(item!=null)Object.DestroyImmediate(item);Application.Quit(failure==null?0:1);
    }
}
