#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Fixed-frame compound plumbing. Native neck sections and cylinder lips
    // determine the ends; existing swept-pipe/sleeve methods form the joins.
    internal static class S060XvHtvPipes
    {
        internal sealed class Neck {internal int Side;internal Vector3[] Top,Cut;}
        internal const int Sides=32;
        internal const float AdmissionRadius=.110f,ExhaustRadius=.085f;
        internal static void Build(Transform root,Transform parent,Neck[] necks,Material material,List<Mesh> owned,float shift)
        {
            Vector3 Inlet(string group,int side)=>root.InverseTransformPoint(root.Find(group+"/Fixed/Native cylinder inlet "+side).position);
            foreach(var neck in necks)
            {
                int side=neck.Side;float front=3.167912f+shift;
                var profile=S060SteamSleeve.PipeProfile(neck.Cut);
                var cut=new Vector3((profile.Min(p=>p.x)+profile.Max(p=>p.x))*.5f,2.10f,(profile.Min(p=>p.z)+profile.Max(p=>p.z))*.5f);
                var start=new Vector3(side*.88f,1.94f,cut.z);
                // Actual native faceted neck -> broad collar -> gently reduced
                // run. The first ring overlaps the native wall by the existing
                // sleeve fitter's sub-millimetre allowance, with no open gap.
                Vector3[] Ring(Vector3 centre,float radius)=>Enumerable.Range(0,64).SelectMany(i=>new[]{i,(i+1)%64}.Select(j=>centre+new Vector3(Mathf.Cos(j*2*Mathf.PI/64),0,Mathf.Sin(j*2*Mathf.PI/64))*radius)).ToArray();
                var adapter=new Mesh{name="XV HTV fitted native smokebox collar "+side};
                owned.Add(adapter);
                S060SteamSleeve.Fit(adapter,neck.Top,neck.Cut,Ring(start+Vector3.up*.055f,.130f),Ring(start,.130f));
                SteelUv(adapter);Draw(parent,"Native fitted smokebox collar "+side,adapter,material,owned);
                var hp=Inlet("Rear HP fixed engine",side);var lp=Inlet("Front LP fixed engine",side);
                var admission=S060MeyerExhaustPipe.SmoothCentres(new[]{start,new Vector3(side*.88f,1.43f,front),new Vector3(side*1.18f,1.43f,front-.22f),
                    new Vector3(side*1.18f,1.43f,hp.z+.35f),new Vector3(hp.x,1.43f,hp.z),hp-Vector3.up*.008f},.20f);
                var radii=new float[admission.Length];float length=0;
                for(int i=0;i<radii.Length;i++)
                {if(i>0)length+=Vector3.Distance(admission[i],admission[i-1]);radii[i]=Mathf.Lerp(.130f,AdmissionRadius,Mathf.SmoothStep(0,1,Mathf.Clamp01(length/.55f)));}
                Draw(parent,"Swept HP admission "+side,S060MeyerExhaustPipe.Tube(admission,radii,Sides),material,owned);
                // The separate LP return stays immediately inboard of the HP
                // run, then enters the concealed lower smokebox/blastpipe area.
                var landing=new Vector3(side*.97f,1.40f,lp.z+.60f);
                var c1=lp+Vector3.up*.12f;var c2=landing-Vector3.forward*.22f;
                var lead=Enumerable.Range(0,25).Select(i=>{float t=i/24f,s=1-t;return s*s*s*lp+3*s*s*t*c1+3*s*t*t*c2+t*t*t*landing;}).ToArray();
                var tail=S060MeyerExhaustPipe.SmoothCentres(new[]{landing,new Vector3(side*.97f,1.40f,front+.12f),
                    new Vector3(side*.48f,1.40f,front+.12f),new Vector3(side*.48f,1.90f,front+.12f)},.18f);
                var exhaust=lead.Concat(tail.Skip(1)).ToArray();
                var sizes=Enumerable.Range(0,exhaust.Length).Select(i=>i<25?Mathf.Lerp(.055f,ExhaustRadius,Mathf.SmoothStep(0,1,i/24f)):ExhaustRadius).ToArray();
                Draw(parent,"Swept LP exhaust "+side,S060MeyerExhaustPipe.Tube(exhaust,sizes,Sides),material,owned);
                var port=root.Find("Front LP fixed engine/Fixed/Native cylinder inlet "+side);
                float flange=Mathf.Max(port.localScale.x,port.localScale.z)*.5f+.005f;
                Draw(parent,"Native fitted LP chest collar "+side,S060MeyerExhaustPipe.Tube(new[]{lp+Vector3.up*.002f,lp+Vector3.up*.014f},new[]{flange,.065f},Sides),material,owned);
                foreach(var item in new[]{(name:"Smokebox pipe seat ",p:cut),(name:"HP pipe seat ",p:hp),(name:"LP pipe seat ",p:lp)})
                    S060XvHtvModel.Group(parent,item.name+side).localPosition=item.p;
            }
        }
        internal static void RunningPlate(Transform parent,Material material,List<Mesh> owned,float shift)
        {
            // Deliberate penetrations around the swept pipes. Solid deck must
            // not intersect their walls where they descend beneath the tanks.
            float a=2.98f+shift,b=3.56f+shift,end=4.082069f+shift;
            var boxes=new List<(float x0,float x1,float z0,float z1)>{(-1.25f,1.25f,S060XvHtvPlan.CabFront,a),(-1.25f,1.25f,b,end)};
            foreach(var x in new[]{(-1.25f,-1.08f),(-.70f,-.65f),(-.30f,.30f),(.65f,.70f),(1.08f,1.25f)})boxes.Add((x.Item1,x.Item2,a,b));
            var mesh=new S060MeyerBodywork.Builder();foreach(var box in boxes)mesh.Box(new Vector3(box.x0,1.60f,box.z0),new Vector3(box.x1,1.66f,box.z1));
            var plate=new Mesh{name="XV HTV running plate with steam-pipe apertures"};plate.SetVertices(mesh.V);plate.SetTriangles(mesh.T,0);plate.RecalculateNormals();SteelUv(plate);
            Draw(parent,"Running plate with pipe apertures",plate,material,owned);
        }
        private static void SteelUv(Mesh mesh)
        {
            var p=mesh.vertices;mesh.uv=p.Select(v=>new Vector2(.6840f+Mathf.Repeat(v.z*.15f,.005f),.8920f+Mathf.Repeat(v.y*.15f,.005f))).ToArray();mesh.RecalculateTangents();mesh.RecalculateBounds();
        }
        private static void Draw(Transform parent,string name,Mesh mesh,Material material,List<Mesh> owned)
        {
            if(!owned.Contains(mesh))owned.Add(mesh);mesh.name=name;mesh.RecalculateTangents();mesh.RecalculateBounds();var t=S060XvHtvModel.Group(parent,name);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
#endif
