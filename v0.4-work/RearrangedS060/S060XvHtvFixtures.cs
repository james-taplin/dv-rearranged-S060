#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // LMS owns the named donors. Only render geometry is borrowed into the
    // per-car DVCC template; native controls/windows/readers stay on the car.
    internal static class S060XvHtvFixtures
    {
        private static readonly HashSet<string> replaced=new HashSet<string>(StringComparer.Ordinal)
        {
            "s060_body","s060_bunker","s060_tank_l","s060_tank_r","s060_tank_floor",
            "s060_tank_mount","s060_tank_mount_upper_mount","s060_tank_mount_lower_mount",
            "s060_steam_dome","s060_sand_dome_f","s060_sand_dome_r","s060_sand_pipes_f","s060_sand_pipes_r",
            "s060_stack","s060_bell","s060_bell_clapper","s060_whistle_l","s060_whistle_r","s060_whistle_bracket","s060_whistle_linkage",
            "s060_boiler_jacket_1","s060_boiler_jacket_2","s060_boiler_jacket_3","s060_boiler_band_1","s060_boiler_band_2",
            "s060_air_pump","s060_air_pipes_1","s060_lubricator","s060_front_left_handle","s060_smokebox_bolts","s060_smokebox_door",
            "s060_dynamo_to_headlight","s060_dynamo_to_headlight_ctrl",
            "s060_bumper","s060_pilot","s060_cylinder_left","s060_cylinder_right","s060_branch_pipe_l","s060_branch_pipe_r",
            "s060_headlight","s060_headlight_bracket","s060_headlight_lower_left","s060_headlight_lower_right",
            "s060_taillight_upper","s060_taillight_lower_left","s060_taillight_lower_right",
            "s060_equalizer_pipe","s060_rear_subframe_left","s060_rear_subframe_right","s060_brake_shoes"
        };
        internal static bool Retires(Renderer renderer)
        {
            string name=renderer.name;int lod=name.IndexOf("_LOD",StringComparison.Ordinal);if(lod>=0)name=name.Substring(0,lod);
            return replaced.Contains(name)||name.StartsWith("s060_caliper_",StringComparison.Ordinal);
        }
        internal static List<(Renderer r,bool enabled)> HideReplaced(Transform body)
        {
            var homes=new List<(Renderer,bool)>();
            foreach(var r in body.GetComponentsInChildren<MeshRenderer>(true).Where(Retires)){homes.Add((r,r.enabled));r.enabled=false;}
            return homes;
        }
        internal static Dictionary<string,MeshFilter> NamedParts(Transform body)
        {
            var root=body.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("s060_split_body",StringComparison.Ordinal)&&t.name.IndexOf("LOD",StringComparison.OrdinalIgnoreCase)<0);
            if(root==null)throw new InvalidOperationException("XV HTV requires Loco Mesh Splitter's named S060 LOD0 parts.");
            return root.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f.name,StringComparer.Ordinal);
        }
        // Keep the cab, the native water-filler opening and the front ladders
        // rigid; extend only the tank bay between filler and front. Native
        // hatch levers own jointed Rigidbodies that cannot follow a moved
        // parent, so their opening stays at the native datum instead.
        internal const float FillerClear=.45f,TankBayFront=2.40f;
        internal static float TankZ(float z,float shift)=>z+shift*Mathf.Clamp01((z-FillerClear)/(TankBayFront-FillerClear));
        internal static void MoveLighting(Transform car,Transform body,float shift,List<(Transform part,Vector3 position)> homes)
        {
            var lights=car.Find("LocoS060_Headlights/FrontSide")??throw new InvalidOperationException("Native front headlight group missing.");
            void Move(Transform part,Vector3 offset)
            {if(!homes.Any(h=>h.part==part))homes.Add((part,part.localPosition));part.position+=car.TransformVector(offset);}
            Move(lights,Vector3.forward*shift);
            foreach(var t in body.GetComponentsInChildren<Transform>(true))
                if(t.name=="s060_headlight"||t.name=="s060_headlight_bracket")Move(t,Vector3.forward*shift);
                else if(t.name=="s060_headlight_lower_left"||t.name=="s060_headlight_lower_right")Move(t,Vector3.forward*shift);
                else if(t.name=="s060_gauge_lubricator_glass")Move(t,Vector3.forward*shift+Vector3.down*.020f);
        }
        internal static S060XvHtvPipes.Neck[] Build(Transform body,Transform root,float shift,List<Mesh> owned)
        {
            var parts=NamedParts(body);var car=body.parent;var parent=S060XvHtvModel.Group(root,"Native S060 fixtures");
            MeshFilter Part(string name)=>parts.TryGetValue(name,out var f)?f:throw new InvalidOperationException("Missing native LMS fitting: "+name);
            void Copy(string name,Func<Vector3,Vector3> map,string alias=null)=>Alias(Part(name),car,parent,map,owned,alias??name,name=="s060_tank_l"||name=="s060_tank_r",name=="s060_bunker");
            Vector3 Front(Vector3 p)=>p+Vector3.forward*shift;
            Vector3 Tank(Vector3 p)=>new Vector3(p.x,p.y,TankZ(p.z,shift));
            foreach(string name in new[]{"s060_tank_l","s060_tank_r"})Copy(name,Tank);
            Copy("s060_bunker",p=>new Vector3(p.x,p.y,S060XvHtvPlan.BunkerZ(p.z)));
            var necks=S060XvHtvNativeBoiler.Build(body,parent,shift,owned);
            // Support already relocated the native lamp transforms. Transfer
            // their housings at those exact poses; glass/controllers stay native.
            foreach(string name in new[]{"s060_headlight","s060_headlight_bracket","s060_headlight_lower_left","s060_headlight_lower_right","s060_taillight_upper","s060_taillight_lower_left","s060_taillight_lower_right"})Copy(name,p=>p);
            foreach(string name in new[]{"s060_front_left_handle","s060_smokebox_bolts","s060_stack","s060_bell"})Copy(name,Front);
            var pump=Part("s060_air_pump");var pumpCentre=ReferencedBounds(pump,car).center;var pumpRotation=Quaternion.Euler(90,0,0);
            Alias(pump,car,parent,p=>new Vector3(-.38f,1.875f,4.092069f+shift-1f)+pumpRotation*((p-pumpCentre)*.70f),owned,"Front horizontal air compressor",false,false,n=>pumpRotation*n);
            // The lubricator's mounting face (y 1.598) would share the deck
            // underside; hang it 20 mm lower; its 1.610 m inner face then clears the deck underside too.
            Copy("s060_lubricator",p=>p+Vector3.forward*shift+Vector3.down*.020f);
            Copy("s060_air_pipes_1",p=>p+Vector3.forward*shift);
            foreach(string name in new[]{"s060_whistle_l","s060_whistle_r","s060_whistle_bracket","s060_whistle_linkage"})Copy(name,p=>p);
            foreach(string name in new[]{"s060_dynamo_to_headlight","s060_dynamo_to_headlight_ctrl"})Copy(name,p=>new Vector3(p.x,p.y,TankZ(p.z,shift)));
            foreach(string name in new[]{"s060_bumper","s060_pilot"})Copy(name,p=>p+Vector3.forward*(p.z>0?shift:-S060XvHtvPlan.RearExtension));
            var dome=Part("s060_steam_dome");float centre=ReferencedBounds(dome,car).center.z;
            foreach(float z in new[]{1.5f})Alias(dome,car,parent,p=>new Vector3(p.x,S060XvHtvPlan.DomeY(p.y),p.z+z-centre),owned,"s060_steam_dome "+z,
                pointNormal:(p,n)=>new Vector3(n.x,p.y<=3.16f?n.y:n.y/.75f,n.z).normalized);
            float sand=ReferencedBounds(Part("s060_sand_dome_f"),car).center.z;
            Copy("s060_sand_dome_f",p=>p+Vector3.forward*(4.092069f+shift-2.71f-sand));
            foreach(string name in new[]{"s060_smokebox_door","s060_bell_clapper"})
            {
                var f=body.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x=>x.name==name);
                if(f==null)throw new InvalidOperationException("Missing separate native S060 fitting: "+name);
                Alias(f,car,parent,Front,owned,name);
            }
            return necks;
        }
        internal static Bounds ReferencedBounds(MeshFilter source,Transform car)
        {
            var mesh=source.sharedMesh;var vertices=mesh.vertices;var matrix=car.worldToLocalMatrix*source.transform.localToWorldMatrix;
            var indices=mesh.triangles;var bounds=new Bounds(matrix.MultiplyPoint3x4(vertices[indices[0]]),Vector3.zero);
            foreach(int i in indices)bounds.Encapsulate(matrix.MultiplyPoint3x4(vertices[i]));return bounds;
        }
        internal static void Alias(MeshFilter source,Transform car,Transform parent,Func<Vector3,Vector3> map,List<Mesh> owned,string name,bool tank=false,bool bunker=false,Func<Vector3,Vector3> normalMap=null,Func<Vector3,Vector3,Vector3> pointNormal=null,Func<Vector3,Vector3,Vector3,bool> keep=null,Func<Bounds,bool> islandKeep=null)
        {
            var original=source.sharedMesh;if(original==null||!original.isReadable)throw new InvalidOperationException("Readable native LMS fitting required: "+source.name);
            var matrix=car.worldToLocalMatrix*source.transform.localToWorldMatrix;var normal=matrix.inverse.transpose;
            var v=original.vertices;var n=original.normals;var uv=original.uv;
            var local=v.Select(matrix.MultiplyPoint3x4).ToArray();
            int[] islands=null;Bounds[] bounds=null;
            if(tank||bunker||islandKeep!=null)islands=S060MeyerClearance.Islands(local,Enumerable.Range(0,original.subMeshCount).Select(original.GetTriangles).ToArray(),out bounds);
            var positions=new List<Vector3>();var normals=new List<Vector3>();var tex=new List<Vector2>();var sections=new List<int[]>();var panel=new List<int>();
            // LMS retains unused source vertices. Copy referenced triangles only,
            // retaining material slots, hard normals, UV seams and handedness.
            for(int sub=0;sub<original.subMeshCount;sub++)
            {
                var input=original.GetTriangles(sub);var output=new List<int>();
                for(int i=0;i<input.Length;i+=3)
                {
                    if(keep!=null&&!keep(local[input[i]],local[input[i+1]],local[input[i+2]]))continue;
                    if(islandKeep!=null&&!islandKeep(bounds[islands[input[i]]]))continue;
                    if((tank||bunker)&&S060XvHtvSurface.Step(bounds[islands[input[i]]],bunker))continue;
                    bool skin=(tank||bunker)&&S060XvHtvSurface.SideSkin(local[input[i]],local[input[i+(matrix.determinant<0?2:1)]],local[input[i+(matrix.determinant<0?1:2)]],bunker);
                    for(int k=0;k<3;k++)
                    {
                    int j=input[i+(matrix.determinant<0?(k==0?0:3-k):k)];(skin?panel:output).Add(positions.Count);
                    var point=local[j];
                    // Reuse the existing welded-island classifier. Filler caps,
                    // plates and short fittings translate at their mapped centre.
                    var box=tank||bunker?bounds[islands[j]]:default(Bounds);bool rigid=tank&&box.size.z<1f||bunker&&box.size.z<.30f;
                    var mapped=!rigid?map(point):bunker&&box.max.z<S060XvHtvPlan.RearFace+.08f?point+Vector3.forward*(S060XvHtvPlan.BunkerZ(S060XvHtvPlan.RearFace)-S060XvHtvPlan.RearFace):point+map(box.center)-box.center;positions.Add(mapped);
                    var direction=n.Length==v.Length?normal.MultiplyVector(n[j]).normalized:Vector3.up;
                    if(bunker&&!rigid)direction=new Vector3(direction.x,direction.y,direction.z/S060XvHtvPlan.BunkerFactor).normalized;
                    normals.Add(pointNormal!=null?pointNormal(point,direction):normalMap==null?direction:normalMap(direction));
                    var nativeUv=uv.Length==v.Length?uv[j]:Vector2.zero;tex.Add(skin?S060XvHtvSkin.PanelUv(source.name,nativeUv,point,mapped):nativeUv);
                    }
                }
                sections.Add(output.ToArray());
            }
            if(tank||bunker)sections.Add(panel.ToArray());
            var mesh=new Mesh{name="XV HTV native "+name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};owned.Add(mesh);
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,tex);mesh.subMeshCount=sections.Count;
            for(int s=0;s<sections.Count;s++)mesh.SetTriangles(sections[s],s);mesh.RecalculateBounds();mesh.RecalculateTangents();
            var t=S060XvHtvModel.Group(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var materials=source.GetComponent<Renderer>().sharedMaterials;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=tank||bunker?materials.Concat(materials.Take(1)).ToArray():materials;
        }
    }
}
#endif
