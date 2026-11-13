#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Preserve the original finite supply, level readers and shovelling/refill
    // targets. Move their existing roots together; no coal or fire is created.
    internal sealed class S060FairlieCab : MonoBehaviour, IDisposable
    {
        private TrainCar car;private GameObject external,wrapper;private bool failed;
        private readonly List<(Transform t,Transform parent,Vector3 p,Quaternion r,Vector3 s)> homes=new List<(Transform,Transform,Vector3,Quaternion,Vector3)>();
        internal void Bind(TrainCar car){this.car=car;Update();}
        private void Update()
        {
            if(car==null||failed||car.loadedExternalInteractables==null||car.loadedExternalInteractables==external)return;
            try
            {
                Restore();external=car.loadedExternalInteractables;
                var pile=external.transform.Find("Indicators/I_CoalStorage");var target=external.transform.Find("Interactables/Coal");
                if(pile==null||target==null)throw new InvalidOperationException("Native S060 coal indicator and targets required for Fairlie side bunker.");
                var points=new List<Vector3>();
                foreach(var f in pile.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null))
                {var b=f.sharedMesh.bounds;for(int i=0;i<8;i++)points.Add(car.transform.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)))));}
                if(points.Count==0)throw new InvalidOperationException("Native S060 coal indicator mesh bounds missing.");
                var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
                if(bounds.size.x<.1f||bounds.size.y<.1f||bounds.size.z<.1f)throw new InvalidOperationException("Invalid native coal-pile dimensions.");
                wrapper=new GameObject("[Fairlie native side coal supply]");wrapper.transform.SetParent(external.transform,false);
                wrapper.transform.position=car.transform.TransformPoint(new Vector3(-1.14f,1.98f,-2.75f));wrapper.transform.rotation=car.transform.rotation*Quaternion.Euler(0,90,0);
                wrapper.transform.localScale=new Vector3(1.10f/bounds.size.x,.52f/bounds.size.y,.48f/bounds.size.z);
                foreach(var t in new[]{pile,target})
                {
                    homes.Add((t,t.parent,t.localPosition,t.localRotation,t.localScale));
                    var p=car.transform.InverseTransformPoint(t.position)-bounds.center;var rotation=Quaternion.Inverse(car.transform.rotation)*t.rotation;var scale=t.lossyScale;
                    t.SetParent(wrapper.transform,false);t.localPosition=p;t.localRotation=rotation;t.localScale=scale;
                }
            }
            catch(Exception ex){failed=true;Restore();Main.Logger.LogException("Fairlie native side coal supply unavailable",ex);}
        }
        private void Restore()
        {
            foreach(var h in homes)if(h.t!=null&&h.parent!=null){h.t.SetParent(h.parent,false);h.t.localPosition=h.p;h.t.localRotation=h.r;h.t.localScale=h.s;}homes.Clear();
            if(wrapper!=null){wrapper.SetActive(false);if(Application.isPlaying)Destroy(wrapper);else DestroyImmediate(wrapper);}wrapper=null;external=null;
        }
        public void Dispose(){enabled=false;Restore();car=null;}
        private void OnDestroy(){Restore();}
    }
}
#endif
