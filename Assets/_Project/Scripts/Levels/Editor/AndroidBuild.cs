using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Shal
{
    // Сборка для телефонов. Два пункта в меню Shal → Build:
    // 1) Apply Android Settings — платформа Android и настройки из TASKS.md (Landscape, IL2CPP, ARM64).
    // 2) Build APK and AAB — подписанные APK (ставить на телефоны) и AAB (для магазина) в папку Builds.
    // Пароли ключа здесь не хранятся: их вводят в Project Settings → Player → Publishing Settings,
    // Unity держит их только в памяти до закрытия редактора.
    public static class AndroidBuild
    {
        private const string PackageName = "com.shalgame.shal";
        private const string CompanyName = "Daniel Game Corporation";
        private const string BuildFolder = "Builds";

        [MenuItem("Shal/Build/1. Apply Android Settings")]
        public static void ApplySettings()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = "Қарт";
            PlayerSettings.SetApplicationIdentifier(android, PackageName);

            // Только альбомная ориентация, в обе стороны.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // IL2CPP + ARM64 — обязательны для Google Play.
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"AndroidBuild: настройки применены ({PackageName}, Landscape, IL2CPP, ARM64)");
        }

        [MenuItem("Shal/Build/2. Build APK and AAB")]
        public static void BuildApkAndAab()
        {
            if (!KeystoreReady(out string problem))
            {
                EditorUtility.DisplayDialog("Сборка не начата", problem, "OK");
                return;
            }

            ApplySettings();
            Directory.CreateDirectory(BuildFolder);

            bool wasBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                bool apkOk = Build(false, Path.Combine(BuildFolder, "Shal.apk"));
                bool aabOk = apkOk && Build(true, Path.Combine(BuildFolder, "Shal.aab"));

                if (apkOk && aabOk)
                {
                    EditorUtility.RevealInFinder(Path.Combine(BuildFolder, "Shal.apk"));
                }
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = wasBundle;
            }
        }

        private static bool Build(bool appBundle, string path)
        {
            EditorUserBuildSettings.buildAppBundle = appBundle;

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"AndroidBuild: готово {path}, {summary.totalSize / (1024 * 1024)} МБ, {summary.totalTime:mm\\:ss}");
                return true;
            }

            Debug.LogError($"AndroidBuild: {path} не собран ({summary.result}, ошибок: {summary.totalErrors})");
            return false;
        }

        // Подпись своим ключом: без неё телефон не обновит игру, а магазин не примет AAB.
        private static bool KeystoreReady(out string problem)
        {
            problem = "";
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            {
                problem = "Нет ключа подписи. Project Settings → Player → Android → Publishing Settings → Keystore Manager: создайте ключ (файл вне папки проекта) и включите Custom Keystore.";
            }
            else if (!File.Exists(PlayerSettings.Android.keystoreName))
            {
                problem = $"Файл ключа не найден: {PlayerSettings.Android.keystoreName}";
            }
            else if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
            {
                problem = "В Publishing Settings не выбран Alias ключа.";
            }
            else if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                problem = "Введите оба пароля в Publishing Settings (Unity забывает их после перезапуска).";
            }
            return problem.Length == 0;
        }
    }
}
