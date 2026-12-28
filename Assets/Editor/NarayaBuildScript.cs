#if UNITY_EDITOR
using System;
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
        public const string DefaultApkOutputPath = "build/android/Naraya.apk";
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
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EnsureAlwaysIncludedShaders();
            GenerateSceneAndIcon();

            string outputPath = ResolveOutputPath();
            string outDir = Path.GetDirectoryName(outputPath);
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
                locationPathName = outputPath,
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

            if (!File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
            {
                Debug.LogError($"[NARAYA Build] APK output missing or empty at {outputPath}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            long sizeBytes = new FileInfo(outputPath).Length;
            Debug.Log($"[NARAYA Build] Successfully built {outputPath} ({sizeBytes} bytes)");
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            string[] requiredShaders =
            {
                "Legacy Shaders/Diffuse",
                "Mobile/Diffuse",
                "Sprites/Default",
                "Unlit/Color",
                "Standard"
            };

            var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings == null || graphicsSettings.Length == 0) return;

            SerializedObject so = new SerializedObject(graphicsSettings[0]);
            SerializedProperty prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            foreach (string shaderName in requiredShaders)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) continue;

                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static string ResolveOutputPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-customBuildPath" && !string.IsNullOrWhiteSpace(args[i + 1]))
                {
                    string p = args[i + 1];
                    return p.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)
                        ? p
                        : Path.Combine(p, "Naraya.apk");
                }
            }
            return DefaultApkOutputPath;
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
                    float dx = x - size * 0.5f;
                    float dy = y - size * 0.52f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = dist < 56f ? accent : bg;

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
