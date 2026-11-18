#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Preserve the stock S060 jacket, bands, smokebox and all of its cast-in
    // detail. Only the clean middle jacket repeats to fill the longer barrel.
    internal static class S060XvHtvNativeBoiler
    {
        internal static S060XvHtvPipes.Neck[] Build(Transform body,Transform parent,float shift,List<Mesh> owned)
        {
            var parts=S060XvHtvFixtures.NamedParts(body);var car=body.parent;
            var rear=parts["s060_boiler_jacket_3"];var middle=parts["s060_boiler_jacket_2"];var front=parts["s060_boiler_jacket_1"];
            var rearBand=parts["s060_boiler_band_2"];var frontBand=parts["s060_boiler_band_1"];
            var rb=S060XvHtvFixtures.ReferencedBounds(rear,car);var mb=S060XvHtvFixtures.ReferencedBounds(middle,car);
            var bb=S060XvHtvFixtures.ReferencedBounds(frontBand,car);var rbb=S060XvHtvFixtures.ReferencedBounds(rearBand,car);
            Vector3 Front(Vector3 p)=>p+Vector3.forward*shift;
            // Keep the stock cab-end jacket unchanged; all forward sections
            // meet it at the same native height. No vertical shear or cab lift.
            S060XvHtvFixtures.Alias(rear,car,parent,p=>p,owned,"s060_boiler_jacket_3");
            S060XvHtvFixtures.Alias(front,car,parent,Front,owned,"s060_boiler_jacket_1");
            S060XvHtvFixtures.Alias(rearBand,car,parent,p=>p,owned,"s060_boiler_band_2");
            S060XvHtvFixtures.Alias(frontBand,car,parent,Front,owned,"s060_boiler_band_1");
            float start=rbb.max.z,end=bb.min.z+shift,gap=bb.size.z;
            int bays=Mathf.Max(1,Mathf.RoundToInt((end-start+gap)/(mb.size.z+gap)));
            float length=(end-start-gap*(bays-1))/bays;
            for(int bay=0;bay<bays;bay++)
            {
                float begin=start+bay*(length+gap),scale=length/mb.size.z;
                S060XvHtvFixtures.Alias(middle,car,parent,p=>new Vector3(p.x,p.y,begin+(p.z-mb.min.z)*scale),owned,
                    bay==0?"s060_boiler_jacket_2":"s060_boiler_jacket_2 extension "+bay,
                    pointNormal:(p,n)=>new Vector3(n.x,n.y,n.z/scale).normalized);
                if(bay+1<bays)
                {float dz=begin+length-bb.min.z;S060XvHtvFixtures.Alias(frontBand,car,parent,p=>p+Vector3.forward*dz,owned,"s060_boiler_band extension "+bay);}
            }
            // LMS leaves the real smokebox and dynamo casting in s060_body.
            // Borrow their complete native front triangles, never the old
            // chassis/steps or already separated fittings.
            bool FrontCore(Bounds b)=>b.min.z>=2.55f&&b.min.y>=1.65f&&Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))<1f;
            var temporary=new GameObject("[XV HTV private native neck donor]");temporary.SetActive(false);temporary.transform.SetParent(car,false);
            var necks=new List<S060XvHtvPipes.Neck>();Mesh raw=null;
            try
            {
                // Measure/cut the complete native branch before selecting front
                // islands; a partial selection loses its connected wall profile.
                S060XvHtvFixtures.Alias(parts["s060_body"],car,temporary.transform,p=>p,owned,"s060_body");
                var donor=temporary.transform.Find("s060_body").GetComponent<MeshFilter>();raw=donor.sharedMesh;var originalNormals=raw.normals;
                using(var fit=S060BodyPipes.Apply(temporary.transform,Vector3.zero,true,false))
                {
                    foreach(int side in new[]{-1,1})necks.Add(new S060XvHtvPipes.Neck{Side=side,Top=fit.BoilerSection(side,S060PipeGeometry.BoilerCutY+.012f).Select(Front).ToArray(),Cut=fit.BoilerSection(side,S060PipeGeometry.BoilerCutY).Select(Front).ToArray()});
                    // The native cutter appends clip vertices. Preserve the
                    // stock normals on every untouched vertex, including the
                    // smooth smokebox; only the new cut faces need new normals.
                    var normals=donor.sharedMesh.normals;Array.Copy(originalNormals,normals,originalNormals.Length);donor.sharedMesh.normals=normals;
                    S060XvHtvFixtures.Alias(donor,car,parent,Front,owned,"Native S060 smokebox and front castings",islandKeep:FrontCore);
                }
            }
            finally{S060FairlieCarChanger.DestroyOwned(temporary);if(raw!=null){owned.Remove(raw);S060FairlieCarChanger.DestroyOwned(raw);}}
            LowerPressureShell(parent,parts["s060_body"].GetComponent<Renderer>().sharedMaterials,owned,.16f,2.72f+shift);
            return necks.ToArray();
        }

        // The stock jacket is open below the tanks. Close only its hidden lower
        // pressure vessel, with smooth per-vertex normals rather than the old
        // faceted full replacement tube. The native visible jacket stays outside.
        private static void LowerPressureShell(Transform parent,Material[] materials,List<Mesh> owned,float rear,float front)
        {
            const int sides=96;const float radius=.710f;var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            for(int ring=0;ring<2;ring++)for(int i=0;i<sides;i++)
            {
                float angle=i*2*Mathf.PI/sides;var normal=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                v.Add(new Vector3(normal.x*radius,S060XvHtvPlan.BoilerY+normal.y*radius,ring==0?rear:front));n.Add(normal);uv.Add(new Vector2(.6868f,.8948f));
            }
            for(int i=0;i<sides;i++)
            {int next=(i+1)%sides;t.AddRange(new[]{i,next,sides+next,i,sides+next,sides+i});}
            var mesh=new Mesh{name="XV HTV smooth lower pressure shell",vertices=v.ToArray(),normals=n.ToArray(),uv=uv.ToArray(),triangles=t.ToArray()};mesh.RecalculateBounds();owned.Add(mesh);
            var part=S060XvHtvModel.Group(parent,"Smooth enclosed pressure shell");part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }

        internal static void EncloseFirebox(Transform parent,Material surface,List<Mesh> owned)
        {
            // The actual native interior extends to z+.038 and y1.22. Behind the
            // cab front (z -1.24) the retained native cab/ashpan and interior
            // casing already enclose it; overlapping them fought in depth. Only
            // the lower ashpan runs back under the cab, 27 mm outboard of the
            // native ashpan sides (x .533) so no face shares their plane. Keep its
            // rear firedoor open; close every exterior sightline with a stepped
            // lower ashpan safely inside the wheel faces and upper cladding.
            const float back=-1.24f,floorBack=-1.95f,front=.16f,bottom=1.16f,shoulder=1.60f,top=2.88f,lower=.56f,upper=.54f;
            var b=new S060MeyerBodywork.Builder();
            foreach(int side in new[]{-1,1})
            {
                b.Quad(new Vector3(side*lower,bottom,floorBack),new Vector3(side*lower,bottom,front),new Vector3(side*lower,shoulder,front),new Vector3(side*lower,shoulder,floorBack),Vector3.right*side);
                b.Quad(new Vector3(side*upper,shoulder,back),new Vector3(side*upper,shoulder,front),new Vector3(side*upper,top,front),new Vector3(side*upper,top,back),Vector3.right*side);
                // The 20 mm step between lower and upper walls lies in the deck's
                // underside plane; the deck itself closes it.
            }
            b.Quad(new Vector3(-lower,bottom,front),new Vector3(lower,bottom,front),new Vector3(lower,shoulder,front),new Vector3(-lower,shoulder,front),Vector3.forward);
            b.Quad(new Vector3(-upper,shoulder,front),new Vector3(upper,shoulder,front),new Vector3(upper,top,front),new Vector3(-upper,top,front),Vector3.forward);
            b.Quad(new Vector3(-lower,bottom,floorBack),new Vector3(lower,bottom,floorBack),new Vector3(lower,bottom,front),new Vector3(-lower,bottom,front),Vector3.down);
            b.Quad(new Vector3(-upper,top,back),new Vector3(upper,top,back),new Vector3(upper,top,front),new Vector3(-upper,top,front),Vector3.up);
            var mesh=new Mesh{name="XV HTV exterior firebox enclosure"};mesh.SetVertices(b.V);mesh.SetTriangles(b.T,0);mesh.uv=Enumerable.Repeat(new Vector2(.6868f,.8948f),b.V.Count).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var part=S060XvHtvModel.Group(parent,"Enclosed native firebox and ashpan");part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
        }
    }
}
#endif
