#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// 17 November in-game repair evidence: coplanar same-facing surfaces (z-fight),
// removed/retained parts and close-up renders of every reported area.
public static class XvHtvRepairAudit
{
    struct Tri{public int mesh;public Vector3 a,b,c,n;public float d;}
    static string PathOf(Transform t,Transform root){var names=new List<string>();for(var p=t;p!=null&&p!=root;p=p.parent)names.Add(p.name);names.Reverse();return string.Join("/",names);}
    // Same-facing, coplanar overlapping triangles from different renderers.
    // Opposite-facing pairs cannot fight under the culled native body shader.
    public static List<string> Coplanar(Transform root,Func<Transform,bool> include,float tolerance=.002f)
    {
        var filters=root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&include(f.transform)).ToArray();
        var tris=new List<Tri>();
        for(int m=0;m<filters.Length;m++)
        {
            var matrix=root.worldToLocalMatrix*filters[m].transform.localToWorldMatrix;var v=filters[m].sharedMesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var t=filters[m].sharedMesh.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];var cross=Vector3.Cross(b-a,c-a);if(cross.magnitude<2e-6f)continue;
                var n=cross.normalized;if(matrix.determinant<0)n=-n;tris.Add(new Tri{mesh=m,a=a,b=b,c=c,n=n,d=Vector3.Dot(n,a)});
            }
        }
        var buckets=new Dictionary<(int,int,int,int),List<int>>();
        (int,int,int,int) Key(Tri t,int dd)=>(Mathf.RoundToInt(t.n.x*20),Mathf.RoundToInt(t.n.y*20),Mathf.RoundToInt(t.n.z*20),Mathf.RoundToInt(t.d/Mathf.Max(tolerance,.0025f))+dd);
        for(int i=0;i<tris.Count;i++){var k=Key(tris[i],0);if(!buckets.TryGetValue(k,out var l))buckets[k]=l=new List<int>();l.Add(i);}
        var pairs=new Dictionary<(int,int),(int count,Vector3 sample)>();
        for(int i=0;i<tris.Count;i++)
            foreach(int dd in new[]{-1,0,1})
            {
                if(!buckets.TryGetValue(Key(tris[i],dd),out var list))continue;
                foreach(int j in list)
                {
                    if(j<=i||tris[j].mesh==tris[i].mesh)continue;var p=tris[i];var q=tris[j];
                    if(Vector3.Dot(p.n,q.n)<.995f||Mathf.Abs(p.d-q.d)>tolerance)continue;
                    if(!Overlap(p,q))continue;
                    var key=(Math.Min(p.mesh,q.mesh),Math.Max(p.mesh,q.mesh));pairs.TryGetValue(key,out var e);pairs[key]=(e.count+1,e.count==0?(p.a+p.b+p.c)/3:e.sample);
                }
            }
        return pairs.OrderByDescending(p=>p.Value.count).Select(p=>p.Value.count+" "+PathOf(filters[p.Key.Item1].transform,root)+" | "+PathOf(filters[p.Key.Item2].transform,root)+" at "+p.Value.sample.ToString("F3")).ToList();
    }
    static bool Overlap(Tri p,Tri q)
    {
        var u=Vector3.Cross(p.n,Mathf.Abs(p.n.y)<.9f?Vector3.up:Vector3.right).normalized;var w=Vector3.Cross(p.n,u);
        Vector2 P(Vector3 x)=>new Vector2(Vector3.Dot(x,u),Vector3.Dot(x,w));
        var A=new[]{P(p.a),P(p.b),P(p.c)};var B=new[]{P(q.a),P(q.b),P(q.c)};
        foreach(var poly in new[]{A,B})for(int i=0;i<3;i++)
        {
            var e=poly[(i+1)%3]-poly[i];var axis=new Vector2(-e.y,e.x).normalized;
            float a0=A.Min(x=>Vector2.Dot(x,axis)),a1=A.Max(x=>Vector2.Dot(x,axis)),b0=B.Min(x=>Vector2.Dot(x,axis)),b1=B.Max(x=>Vector2.Dot(x,axis));
            // Require a real shared area, not touching edges.
            if(a1<=b0+.003f||b1<=a0+.003f)return false;
        }
        return true;
    }
    public static void Geometry(GameObject template,Transform body,float shift,string output,Action<bool,string> check)
    {
        var root=template.transform;
        // Fixed bodywork at rest. Moving gear is excluded: its parts are separate
        // transforms whose coincidences change every frame.
        var report=Coplanar(root,t=>!PathOf(t,root).Contains("/Moving/"));
        File.WriteAllLines(Path.Combine(output,"repair-coplanar.txt"),report);
        ZFight(report,check,"template");
        var fixedBody=root.Find("Fixed body");
        var stretcher=fixedBody.Find("Front frame stretcher");check(stretcher!=null,"Front frame stretcher closes the chassis beneath the smokebox");
        var walls=new[]{stretcher}.Select(t=>t.GetComponent<MeshFilter>().sharedMesh).ToArray();
        float end=4.092069f+shift;
        foreach(float x in new[]{-.80f,-.5f,-.2f,0f,.2f,.5f,.80f})foreach(float y in new[]{.6f,.9f,1.2f,1.5f})
            check(walls.Any(m=>Hits(m,new Ray(new Vector3(x,y,end+1),Vector3.back),3f)),"Front view under the smokebox no longer sees through the open chassis at x="+x+" y="+y);
        foreach(int side in new[]{-1,1})
        {
            var frame=fixedBody.Find("Main plate frame "+side).GetComponent<MeshFilter>().sharedMesh.bounds;
            check(Mathf.Abs(frame.max.z-stretcher.GetComponent<MeshFilter>().sharedMesh.bounds.min.z)<.0005f,"Main frames run forward to the stretcher");
        }
        // Clears the front end wheels at full flange radius and the native beam.
        check(stretcher.GetComponent<MeshFilter>().sharedMesh.bounds.min.z>4.16f+1.50f+.70f,"Stretcher clears the front end wheel flange");
        // The brake-compressor valve (moved with the front shift) stays in front
        // of the stretched left tank's front face, reachable by hand as on stock.
        var tank=root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.name=="s060_tank_l");check(tank!=null,"Stretched native left tank is present");
        if(tank!=null)
        {
            var valve=XvHtvExternalAudit.BrakeCompressorHome+Vector3.forward*shift;var m=root.worldToLocalMatrix*tank.transform.localToWorldMatrix;
            var near=tank.sharedMesh.vertices.Select(m.MultiplyPoint3x4).Where(p=>Mathf.Abs(p.x-valve.x)<.12f&&Mathf.Abs(p.y-valve.y)<.12f).ToArray();
            check(near.Length>0&&valve.z>near.Max(p=>p.z),"Brake-compressor valve sits ahead of the stretched tank front, not inside it");
            check(near.Length>0&&valve.z-near.Max(p=>p.z)<.30f,"Brake-compressor valve stays mounted at the tank front");
        }
    }
    // Pairs that were reported as z-fighting under the running board/cab.
    static void ZFight(List<string> report,Action<bool,string> check,string scope)
    {
        foreach(var line in report)
        {
            bool authored=line.Contains("Running plate")||line.Contains("Extended bunker floor")||line.Contains("Enclosed native firebox")||line.Contains("Front frame stretcher")||line.Contains("Main plate frame");
            check(!authored,"No authored deck/bunker/firebox/frame surface shares a plane with another visible surface ("+scope+"): "+line);
        }
    }
    static bool Hits(Mesh mesh,Ray ray,float limit)
    {
        var v=mesh.vertices;var t=mesh.triangles;
        for(int i=0;i<t.Length;i+=3)
        {
            var a=v[t[i]];var e=v[t[i+1]]-a;var edge=v[t[i+2]]-a;var p=Vector3.Cross(ray.direction,edge);float det=Vector3.Dot(e,p);if(Mathf.Abs(det)<1e-8f)continue;
            var s=ray.origin-a;float u=Vector3.Dot(s,p)/det;if(u<0||u>1)continue;var q=Vector3.Cross(s,e);float w=Vector3.Dot(ray.direction,q)/det;if(w<0||u+w>1)continue;
            float d=Vector3.Dot(edge,q)/det;if(d>=0&&d<limit)return true;
        }
        return false;
    }
    // Actual native RotaryNonVR with an active Rigidbody/HingeJoint, as the
    // probe found in game. The production owner must move it and re-anchor.
    public static void DynamoJoint(System.Reflection.Assembly game,object presentation,float shift,Action<bool,string> check)
    {
        ControlJoint(game,presentation,shift,"Dynamo",new Vector3(-.5676674f,3.013545f,2.909274f),"dynamo valve",check);
        ControlJoint(game,presentation,shift,"BrakeCompressor",XvHtvExternalAudit.BrakeCompressorHome,"brake-compressor valve",check);
    }
    // The joint a native ButtonBase makes in Initialize: fixed
    // connected anchor, sprung 20 mm travel. Moving the parent alone pulls it back.
    public static void ReleaseJoint(System.Reflection.Assembly game,object presentation,Action<bool,string> check)
    {
        const System.Reflection.BindingFlags All=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static;
        var root=new GameObject("[active brake release fixture]");
        try
        {
            root.transform.SetPositionAndRotation(new Vector3(40,3,-25),Quaternion.identity);
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var release=new GameObject("BrakeCylinderRelease").transform;var interactables=new GameObject("Interactables").transform;interactables.SetParent(root.transform,false);
            release.SetParent(interactables,false);release.localPosition=new Vector3(.227f,.992f,-2.466f);
            var control=new GameObject("C brake_cylinder_release");control.transform.SetParent(release,false);control.transform.localPosition=new Vector3(.857f,0,0);control.transform.localRotation=Quaternion.Euler(0,-90,0);
            var rb=control.AddComponent<Rigidbody>();rb.useGravity=false;var joint=control.AddComponent<ConfigurableJoint>();joint.connectedBody=body;joint.autoConfigureConnectedAnchor=false;
            Physics.SyncTransforms();
            Vector3 Connected()=>body.transform.TransformPoint(joint.connectedAnchor);Vector3 Anchor()=>control.transform.TransformPoint(joint.anchor);
            var home=Anchor();check((Connected()-home).sqrMagnitude<1e-8f,"Fixture brake release starts anchored at its stock place");
            presentation.GetType().GetMethod("ApplyExternal",All).Invoke(presentation,new object[]{root});
            check((Anchor()-home-Vector3.forward*XvHtvExternalAudit.ReleaseShift).sqrMagnitude<1e-8f,"Brake release moves between the wheels");
            check((Connected()-Anchor()).sqrMagnitude<1e-8f,"Brake release joint moves with its handle, not pulled back to the wheel");
            presentation.GetType().GetMethod("BeforeExternalUnload",All).Invoke(presentation,new object[]{root});
            check((Anchor()-home).sqrMagnitude<1e-8f&&(Connected()-home).sqrMagnitude<1e-8f,"Restoring returns the brake release and its joint exactly");
        }
        finally{Object.DestroyImmediate(root);}
    }
    static void ControlJoint(System.Reflection.Assembly game,object presentation,float shift,string name,Vector3 stock,string label,Action<bool,string> check)
    {
        const System.Reflection.BindingFlags All=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Static;
        var root=new GameObject("[active external interactables fixture]");
        try
        {
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var interactables=new GameObject("Interactables").transform;interactables.SetParent(root.transform,false);
            var dynamo=new GameObject(name).transform;dynamo.SetParent(interactables,false);dynamo.localPosition=stock;
            var control=new GameObject("C_"+name);control.SetActive(false);control.transform.SetParent(dynamo,false);
            var rb=control.AddComponent<Rigidbody>();rb.useGravity=false;var hinge=control.AddComponent<HingeJoint>();hinge.connectedBody=body;
            var type=game.GetType("DV.CabControls.NonVR.RotaryNonVR",true);var impl=control.AddComponent(type);
            var baseType=game.GetType("DV.CabControls.RotaryBase",true);baseType.GetField("isInitialized",All).SetValue(impl,true);baseType.GetField("hj",All).SetValue(impl,hinge);baseType.GetField("rb",All).SetValue(impl,rb);
            control.SetActive(true);Physics.SyncTransforms();
            Vector3 Connected()=>body.transform.TransformPoint(hinge.connectedAnchor);Vector3 Anchor()=>control.transform.TransformPoint(hinge.anchor);
            var home=Anchor();check((Connected()-home).sqrMagnitude<1e-8f,"Fixture hinge starts anchored at the stock "+label);
            presentation.GetType().GetMethod("ApplyExternal",All).Invoke(presentation,new object[]{root});
            check((Anchor()-home-Vector3.forward*shift).sqrMagnitude<1e-8f,"Native "+label+" parent follows the shifted tank front");
            check((Connected()-Anchor()).sqrMagnitude<1e-8f,"Native jointed "+label+" is re-anchored at the shifted tank front, not pulled back inside the tank");
            presentation.GetType().GetMethod("BeforeExternalUnload",All).Invoke(presentation,new object[]{root});
            check((Anchor()-home).sqrMagnitude<1e-8f&&(Connected()-home).sqrMagnitude<1e-8f,"Restoring re-anchors the native "+label+" at its stock pose");
        }
        finally{Object.DestroyImmediate(root);}
    }
    public static void Markers(Transform preview,Transform car,Transform external)
    {
        var red=new Material(Shader.Find("Standard")){color=Color.red};
        foreach(string path in new[]{"Interactables/Dynamo","Interactables/BrakeCompressor","Interactables/WaterHatchL","Interactables/WaterHatchR"})
        {
            var t=external.Find(path);if(t==null)continue;
            var marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);Object.DestroyImmediate(marker.GetComponent<Collider>());marker.name="Native control root "+path;
            marker.transform.SetParent(preview,false);marker.transform.localPosition=car.InverseTransformPoint(t.position);marker.transform.localScale=Vector3.one*.10f;marker.GetComponent<Renderer>().sharedMaterial=red;
        }
    }
    static void Shoot(GameObject root,string output,IEnumerable<(string name,Vector3 target,Vector3 offset,float size)> views)
    {
        // The steering views leave only one engine enabled; show the whole car.
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))r.enabled=true;
        var lights=new List<GameObject>();
        foreach(var rot in new[]{Quaternion.Euler(45,-35,0),Quaternion.Euler(35,145,0),Quaternion.Euler(-60,0,0)})
        {var g=new GameObject("repair light");var l=g.AddComponent<Light>();l.type=LightType.Directional;l.intensity=lights.Count==0?1.3f:.55f;g.transform.rotation=rot;lights.Add(g);}
        RenderSettings.ambientLight=new Color(.5f,.5f,.5f);
        var go=new GameObject("repair camera");var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.85f,.86f,.88f);camera.orthographic=true;camera.nearClipPlane=.01f;
        var rt=new RenderTexture(1200,900,24);camera.targetTexture=rt;var image=new Texture2D(1200,900,TextureFormat.RGB24,false);
        try
        {
            foreach(var v in views)
            {
                camera.orthographic=v.size>0;if(v.size<0)camera.fieldOfView=-v.size;camera.orthographicSize=Mathf.Abs(v.size);camera.transform.position=v.target+v.offset;
                camera.transform.LookAt(v.target,Mathf.Abs(v.offset.normalized.y)>.98f?Vector3.forward:Vector3.up);camera.Render();
                var old=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,900),0,0);image.Apply();RenderTexture.active=old;
                File.WriteAllBytes(Path.Combine(output,"repair-"+v.name+".png"),image.EncodeToPNG());
            }
        }
        finally{Object.DestroyImmediate(go);Object.DestroyImmediate(rt);Object.DestroyImmediate(image);foreach(var l in lights)Object.DestroyImmediate(l);}
    }
    public static void Views(GameObject preview,string output,string tag,Action<bool,string> check)
    {
        var views=new List<(string,Vector3,Vector3,float)>
        {
            ("under-plate-L",new Vector3(-1.0f,1.55f,-.5f),new Vector3(-4,-1.6f,1.5f),1.6f),
            ("under-plate-R",new Vector3(1.0f,1.55f,-.5f),new Vector3(4,-1.6f,1.5f),1.6f),
            ("under-plate-front-R",new Vector3(1.0f,1.55f,4.5f),new Vector3(4,-1.6f,-1.5f),1.6f),
            ("pipe-front-R",new Vector3(1.0f,1.8f,8.4f),new Vector3(4,1.2f,1.8f),1.1f),
            ("pipe-front-L",new Vector3(-1.0f,1.8f,8.4f),new Vector3(-4,1.2f,1.8f),1.1f),
            ("pipe-cylinder-R",new Vector3(1.2f,1.45f,2.55f),new Vector3(4,1.6f,.4f),.75f),
            ("pipe-cylinder-top-R",new Vector3(1.2f,1.45f,2.55f),new Vector3(1.5f,4,.2f),.75f),
            ("under-cylinder-R",new Vector3(1.0f,.55f,2.55f),new Vector3(4,-.9f,.6f),1.2f),
            ("under-cylinder-side-R",new Vector3(.6f,.75f,2.55f),new Vector3(5,0,0),1.3f),
            ("under-cylinder-below",new Vector3(0,.6f,2.55f),new Vector3(.01f,-6,.4f),1.6f),
            ("hatches-top",new Vector3(0,2.9f,1.2f),new Vector3(0,8,.001f),3.0f),
            ("front-low-persp",new Vector3(0,.9f,6.0f),new Vector3(0,.5f,4.4f),-55f),
            ("front-low-persp-high",new Vector3(0,1.2f,6.0f),new Vector3(0,-.1f,4.6f),-60f),
            ("end-wheel-persp-L",new Vector3(-.95f,.75f,8.10f),new Vector3(-1.6f,-.05f,.35f),-42f),
            ("end-wheel-persp-L2",new Vector3(-.95f,.75f,8.10f),new Vector3(-1.5f,.25f,-.6f),-42f),
            ("end-wheel-persp-L-rear",new Vector3(-.95f,.75f,-2.95f),new Vector3(-1.6f,-.05f,.35f),-42f),
            ("brake-release-R",new Vector3(1.1f,.85f,-2.99f),new Vector3(5,.25f,0),.95f),
            ("brake-release-below",new Vector3(1.1f,1.0f,-2.99f),new Vector3(3,-1.2f,1.6f),.6f),
            ("dynamo-L",new Vector3(-.6f,3.0f,5.4f),new Vector3(-5,3.0f,0),3.6f),
            ("compressor-valve-L",new Vector3(-.85f,2.5f,5.6f),new Vector3(-2.2f,.8f,4.5f),1.2f),
            ("compressor-valve-front",new Vector3(-.6f,2.4f,5.6f),new Vector3(-.4f,.3f,6f),1.6f),
        };
        foreach(int group in new[]{0,1})for(int axle=0;axle<3;axle++)
        {float z=(group==0?-2.24f:4.16f)+(axle-1)*1.50f;views.Add(("wheel-L-g"+group+"a"+axle,new Vector3(-1.2f,.75f,z),new Vector3(-4,.6f,1.0f),.85f));views.Add(("wheel-R-g"+group+"a"+axle,new Vector3(1.2f,.75f,z),new Vector3(4,.6f,1.0f),.85f));}
        Shoot(preview,output,views.Select(v=>(tag+"-"+v.Item1,v.Item2,v.Item3,v.Item4)));
        var report=Coplanar(preview.transform,t=>!PathOf(t,preview.transform).Contains("/Moving/")&&!t.name.StartsWith("Native control root"),.008f);
        File.WriteAllLines(Path.Combine(output,"repair-coplanar-preview.txt"),report);ZFight(report,check,"with retained native cab/interior");
    }
    public static void CoalViews(GameObject preview,string output,Action<bool,string> check)
    {
        Shoot(preview,output,new[]{("coal45-top",new Vector3(0,3.2f,-4.5f),new Vector3(0,8,.001f),1.8f),("coal45-angle",new Vector3(0,3.0f,-4.4f),new Vector3(-3,4,-3),1.9f),("coal45-section",new Vector3(0,2.6f,-4.4f),new Vector3(-6,0,0),1.6f)});
    }
}
#endif
