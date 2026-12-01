using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JPHACKS2026.Editor
{
    /// <summary>
    /// Windows（PC）向けのビルド。ヘッドセットが無ければマウス・キーボード操作（DesktopSimulator）、
    /// PCVR（Quest Link など）をつなげばVR操作で動く。Steam配信用の実行ファイルを Builds/Windows に作る。
    /// </summary>
    public static class PCBuild
    {
        [MenuItem("JPHACKS2026/Build/Build Windows (PC and PCVR)")]
        public static void BuildWindows()
        {
            string dir = "Builds/Windows";
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Main.unity" },
                locationPathName = Path.Combine(dir, "DouwaHaishin.exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[PCBuild] Windowsビルド完了: {options.locationPathName}");
            else
                Debug.LogError($"[PCBuild] Windowsビルド失敗: {report.summary.result}");
        }
    }
}
