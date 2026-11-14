#if B99_S060_ARTICULATED
using System;
using CarChanger.Game;
using UnityEngine;

namespace RearrangedS060
{
    // Resize the native finite pile, supply and refill area together. Their
    // controllers, normalized resource level and servicing ownership stay native.
    internal sealed class S060XvHtvBunker : MonoBehaviour,IDisposable
    {
        private TrainCar car;private GameObject external,template;private ChangeObject placement;private bool disposed;
        internal static S060XvHtvBunker Attach(TrainCar car)
        {
            var owner=car.gameObject.AddComponent<S060XvHtvBunker>();owner.car=car;
            car.ExternalInteractableLoaded+=owner.ApplyExternal;
            try{owner.ApplyExternal(car.loadedExternalInteractables);return owner;}catch{owner.Dispose();throw;}
        }
        internal void ApplyExternal(GameObject value)
        {
            if(disposed||value==null||value==external)return;Clear();external=value;
            template=new GameObject("[XV HTV native coal positioning]");template.SetActive(false);
            var map=Matrix4x4.TRS(Vector3.forward*(S060XvHtvPlan.BunkerFront*(1-S060XvHtvPlan.BunkerFactor)),Quaternion.identity,new Vector3(1,1,S060XvHtvPlan.BunkerFactor));
            try
            {
                foreach(string path in new[]{"Indicators/I_CoalStorage","Interactables/Coal"})
                {
                    var part=value.transform.Find(path)??throw new InvalidOperationException("Native finite coal component missing: "+path);
                    var local=part.parent.worldToLocalMatrix*car.transform.localToWorldMatrix*map*car.transform.worldToLocalMatrix*part.localToWorldMatrix;
                    S060FairlieCarChanger.Move(template,value.transform,part,local);
                }
                placement=new ChangeObject(value.transform,template,Array.Empty<GameObject>(),false,new MaterialHolder(car));
                S060FairlieCarChanger.EnsurePlacement(placement,value.transform);
            }
            catch{Clear();throw;}
        }
        private void Clear()
        {S060FairlieCarChanger.Clear(placement);placement=null;S060FairlieCarChanger.DestroyOwned(template);template=null;external=null;}
        public void Dispose()
        {
            if(disposed)return;disposed=true;if(!ReferenceEquals(car,null))car.ExternalInteractableLoaded-=ApplyExternal;
            Clear();enabled=false;
        }
        private void OnDestroy(){Dispose();}
    }
}
#endif
