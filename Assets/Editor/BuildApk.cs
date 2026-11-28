using UnityEditor;
using UnityEditor.Build.Reporting;

// Build por línea de comandos: Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod BuildApk.Build
public static class BuildApk
{
    public static void Build()
    {
        EditorPrefs.SetBool("JdkUseEmbedded", true);
        EditorPrefs.SetBool("AndroidSdkUseEmbedded", true);
        EditorPrefs.SetBool("AndroidNdkUseEmbedded", true);
        EditorPrefs.SetBool("GradleUseEmbedded", true);
        EditorUserBuildSettings.buildAppBundle = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "Builds/VSDoku.apk",
            target = BuildTarget.Android
        });
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
