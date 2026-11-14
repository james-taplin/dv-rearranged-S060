#if B99_S060_ARTICULATED
using System;
using CarChanger.Game;
using UnityEngine;

namespace RearrangedS060
{
    // Resize the native lid assembly, hinge, handle, refill target and blocker
    // together. The actual native controllers/animation remain the owners.
    internal sealed class S060XvHtvHatches : MonoBehaviour,IDisposable
    {
        private TrainCar car;private float shift;private GameObject external,template;private ChangeObject placement;private bool disposed;
        internal static S060XvHtvHatches Attach(TrainCar car,float frontShift)
        {
            var owner=car.gameObject.AddComponent<S060XvHtvHatches>();owner.car=car;owner.shift=frontShift;
            car.ExternalInteractableLoaded+=owner.ApplyExternal;
            car.ExternalInteractableAboutToBeUnloaded+=owner.BeforeExternalUnload;
            try{owner.ApplyExternal(car.loadedExternalInteractables);return owner;}
            catch{owner.Dispose();S060FairlieCarChanger.DestroyOwned(owner);throw;}
        }
        internal void ApplyExternal(GameObject value)
        {
            if(disposed||value==null||value==external)return;Clear();external=value;
            template=new GameObject("[XV HTV native water hatch positioning]");template.SetActive(false);
            // Both openings lie wholly in TankZ's affine central bay. Native
            // roots have identity/right and 180-degree/left yaw with unit scale;
            // this car-Z stretch is a pure local Z scale, not a sheared hinge.
            var map=Matrix4x4.TRS(Vector3.forward*(shift*1.10f/3.50f),Quaternion.identity,new Vector3(1,1,1+shift/3.50f));
            try
            {
                foreach(string path in new[]{"Interactables/WaterHatchL","Interactables/WaterHatchR"})
                {
                    var part=value.transform.Find(path)??throw new InvalidOperationException("Native water hatch assembly missing: "+path);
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
        private void BeforeExternalUnload(GameObject value){if(value==external)Clear();}
        public void Dispose()
        {
            if(disposed)return;disposed=true;if(!ReferenceEquals(car,null)){car.ExternalInteractableLoaded-=ApplyExternal;car.ExternalInteractableAboutToBeUnloaded-=BeforeExternalUnload;}
            Clear();enabled=false;
        }
        private void OnDestroy(){Dispose();}
    }
}
#endif
