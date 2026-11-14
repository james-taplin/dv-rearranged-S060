using System;
using System.Linq;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using RearrangedS060;

internal static partial class NativeProbe
{
    private static readonly JArray xvHtv=new JArray();
    private static void XvHtvChecks()
    {
        foreach(float pressure in new[]{13f,16f})foreach(float speed in new[]{.1f,1f,5f,10f,20f,30f,50f,70f})
        {
            var b=Bank();Connect(b);b.Select(S060EngineMode.XvHtv);
            Check(b.PhysicalRear==b.HighPressure&&b.PhysicalFront==b.LowPressure,"XV HTV rear HP/front LP identity");
            Check(Math.Abs(b.Main.Selected.cylinderBore-.44)<1e-6&&Math.Abs(b.Auxiliary.Selected.cylinderBore-.68)<1e-6&&Math.Abs(b.Main.Selected.pistonStroke-.63)<1e-6,"XV HTV actual native bores and stroke");
            var commonRpm=Input("xvRpm",(float)(speed/3.6/(2*Math.PI*.7)*60));
            foreach(var slot in new[]{b.Main,b.Auxiliary})
            {slot.Selected.crankRpm.port=commonRpm;slot.Selected.temperatureInCylinders=200;}
            b.Main.intakePressure.port.Value=pressure;b.Main.reverserControl.port.Value=1;
            cocks.Value=1;Tick(b,3000);cocks.Value=0;Tick(b,1000);
            double force=0,flow=0;
            for(int i=0;i<2000;i++)
            {
                Tick(b,1);double f=(b.Main.torqueOut.Value+b.Auxiliary.torqueOut.Value)/.7;
                Check(!double.IsNaN(f)&&!double.IsInfinity(f),"Finite XV HTV native compound force");force+=f;flow+=b.Main.intakeFlowReadOut.Value;
                Check(b.Auxiliary.intakeFlowReadOut.Value==0&&b.Main.exhaustFlowReadOut.Value==0,"Only HP draws boiler steam; only LP reaches chimney");
            }
            Check(Math.Abs(b.XvCompound.Cycle.MassResidual)<1e-7&&Math.Abs(b.XvCompound.Cycle.EnergyResidual)<.1,"XV HTV finite circuit conserves mass and energy");
            Check(flow/2000<=S060SteamCalibration.XvHtv.HpFlow+.0001,"XV HTV declared boiler flow ceiling");
            var save=b.Main.GetSaveStateData();var aux=b.Auxiliary.GetSaveStateData();var clone=Bank();Connect(clone);clone.Main.SetSaveStateData(save);clone.Auxiliary.SetSaveStateData(aux);
            Check(clone.Mode==S060EngineMode.XvHtv&&JToken.DeepEquals(save,clone.Main.GetSaveStateData())&&JToken.DeepEquals(aux,clone.Auxiliary.GetSaveStateData()),"XV HTV native hot save round trip");
            double mass=b.XvCompound.Cycle.StoredMass;b.Select(S060EngineMode.Meyer);Tick(b,3);b.Select(S060EngineMode.XvHtv);
            Check(b.XvCompound.Cycle.StoredMass==mass,"XV HTV steam circuit remains independent of dormant Meyer");
            xvHtv.Add(new JObject{["speedKmh"]=speed,["boilerBarAbs"]=pressure,["meanForceN"]=force/2000,["steamKgPerSecond"]=flow/2000});
        }
        foreach(float hpRpm in new[]{-120f,0f,120f})foreach(float lpRpm in new[]{-80f,0f,80f})
        {
            var b=Bank();Connect(b);b.Select(S060EngineMode.XvHtv);cocks.Value=1;
            b.Main.Selected.crankRpm.port=Input("hp",hpRpm);b.Auxiliary.Selected.crankRpm.port=Input("lp",lpRpm);Tick(b,1000);
            Check(Math.Abs(b.XvCompound.Cycle.MassResidual)<1e-7&&Math.Abs(b.XvCompound.Cycle.EnergyResidual)<.1,"Separate XV HTV crank RPM preserves conservation");
        }
        var old=Bank();Connect(old);var prior=old.Main.GetSaveStateData();prior.Remove("5");old.Main.SetSaveStateData(prior);
        Check(old.Mode==S060EngineMode.Simple,"Existing 0.4 engine saves accept missing dormant XV HTV slot");
        Console.WriteLine("XV HTV native compound envelope: "+xvHtv.ToString(Newtonsoft.Json.Formatting.None));
    }
}
