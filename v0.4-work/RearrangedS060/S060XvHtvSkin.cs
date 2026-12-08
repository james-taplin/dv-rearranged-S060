#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // A per-car derivative of the currently selected native skin. The stock
    // atlas is never modified or shipped. Panel crops repeat at native density.
    [DefaultExecutionOrder(240)]
    internal sealed class S060XvHtvSkin : MonoBehaviour,IDisposable
    {
        private sealed class State {internal Renderer renderer;internal Material first;internal Material[] applied;}
        private sealed class Finish {internal Material source,atlas;internal readonly Dictionary<string,Material> panels=new Dictionary<string,Material>();internal readonly List<Texture2D> textures=new List<Texture2D>();}
        private readonly Dictionary<Material,Finish> finishes=new Dictionary<Material,Finish>();
        private readonly Dictionary<Material,Finish> owned=new Dictionary<Material,Finish>();
        private State[] states;private Renderer native;private TrainCar car;private Material lastNativePaint;private bool disposed;
        internal static Rect PanelRect(string name)
        {
            if(name=="s060_tank_l")return new Rect(.79556751f,.14743930f,.09263593f,.33262920f);
            if(name=="s060_tank_r")return new Rect(.70058548f,.00149829f,.09264684f,.33262911f);
            if(name=="s060_bunker")return new Rect(.00170195f,.37535781f,.09772158f,.05288011f);
            throw new ArgumentOutOfRangeException(nameof(name));
        }
        internal static Vector2 PanelUv(string name,Vector2 uv,Vector3 before,Vector3 after)
        {
            var r=PanelRect(name);float density=name=="s060_bunker"?.08197367f:.08144723f;
            return new Vector2((uv.x-r.xMin)/r.width,(uv.y-r.yMin-(after.z-before.z)*density)/r.height);
        }
        internal static S060XvHtvSkin Attach(TrainCar car,Transform root,Renderer native)
        {
            var owner=car.gameObject.AddComponent<S060XvHtvSkin>();owner.native=native;owner.car=car;
            owner.states=root.GetComponentsInChildren<Renderer>(true).Where(r=>r.name!="Native heated brake shoes").Select(r=>new State{renderer=r}).ToArray();
            try{owner.Refresh();return owner;}catch{owner.Dispose();throw;}
        }
        private void LateUpdate()
        {
            if(disposed||native==null||states==null)return;
            for(int i=0;i<states.Length;i++)if(states[i].renderer!=null&&states[i].renderer.sharedMaterial!=states[i].first){Refresh();break;}
        }
        internal void Refresh()
        {
            if(disposed)return;
            var paint=native.sharedMaterial;bool paintChanged=!car.isExploded&&paint!=lastNativePaint;
            if(!car.isExploded)lastNativePaint=paint;
            foreach(var state in states)
            {
                if(state.renderer==null)continue;var materials=state.renderer.sharedMaterials;
                bool panel=state.renderer.name=="s060_tank_l"||state.renderer.name=="s060_tank_r"||state.renderer.name=="s060_bunker";
                for(int i=0;i<materials.Length;i++)
                {
                    var source=materials[i];if(source==null)source=paint;
                    if(owned.TryGetValue(source,out var old))source=old.source;
                    if(panel&&i==materials.Length-1)source=SourceOf(materials[0]);
                    if(source==null||source.shader==null)source=paint;
                    if(source.shader!=paint.shader)continue;
                    if(!finishes.TryGetValue(source,out var finish)){finish=Create(source);finishes.Add(source,finish);}
                    materials[i]=panel&&i==materials.Length-1?finish.panels[state.renderer.name]:finish.atlas;
                }
                state.renderer.sharedMaterials=materials;state.applied=materials;state.first=materials.Length>0?materials[0]:null;
            }
            // Native explosion handlers can cache the normal derivative while
            // damaged materials are visible. Keep those references alive until
            // a normal paint change has released the previous native handler.
            if(paintChanged&&!car.isExploded)
            {
                var live=new HashSet<Finish>();foreach(var state in states)if(state.applied!=null)foreach(var m in state.applied)if(m!=null&&owned.TryGetValue(m,out var f))live.Add(f);
                foreach(var f in finishes.Values.Where(f=>!live.Contains(f)).ToArray()){finishes.Remove(f.source);DestroyFinish(f);}
            }
        }
        internal Material SourceOf(Material material)=>material!=null&&owned.TryGetValue(material,out var f)?f.source:material;
        private Finish Create(Material source)
        {
            var f=new Finish{source=source,atlas=new Material(source){name=source.name+" [Saxon clean atlas]"}};
            owned.Add(f.atlas,f);
            foreach(string name in new[]{"s060_tank_l","s060_tank_r","s060_bunker"})
            {
                var m=new Material(source){name=source.name+" [Saxon panel "+name+"]"};var rect=PanelRect(name);
                // Detail maps are independent tiling textures, not body atlases.
                // Keep them native and express their ST in the new panel UVs.
                foreach(string detail in new[]{"_DetailAlbedoMap","_DetailNormalMap"})if(source.HasProperty(detail))
                {var scale=source.GetTextureScale(detail);m.SetTextureScale(detail,Vector2.Scale(scale,rect.size));m.SetTextureOffset(detail,source.GetTextureOffset(detail)+Vector2.Scale(scale,rect.position));}
                f.panels.Add(name,m);owned.Add(m,f);
            }
            try
            {
                foreach(string property in source.GetTexturePropertyNames())
                {
                    if(property!="_MainTex"&&property!="_BumpMap"&&property!="_MetallicGlossMap"&&property!="_SpecGlossMap"&&property!="_OcclusionMap"&&property!="_DetailMask")continue;
                    var texture=source.GetTexture(property) as Texture2D;if(texture==null||texture.width<256||texture.height<256)continue;
                    bool linear=property!="_MainTex"&&property!="_BaseMap"&&property!="_BaseColorMap"&&property!="_EmissionMap";
                    var pixels=Read(texture,linear);var clean=(Color32[])pixels.Clone();Repair(pixels,clean,texture.width,texture.height);
                    var atlas=Texture(texture.name+" [Saxon clean copy]",texture.width,texture.height,clean,linear,texture);f.textures.Add(atlas);f.atlas.SetTexture(property,atlas);
                    foreach(var panel in f.panels)
                    {
                        var rect=PanelRect(panel.Key);int width=Mathf.Max(2,Mathf.RoundToInt(rect.width*texture.width)),height=Mathf.Max(2,Mathf.RoundToInt(rect.height*texture.height));
                        var crop=new Color32[width*height];
                        for(int y=0;y<height;y++)for(int x=0;x<width;x++)crop[y*width+x]=Sample(clean,texture.width,texture.height,rect.xMin+(x+.5f)*rect.width/width,rect.yMin+(y+.5f)*rect.height/height);
                        Trim(panel.Key,crop,width,height);
                        var copy=Texture(texture.name+" [Saxon tiled "+panel.Key+"]",width,height,crop,linear,texture);copy.wrapModeU=TextureWrapMode.Clamp;copy.wrapModeV=TextureWrapMode.Repeat;
                        f.textures.Add(copy);panel.Value.SetTexture(property,copy);panel.Value.SetTextureScale(property,Vector2.one);panel.Value.SetTextureOffset(property,Vector2.zero);
                    }
                }
                return f;
            }
            catch{DestroyFinish(f);throw;}
        }
        private static Texture2D Texture(string name,int width,int height,Color32[] pixels,bool linear,Texture original)
        {
            var t=new Texture2D(width,height,TextureFormat.RGBA32,true,linear){name=name,filterMode=original.filterMode,anisoLevel=original.anisoLevel,wrapMode=original.wrapMode};
            t.SetPixels32(pixels);t.Apply(true,true);return t;
        }
        internal static Color32[] Read(Texture2D source,bool linear)
        {
            if(source.isReadable)return source.GetPixels32();
            var previous=RenderTexture.active;bool oldWrite=GL.sRGBWrite;
            var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);Texture2D read=null;
            try
            {
                GL.sRGBWrite=!linear&&QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(source,rt);RenderTexture.active=rt;
                read=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,linear);read.ReadPixels(new Rect(0,0,source.width,source.height),0,0);read.Apply();return read.GetPixels32();
            }
            finally{GL.sRGBWrite=oldWrite;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);if(read!=null)S060FairlieCarChanger.DestroyOwned(read);}
        }
        private static Vector2 FaceUv(string name,float y,float z)
        {
            if(name=="s060_tank_l")return new Vector2(1.02320391f-.08147232f*y,.37337665f-.08144723f*z);
            if(name=="s060_tank_r")return new Vector2(.56557194f+.08148032f*y,.22743547f-.08144723f*z);
            return new Vector2(.19862902f-.08197814f*y,.08845499f-.08197367f*z);
        }
        private static Rect Footprint(string name,float ymin,float ymax,float zmin,float zmax)
        {var a=FaceUv(name,ymin,zmin);var b=FaceUv(name,ymax,zmax);return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));}
        internal static void Repair(Color32[] source,Color32[] result,int width,int height)
        {
            // Measured removed footpegs with an AO margin. Donors are adjacent
            // paint on the same native panel, not a new colour or another livery.
            foreach(string tank in new[]{"s060_tank_l","s060_tank_r"})
            {
                Patch(Footprint(tank,1.75f,1.965f,-1.26f,-.915f),new Vector2(0,-.055f));Patch(Footprint(tank,2.35f,2.56f,-.935f,-.590f),new Vector2(0,-.055f));
                // The physical numberplate is retained once. Its baked panel
                // shadow must not repeat with the long painted side texture.
                Patch(Footprint(tank,2.25f,2.50f,.59f,1.05f),new Vector2(0,-.055f));
            }
            var lower=Footprint("s060_bunker",1.46f,1.66f,-3.86f,-3.53f);var upper=Footprint("s060_bunker",1.99f,2.19f,-3.96f,-3.64f);
            Patch(lower,new Vector2(.0496f-lower.center.x,0));Patch(upper,new Vector2(.0496f-upper.center.x,0));
            void Patch(Rect rect,Vector2 donor)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt(rect.xMin*width)),x1=Mathf.Min(width,Mathf.CeilToInt(rect.xMax*width));
                int y0=Mathf.Max(0,Mathf.FloorToInt(rect.yMin*height)),y1=Mathf.Min(height,Mathf.CeilToInt(rect.yMax*height));
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                {
                    float edge=Mathf.Min(Mathf.Min(x-x0+.5f,x1-x-.5f),Mathf.Min(y-y0+.5f,y1-y-.5f)),blend=Mathf.Clamp01(edge/3);
                    var replacement=Sample(source,width,height,(x+.5f)/width+donor.x,(y+.5f)/height+donor.y);
                    result[y*width+x]=Color32.Lerp(source[y*width+x],replacement,blend);
                }
            }
        }
        // The native side faces are cut away (sloping tank top, chamfered
        // bunker rear), so their crops hold unrelated atlas beyond the cut.
        // Tiling and lengthening put that on show; fill it from the same panel.
        internal static void Trim(string name,Color32[] crop,int width,int height)
        {
            var original=(Color32[])crop.Clone();bool bunker=name=="s060_bunker",left=name=="s060_tank_r";
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float a=(x+.5f)/width,b=(y+.5f)/height,along=1-b,up=left?a:1-a,depth;
                float du=0,dv=0;
                if(bunker){depth=.33f*Mathf.Clamp01((.73f-up)/.244f)-along;dv=-.40f;}
                else{depth=along<.36f?-1:up-(.95f-.36f*Mathf.Clamp01((along-.40f)/.60f));du=left?-.55f:.55f;}
                if(depth<=0)continue;
                crop[y*width+x]=Color32.Lerp(original[y*width+x],Sample(original,width,height,a+du,b+dv),Mathf.Clamp01(depth/.01f));
            }
        }
        private static Color32 Sample(Color32[] p,int w,int h,float u,float v)
        {
            float x=Mathf.Clamp(u*w-.5f,0,w-1),y=Mathf.Clamp(v*h-.5f,0,h-1);int a=(int)x,b=(int)y;
            return Color32.Lerp(Color32.Lerp(p[b*w+a],p[b*w+Mathf.Min(a+1,w-1)],x-a),Color32.Lerp(p[Mathf.Min(b+1,h-1)*w+a],p[Mathf.Min(b+1,h-1)*w+Mathf.Min(a+1,w-1)],x-a),y-b);
        }
        private void DestroyFinish(Finish f)
        {
            foreach(var m in f.panels.Values){owned.Remove(m);S060FairlieCarChanger.DestroyOwned(m);}owned.Remove(f.atlas);S060FairlieCarChanger.DestroyOwned(f.atlas);
            foreach(var t in f.textures)S060FairlieCarChanger.DestroyOwned(t);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(states!=null)foreach(var state in states)if(state.renderer!=null){var mats=state.renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=SourceOf(mats[i]);state.renderer.sharedMaterials=mats;}
            foreach(var f in finishes.Values)DestroyFinish(f);finishes.Clear();owned.Clear();enabled=false;
        }
        private void OnDestroy()=>Dispose();
    }
}
#endif
