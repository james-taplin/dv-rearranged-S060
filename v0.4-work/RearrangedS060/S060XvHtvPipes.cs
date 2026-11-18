#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Fixed-frame compound plumbing. The native smokebox neck sets the
    // admission start; both cylinder passages are internal behind the frames.
    internal static class S060XvHtvPipes
    {
        internal sealed class Neck {internal int Side;internal Vector3[] Top,Cut;}
        internal const int Sides=32;
        internal const float AdmissionRadius=.110f,ExhaustRadius=.085f,NeckRadius=.125f;
        internal const float PlateUnderside=1.60f,PlateTop=1.66f,PlateHalfWidth=1.23f,RunY=1.43f;
        internal const float HpRunX=1.18f,HpRiseX=1.00f,LpRunX=.95f,LpRiseX=.38f;
        internal static float Front(float shift)=>3.167912f+shift;
        internal static float LpRiseZ(float shift)=>Front(shift)-1.22f;
        // Deck apertures: the vertical HP descent below each native neck and
        // the LP rise into the barrel. Each is mirrored about the centreline.
        internal static (float x0,float x1,float z0,float z1)[] Holes(float shift)
        {
            float f=Front(shift),lp=LpRiseZ(shift),neck=.70521827f;
            var right=new[]{(x0:neck-NeckRadius-.025f,x1:neck+NeckRadius+.035f,z0:f-NeckRadius-.025f,z1:f+NeckRadius+.025f),
                (x0:LpRiseX-ExhaustRadius-.015f,x1:LpRiseX+ExhaustRadius+.015f,z0:lp-ExhaustRadius-.015f,z1:lp+ExhaustRadius+.015f)};
            return right.Concat(right.Select(h=>(-h.x1,-h.x0,h.z0,h.z1))).ToArray();
        }
        internal static void Build(Transform root,Transform parent,Neck[] necks,Material material,List<Mesh> owned,float shift)
        {
            Vector3 Inlet(string group,int side)=>root.InverseTransformPoint(root.Find(group+"/Fixed/Native cylinder inlet "+side).position);
            foreach(var neck in necks)
            {
                int side=neck.Side;float front=Front(shift);
                var profile=S060SteamSleeve.PipeProfile(neck.Cut);
                var cut=new Vector3((profile.Min(p=>p.x)+profile.Max(p=>p.x))*.5f,2.10f,(profile.Min(p=>p.z)+profile.Max(p=>p.z))*.5f);
                // Native faceted neck -> straight round reducer directly beneath
                // it, as on the Fairlie. No lateral shear in the transition.
                Vector3[] Ring(Vector3 centre,float radius)=>Enumerable.Range(0,64).SelectMany(i=>new[]{i,(i+1)%64}.Select(j=>centre+new Vector3(Mathf.Cos(j*2*Mathf.PI/64),0,Mathf.Sin(j*2*Mathf.PI/64))*radius)).ToArray();
                var start=new Vector3(cut.x,cut.y-.110f,cut.z);
                // Match the measured native neck so the reducer runs straight
                // down; the pipe starts flush with the sleeve's 8 mm outer wall.
                float neckRadius=Mathf.Clamp(profile.Average(p=>new Vector2(p.x-cut.x,p.z-cut.z).magnitude),.085f,NeckRadius);
                var adapter=new Mesh{name="XV HTV fitted native smokebox collar "+side};owned.Add(adapter);
                S060SteamSleeve.Fit(adapter,neck.Top,neck.Cut,Ring(cut+Vector3.down*.095f,neckRadius),Ring(start,neckRadius));
                SteelUv(adapter);Draw(parent,"Native fitted smokebox collar "+side,adapter,material,owned);
                var hp=Inlet("Rear HP fixed engine",side);var lp=Inlet("Front LP fixed engine",side);
                // Admission: straight down through the deck, outboard beneath the
                // tank, then into the deck above the HP chest (internal passage).
                var admission=S060MeyerExhaustPipe.SmoothCentres(new[]{start,new Vector3(cut.x,RunY,cut.z),new Vector3(side*HpRunX,RunY,cut.z-.30f),
                    new Vector3(side*HpRunX,RunY,hp.z+.30f),new Vector3(side*HpRiseX,RunY,hp.z),new Vector3(side*HpRiseX,PlateUnderside-.0005f,hp.z)},.16f);
                var radii=new float[admission.Length];float length=0;
                for(int i=0;i<radii.Length;i++)
                {if(i>0)length+=Vector3.Distance(admission[i],admission[i-1]);radii[i]=Mathf.Lerp(neckRadius+.008f,AdmissionRadius,Mathf.SmoothStep(0,1,Mathf.Clamp01(length/.55f)));}
                Draw(parent,"Swept HP admission "+side,S060MeyerExhaustPipe.Tube(admission,radii,Sides),material,owned);
                // LP return: from the deck above the LP chest, inboard of the HP
                // run, then up between the tanks into the concealed barrel space.
                float rise=LpRiseZ(shift);
                var exhaust=S060MeyerExhaustPipe.SmoothCentres(new[]{new Vector3(side*LpRunX,PlateUnderside-.0005f,lp.z),new Vector3(side*LpRunX,RunY,lp.z),
                    new Vector3(side*LpRunX,RunY,rise),new Vector3(side*LpRiseX,RunY,rise),new Vector3(side*LpRiseX,1.95f,rise)},.15f);
                Draw(parent,"Swept LP exhaust "+side,S060MeyerExhaustPipe.Tube(exhaust,Enumerable.Repeat(ExhaustRadius,exhaust.Length).ToArray(),Sides),material,owned);
                foreach(var item in new[]{(name:"Smokebox pipe seat ",p:cut),(name:"HP pipe seat ",p:hp),(name:"LP pipe seat ",p:lp)})
                    S060XvHtvModel.Group(parent,item.name+side).localPosition=item.p;
            }
        }
        internal static void RunningPlate(Transform parent,Material material,List<Mesh> owned,float shift)
        {
            // Inset from the native tank skirt (x 1.242/1.253) so the plate edge
            // never shares its plane. Apertures pass the swept pipes only.
            float end=4.082069f+shift;var holes=Holes(shift);
            var cuts=new SortedSet<float>{S060XvHtvPlan.CabFront,end};foreach(var h in holes){cuts.Add(h.z0);cuts.Add(h.z1);}
            var zs=cuts.ToArray();var mesh=new S060MeyerBodywork.Builder();
            for(int i=0;i+1<zs.Length;i++)
            {
                float z0=zs[i],z1=zs[i+1],mid=(z0+z1)/2;float x=-PlateHalfWidth;
                foreach(var h in holes.Where(h=>mid>h.z0&&mid<h.z1).OrderBy(h=>h.x0))
                {if(h.x0>x)mesh.Box(new Vector3(x,PlateUnderside,z0),new Vector3(h.x0,PlateTop,z1));x=Mathf.Max(x,h.x1);}
                mesh.Box(new Vector3(x,PlateUnderside,z0),new Vector3(PlateHalfWidth,PlateTop,z1));
            }
            var plate=new Mesh{name="XV HTV running plate with steam-pipe apertures"};plate.SetVertices(mesh.V);plate.SetTriangles(mesh.T,0);plate.RecalculateNormals();SteelUv(plate);
            Draw(parent,"Running plate with pipe apertures",plate,material,owned);
        }
        internal static void SteelUv(Mesh mesh)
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
