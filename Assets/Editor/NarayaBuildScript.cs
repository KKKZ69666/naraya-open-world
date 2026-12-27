#if UNITY_EDITOR
using System.IO;
using Naraya.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Naraya.Editor
{
    /// <summary>
    /// Automates scene generation, app icon creation, Android ARM64 configuration,
    /// and command-line APK builds to build/android/Naraya.apk.
    /// </summary>
    public static class NarayaBuildScript
    {
        public const string ScenePath = "Assets/Scenes/NarayaCity.unity";
        public const string ApkOutputPath = "build/android/Naraya.apk";
        public const string IconPath = "Assets/Art/UI/NarayaIcon.png";

        [MenuItem("NARAYA/Generate Main Scene & App Icon")]
        public static void GenerateSceneAndIcon()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Art/UI");

            GenerateAppIcon();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject bootstrap = new GameObject("GameBootstrapper");
            bootstrap.AddComponent<GameBootstrapper>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.Refresh();
            Debug.Log($"[NARAYA Build] Generated scene at {ScenePath} and icon at {IconPath}");
        }

        [MenuItem("NARAYA/Build Android APK")]
        public static void BuildAndroid()
        {
            GenerateSceneAndIcon();

            string outDir = Path.GetDirectoryName(ApkOutputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            // Configure Android PlayerSettings
            PlayerSettings.companyName = "Naraya Studio";
            PlayerSettings.productName = "NARAYA";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.naraya.openworld");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // ARM64 only with IL2CPP backend
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { icon });
            }

            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[NARAYA Build] Android APK build failed: {report.summary.result}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[NARAYA Build] Successfully built {ApkOutputPath} ({report.summary.totalSize} bytes)");
        }

        private static void GenerateAppIcon()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bgTop = new Color(0.14f, 0.24f, 0.36f);
            Color bgBottom = new Color(0.88f, 0.56f, 0.28f);
            Color accent = new Color(0.98f, 0.86f, 0.42f);
            Color dark = new Color(0.08f, 0.10f, 0.14f);

            for (int y = 0; y < size; y++)
            {
                float t = (float)y / size;
                Color bg = Color.Lerp(bgBottom, bgTop, t);
                for (int x = 0; x < size; x++)
                {
                    // Stylized sunset sun circle
                    float dx = x - size * 0.5f;
                    float dy = y - size * 0.52f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = dist < 56f ? accent : bg;

                    // Simple city skyline silhouette at bottom
                    bool skyline =
                        y < 78 && (
                            (x > 16 && x < 54 && y < 62) ||
                            (x > 58 && x < 92 && y < 78) ||
                            (x > 100 && x < 142 && y < 56) ||
                            (x > 148 && x < 194 && y < 74) ||
                            (x > 200 && x < 240 && y < 50) ||
                            y < 28
                        );
                    if (skyline) c = dark;

                    // Bold stylized "N" silhouette in upper center
                    bool letterN =
                        (y >= 92 && y <= 178) && (
                            (x >= 84 && x <= 104) ||
                            (x >= 152 && x <= 172) ||
                            (Mathf.Abs((x - 96) - ((178 - y) * 0.72f)) < 10f)
                        );
                    if (letterN) c = dark;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
        }
    }
}
#endif
