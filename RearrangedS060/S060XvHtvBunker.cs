#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using CarChanger.Game;
using UnityEngine;

namespace RearrangedS060
{
    // Resize the native finite pile, supply and refill area together. Their
    // controllers, normalized resource level and servicing ownership stay native.
    internal sealed class S060XvHtvBunker : MonoBehaviour,IDisposable
    {
        private TrainCar car;private GameObject external,templates;private ChangeObject placement;private bool disposed;
        private IndicatorModelChanger indicator;private object stages;
        // XV defaults; the 0-6-2 passes its own factor and native thresholds.
        private float front=S060XvHtvPlan.BunkerFront,factor=S060XvHtvPlan.BunkerFactor;private float[] switches=SwitchPercentage;private string label="XV HTV";
        // Native stages 7..5 lie in the lower bunker, beneath the hopper frame.
        // Switch on the fraction of visible hopper height each remaining stage
        // fills (tops 2.65/3.01/3.40/3.77 m over a 2.50 m floor), so a load
        // reads proportionally: a converted full stock bunker (40%) shows the
        // 40% stage rather than coal hidden under the frame.
        internal static readonly float[] SwitchPercentage={.02f,.04f,.06f,.26f,.555f,.855f};
        internal static S060XvHtvBunker Attach(TrainCar car)=>Attach(car,S060XvHtvPlan.BunkerFront,S060XvHtvPlan.BunkerFactor,SwitchPercentage,"XV HTV");
        // percentages null: keep the native indicator's own stage thresholds.
        internal static S060XvHtvBunker Attach(TrainCar car,float front,float factor,float[] percentages,string label)
        {
            var owner=car.gameObject.AddComponent<S060XvHtvBunker>();owner.car=car;owner.front=front;owner.factor=factor;owner.switches=percentages;owner.label=label;
            car.ExternalInteractableLoaded+=owner.OnExternalLoaded;
            car.ExternalInteractableAboutToBeUnloaded+=owner.OnExternalUnloading;
            try{owner.ApplyExternal(car.loadedExternalInteractables);return owner;}
            catch{owner.Dispose();S060FairlieCarChanger.DestroyOwned(owner);throw;}
        }
        private S060EventGuard events;
        private void OnExternalLoaded(GameObject value)=>(events??=new S060EventGuard(label+" coal bunker")).Run(ApplyExternal,value,"loading external controls");
        private void OnExternalUnloading(GameObject value)=>(events??=new S060EventGuard(label+" coal bunker")).Run(BeforeExternalUnload,value,"unloading external controls");
        internal void ApplyExternal(GameObject value)
        {
            if(disposed||value==external)return;Clear();if(value==null)return;external=value;
            templates=new GameObject("["+label+" native coal templates]");templates.SetActive(false);
            var map=Matrix4x4.TRS(Vector3.forward*(front*(1-factor)),Quaternion.identity,new Vector3(1,1,factor));
            try
            {
                var pile=value.transform.Find("Indicators/I_CoalStorage");var coal=value.transform.Find("Interactables/Coal");
                if(pile==null||coal==null)throw new InvalidOperationException("Native finite S060 coal supply missing.");
                indicator=pile.GetComponent<IndicatorModelChanger>();
                if(indicator==null||indicator.indicatorModels==null||indicator.indicatorModels.Length==0)
                    throw new InvalidOperationException("Native finite S060 coal indicator stages missing.");
                var models=new List<GameObject>();
                try
                {
                    // Use the actual native low-to-high depletion order, not
                    // the numerical mesh names (coal1 is the full pile).
                    foreach(var source in indicator.indicatorModels)
                    {
                        if(source==null||source.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>!(c is InteriorNonStandardLayer)))
                            throw new InvalidOperationException("Unexpected native S060 coal-stage controller.");
                        var copy=UnityEngine.Object.Instantiate(source,templates.transform);models.Add(copy);copy.SetActive(true);
                        S060FairlieCarChanger.SetMatrix(copy.transform,pile.worldToLocalMatrix*car.transform.localToWorldMatrix*map*car.transform.worldToLocalMatrix*source.transform.localToWorldMatrix);
                    }
                    stages=S060FairlieCarChanger.Native("IndicatorModelChangerHelper",indicator,models.ToArray(),(switches??indicator.switchPercentage).ToArray());
                }
                finally{foreach(var model in models)S060FairlieCarChanger.DestroyOwned(model);}
                // The indicator root stays native. The native helper owns its
                // render stages and refreshes the live finite resource level.
                var markers=new GameObject(label+" coal pickup and refill position");markers.transform.SetParent(templates.transform,false);
                var local=coal.parent.worldToLocalMatrix*car.transform.localToWorldMatrix*map*car.transform.worldToLocalMatrix*coal.localToWorldMatrix;
                S060FairlieCarChanger.Move(markers,value.transform,coal,local);
                placement=new ChangeObject(value.transform,markers,Array.Empty<GameObject>(),false,new MaterialHolder(car));
                S060FairlieCarChanger.EnsurePlacement(placement,value.transform);
            }
            catch{Clear();throw;}
        }
        private void Clear()
        {
            S060FairlieCarChanger.Clear(placement);placement=null;
            if(stages!=null)
            {
                if(indicator!=null)foreach(var model in indicator.indicatorModels)
                {if(model!=null){model.SetActive(false);S060FairlieCarChanger.DestroyOwned(model);}}
                S060FairlieCarChanger.Invoke(stages,"Clear");stages=null;
            }
            indicator=null;S060FairlieCarChanger.DestroyOwned(templates);templates=null;external=null;
        }
        private void BeforeExternalUnload(GameObject value){if(value==external)Clear();}
        public void Dispose()
        {
            if(disposed)return;disposed=true;if(!ReferenceEquals(car,null))
            {car.ExternalInteractableLoaded-=OnExternalLoaded;car.ExternalInteractableAboutToBeUnloaded-=OnExternalUnloading;}
            Clear();enabled=false;
        }
        private void OnDestroy(){Dispose();}
    }
}
#endif
