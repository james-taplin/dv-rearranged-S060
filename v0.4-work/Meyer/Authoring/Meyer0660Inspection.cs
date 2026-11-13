using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Private development inspection of the preserved 0.23.2 donor. No mutation.
public static class Meyer0660Inspection
{
    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("MEYER_0660_OUTPUT");
        Directory.CreateDirectory(output);
        try
        {
            string path = "Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("Meyer donor prefab not found");
            var report = new StringBuilder();
            foreach (string bogie in new[] { "BogieF/bogie_car", "BogieR/bogie_car" })
            {
                var root = prefab.transform.Find(bogie);
                if (root == null) throw new InvalidOperationException("Donor bogie missing: " + bogie);
                report.AppendLine("BOGIE " + bogie + " pos=" + root.position.ToString("F5"));
                foreach (var item in root.GetComponentsInChildren<Transform>(true).Where(t =>
                    t.name.StartsWith("[axle]") || t.name.Contains("driver ") || t.name.StartsWith("[Meyer rods") ||
                    t.name == "Coupling rod" || t.name == "Main rod" || t.name == "Crosshead" || t.name == "Piston rod" ||
                    t.name.StartsWith("[Round cylinders") || t.name.StartsWith("[S060 manifold") || t.name.StartsWith("[S060 transfer") ||
                    t.name == "[Native S060 cylinders]"))
                {
                    var filter = item.GetComponent<MeshFilter>();
                    report.AppendLine(item.name + " | parent=" + item.parent.name + " | p=" + item.localPosition.ToString("F5") +
                        " | r=" + item.localEulerAngles.ToString("F5") + " | s=" + item.localScale.ToString("F5") +
                        " | mesh=" + (filter != null && filter.sharedMesh != null ? filter.sharedMesh.name : "none"));
                }
                var animator = root.GetComponent<Animator>();
                report.AppendLine("clips=" + string.Join(",", animator.runtimeAnimatorController.animationClips.Select(c => c.name)));
            }
            File.WriteAllText(Path.Combine(output, "donor-inspection.txt"), report.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(output, "inspection-error.txt"), ex.ToString());
            EditorApplication.Exit(1);
        }
    }
}
