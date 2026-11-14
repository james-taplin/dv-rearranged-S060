#if B99_S060_ARTICULATED
using System;
using System.Linq;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.ModularAudioCar;
using UnityEngine;
using Object=UnityEngine.Object;
namespace RearrangedS060
{
    internal sealed class S060DryopeEffects : IDisposable
    {
        private GameObject root;
        private S060ArticulatedPresentation presentation;
        internal static S060DryopeEffects Bind(TrainCar car,GameObject model)=>BindStage(car,model,null,null);
        internal static S060DryopeEffects BindStage(TrainCar car,GameObject model,string engineId,Transform markerRoot)
        {
            var owner=new S060DryopeEffects();
            try
            {
                var source=S060Articulated.Preflight(false)[0].GetComponentsInChildren<ParticlesPortReadersController>(true).Single();
                owner.root=new GameObject("[Dryope native cylinder effects]");owner.root.SetActive(false);owner.root.transform.SetParent(model.transform,false);
                var copy=Object.Instantiate(source.gameObject,owner.root.transform);copy.name="[Meyer engine effects]";
                Fit(copy,markerRoot??model.transform.Find("LOD0/Fixed"));copy.SetActive(true);owner.root.SetActive(true);
                owner.presentation=new S060ArticulatedPresentation(car,owner.root,engineId??S060EngineMapping.MainId,false);
                owner.presentation.UseExternalMotion();owner.presentation.Bind();return owner;
            }
            catch{owner.Dispose();throw;}
        }
        internal static void Fit(GameObject copy,Transform fixedRoot)
        {
            var jets=copy.GetComponentsInChildren<CylinderCockParticlePortReader>(true).Single();
            var audio=copy.GetComponentsInChildren<CylinderCockLayeredPortReader>(true).Single();
            if(jets.cylinderSetups.Length!=2||audio.cylCockAudio.Length!=2)throw new InvalidOperationException("Dryope needs two processed native cylinder effects.");
            for(int i=0;i<2;i++)
            {
                var setup=jets.cylinderSetups[i];
                foreach(var pair in new[]{(go:setup.frontParticlesParent,end:1),(go:setup.rearParticlesParent,end:0)})
                {
                    var marker=fixedRoot.Find("Cock "+i+" "+pair.end);
                    pair.go.transform.SetPositionAndRotation(marker.position,marker.rotation);
                    foreach(var ps in pair.go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ps.transform.SetPositionAndRotation(marker.position,marker.rotation);
                        var shape=ps.shape;shape.position=Vector3.zero;shape.scale=Vector3.one;shape.radius=.007f;
                    }
                }
                audio.cylCockAudio[i].transform.position=fixedRoot.Find("Cock "+i+" 0").position;
            }
            var controller=copy.GetComponentsInChildren<ParticlesPortReadersController>(true).Single();
            var drips=controller.particlePortReaders.Where(p=>p.particlesParent!=null&&p.particleUpdaters.Any(u=>u.portId.EndsWith(".WATER_IN_CYLINDERS_NORMALIZED",StringComparison.Ordinal))&&p.particleUpdaters.Any(u=>u.portId=="cylinderCock.EXT_IN")).ToArray();
            if(drips.Length!=2)throw new InvalidOperationException("Dryope native cylinder-water effects missing.");
            for(int i=0;i<2;i++)foreach(var ps in drips[i].particlesParent.GetComponentsInChildren<ParticleSystem>(true))
            {
                var a=fixedRoot.Find("Cock "+i+" 0");var b=fixedRoot.Find("Cock "+i+" 1");
                ps.transform.position=(a.position+b.position)/2;ps.transform.rotation=fixedRoot.rotation;
                var shape=ps.shape;shape.position=Vector3.zero;shape.rotation=Vector3.zero;shape.scale=new Vector3(.015f,.015f,.42f);
            }
        }
        public void Dispose(){presentation?.Dispose();presentation=null;if(root!=null){root.SetActive(false);if(Application.isPlaying)Object.Destroy(root);else Object.DestroyImmediate(root);}root=null;}
    }
}
#endif
