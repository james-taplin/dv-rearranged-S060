using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Same class/assembly as the proven empty private player scene. Only this
// offline bootstrap is replaced; no new scene, game or save is loaded.
public sealed class IndependentSlipPlayerBootstrap : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return null;
        string root=Directory.GetParent(Application.dataPath).Parent.FullName;
        string managed=File.ReadAllText(Path.Combine(root,"managed-path.txt")).Trim();
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>
        {
            string name=new AssemblyName(args.Name).Name+".dll";
            string game=Directory.GetParent(managed).Parent.FullName;
            foreach(string dir in new[]{managed,Path.Combine(managed,"UnityModManager"),Path.Combine(game,"Mods","DVCarChanger"),Path.Combine(game,"Mods","DVLangHelper")})
            {string path=Path.Combine(dir,name);if(File.Exists(path))return Assembly.LoadFrom(path);}
            return null;
        };
        try
        {
            Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
            var assembly=Assembly.LoadFrom(Path.Combine(root,"probe-bin","NativeProbe.dll"));
            var probe=new GameObject("Offline XV HTV automatic motion probe").AddComponent(assembly.GetType("XvHtvMotionPlayerProbe",true));
            probe.GetType().GetMethod("Begin").Invoke(probe,new object[]{Path.Combine(root,"result.json")});
        }
        catch(Exception error)
        {File.WriteAllText(Path.Combine(root,"bootstrap-error.txt"),error.ToString());Debug.LogException(error);Application.Quit(1);}
    }
}
