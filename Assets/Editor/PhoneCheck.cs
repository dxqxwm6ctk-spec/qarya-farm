using System.IO;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace Qarya.EditorTools
{
    /// <summary>Compiles the phone versions of the scripts without building a player. Run with -executeMethod Qarya.EditorTools.PhoneCheck.Run</summary>
    public static class PhoneCheck
    {
        public static void Run()
        {
            foreach (var (target, group) in new[] { (BuildTarget.Android, BuildTargetGroup.Android), (BuildTarget.iOS, BuildTargetGroup.iOS) })
            {
                string folder = "Temp/PhoneCheck/" + target;
                Directory.CreateDirectory(folder);
                var made = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings { target = target, group = group }, folder);
                Debug.Log($"QARYA scripts {target}: {(made.assemblies != null && made.assemblies.Count > 0 ? "ok" : "FAILED")}");
            }
        }
    }
}
