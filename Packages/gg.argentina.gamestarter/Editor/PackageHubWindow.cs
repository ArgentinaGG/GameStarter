using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using gg.argentina.gamestarter.Localization;
using UnityPackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace gg.argentina.gamestarter.Editor
{
    public sealed class PackageHubWindow : EditorWindow
    {
        private const string LocalizationFolder = "Assets/Modules/Localization";
        private const string TranslationsFolder = LocalizationFolder + "/Translations";
        private const string ConfigPath = LocalizationFolder + "/LocalizationConfig.asset";
        private const string EnglishPath = TranslationsFolder + "/en.json";
        private const string SpanishPath = TranslationsFolder + "/es.json";
        private static readonly string[] CommonFolders = { "Modules", "Prefabs", "Resources", "Scripts" };

        private void OnEnable()
        {
            CopilotSkillsInstaller.StatusChanged += Repaint;
        }

        private void OnDisable()
        {
            CopilotSkillsInstaller.StatusChanged -= Repaint;
        }

        public static void Open()
        {
            PackageHubWindow window = GetWindow<PackageHubWindow>("GameStarter");
            GetWindow<PackageHubAboutWindow>("About", false, typeof(PackageHubWindow));
            window.Focus();
        }

        private void OnGUI()
        {
            DrawProjectStructure();
            EditorGUILayout.Space();
            DrawCopilotInstructions();
            EditorGUILayout.Space();
            DrawCopilotSkills();
            EditorGUILayout.Space();
            DrawLocalizationModule();
        }

        private static void DrawCopilotInstructions()
        {
            EditorGUILayout.LabelField("Copilot Instructions", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Create .github/copilot-instructions.md from the GameStarter template. An existing file will be left unchanged.", MessageType.Info);

            if (GUILayout.Button("Create Copilot Instructions"))
                CreateCopilotInstructions();
        }

        private static void CreateCopilotInstructions()
        {
            try
            {
                DirectoryInfo projectRoot = Directory.GetParent(Application.dataPath);
                if (projectRoot == null)
                    throw new InvalidOperationException("Could not determine the Unity project root.");

                string githubFolder = Path.Combine(projectRoot.FullName, ".github");
                string instructionsPath = Path.Combine(githubFolder, "copilot-instructions.md");
                if (File.Exists(instructionsPath))
                    return;

                UnityPackageInfo package = UnityPackageInfo.FindForAssembly(typeof(LocalizationConfig).Assembly);
                if (package == null || string.IsNullOrWhiteSpace(package.resolvedPath))
                    throw new InvalidOperationException("Could not locate the installed GameStarter package.");

                string templatePath = Path.Combine(package.resolvedPath, "Samples~", "Copilot", "copilot-instructions.template.md");
                using (var template = new FileStream(templatePath, FileMode.Open, FileAccess.Read))
                {
                    Directory.CreateDirectory(githubFolder);
                    FileStream instructions;
                    try
                    {
                        instructions = new FileStream(instructionsPath, FileMode.CreateNew, FileAccess.Write);
                    }
                    catch (IOException) when (File.Exists(instructionsPath))
                    {
                        return;
                    }

                    using (instructions)
                        template.CopyTo(instructions);
                }

                EditorUtility.DisplayDialog("GameStarter", "Created .github/copilot-instructions.md in the project root.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("GameStarter", $"Copilot instructions could not be created: {exception.Message}", "OK");
            }
        }

        private static void DrawCopilotSkills()
        {
            EditorGUILayout.LabelField("Copilot Skills", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Install grill-me, grill-with-docs, and their helper skills from the latest GitHub main commit into the project root.", MessageType.Info);

            if (CopilotSkillsInstaller.IsInstalling)
            {
                EditorGUILayout.LabelField(CopilotSkillsInstaller.Status, EditorStyles.wordWrappedLabel);
                return;
            }

            string buttonLabel = CopilotSkillsInstaller.IsInstalled
                ? "Update Skills from GitHub"
                : "Install Skills in the Project";

            if (GUILayout.Button(buttonLabel))
                CopilotSkillsInstaller.InstallOrUpdate();

            if (!string.IsNullOrEmpty(CopilotSkillsInstaller.Status))
            {
                MessageType messageType = CopilotSkillsInstaller.LastOperationFailed
                    ? MessageType.Warning
                    : MessageType.None;
                EditorGUILayout.HelpBox(CopilotSkillsInstaller.Status, messageType);
            }
        }

        private static void DrawProjectStructure()
        {
            EditorGUILayout.LabelField("Project Structure", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Create the common project folders directly under Assets. Existing folders will be left unchanged.", MessageType.Info);

            if (GUILayout.Button("Create Common Folders"))
            {
                foreach (string folder in CommonFolders)
                {
                    string folderPath = "Assets/" + folder;
                    if (!AssetDatabase.IsValidFolder(folderPath))
                        AssetDatabase.CreateFolder("Assets", folder);
                }

                AssetDatabase.Refresh();
            }
        }

        private void DrawLocalizationModule()
        {
            EditorGUILayout.LabelField("Localization", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("The runtime module is included with the package. Install a game-owned configuration and English/Spanish JSON examples to get started.", MessageType.Info);

            LocalizationConfig config = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(ConfigPath);
            if (config != null)
            {
                LocalizationModule module = FindModuleInScene(EditorSceneManager.GetActiveScene());
                if (module == null)
                {
                    EditorGUILayout.HelpBox("Create a root GameObject in the active scene, add LocalizationModule, and assign this config.", MessageType.None);
                    if (GUILayout.Button("Create GameObject with Localization Module"))
                        CreateLocalizationGameObject(config);
                }
                else if (GetAssignedConfig(module) == null)
                {
                    EditorGUILayout.HelpBox("A LocalizationModule already exists in the active scene but has no config assigned.", MessageType.Warning);
                    if (GUILayout.Button("Assign Installed Localization Config"))
                        AssignConfigToModule(module, config);
                }
                else
                {
                    EditorGUILayout.HelpBox("A LocalizationModule already exists in the active scene. No duplicate will be created.", MessageType.None);
                    if (GUILayout.Button("Select Existing Localization Module"))
                    {
                        Selection.activeGameObject = module.gameObject;
                        EditorGUIUtility.PingObject(module);
                    }
                }

                if (GUILayout.Button("Select Localization Config"))
                {
                    Selection.activeObject = config;
                    EditorGUIUtility.PingObject(config);
                }

                return;
            }

            if (GUILayout.Button("Install Localization Files"))
                InstallLocalizationFiles();
        }

        private static void CreateLocalizationGameObject(LocalizationConfig config)
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            LocalizationModule existingModule = FindModuleInScene(scene);
            if (existingModule != null)
            {
                if (GetAssignedConfig(existingModule) == null)
                    AssignConfigToModule(existingModule, config);

                Selection.activeGameObject = existingModule.gameObject;
                EditorGUIUtility.PingObject(existingModule);
                return;
            }

            var gameObject = new GameObject("Localization");
            Undo.RegisterCreatedObjectUndo(gameObject, "Create Localization GameObject");
            LocalizationModule module = Undo.AddComponent<LocalizationModule>(gameObject);
            Undo.RecordObject(module, "Assign Localization Config");
            var serializedModule = new SerializedObject(module);
            serializedModule.FindProperty("configuration").objectReferenceValue = config;
            serializedModule.ApplyModifiedProperties();
            EditorUtility.SetDirty(module);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = gameObject;
            EditorGUIUtility.PingObject(module);
        }

        private static LocalizationConfig GetAssignedConfig(LocalizationModule module)
        {
            return new SerializedObject(module).FindProperty("configuration").objectReferenceValue as LocalizationConfig;
        }

        private static void AssignConfigToModule(LocalizationModule module, LocalizationConfig config)
        {
            Undo.RecordObject(module, "Assign Localization Config");
            var serializedModule = new SerializedObject(module);
            serializedModule.FindProperty("configuration").objectReferenceValue = config;
            serializedModule.ApplyModifiedProperties();
            EditorUtility.SetDirty(module);
            EditorSceneManager.MarkSceneDirty(module.gameObject.scene);
        }

        private static LocalizationModule FindModuleInScene(Scene scene)
        {
            foreach (LocalizationModule module in Resources.FindObjectsOfTypeAll<LocalizationModule>())
            {
                if (module != null && module.gameObject.scene == scene)
                    return module;
            }

            return null;
        }

        private static void InstallLocalizationFiles()
        {
            UnityPackageInfo package = UnityPackageInfo.FindForAssembly(typeof(LocalizationConfig).Assembly);
            if (package == null || string.IsNullOrWhiteSpace(package.resolvedPath))
            {
                EditorUtility.DisplayDialog("GameStarter", "Could not locate the installed GameStarter package.", "OK");
                return;
            }

            string sampleFolder = Path.Combine(package.resolvedPath, "Samples~", "Localization");
            string sourceEnglish = Path.Combine(sampleFolder, "en.json");
            string sourceSpanish = Path.Combine(sampleFolder, "es.json");
            if (!File.Exists(sourceEnglish) || !File.Exists(sourceSpanish))
            {
                EditorUtility.DisplayDialog("GameStarter", "The localization example files are missing from the package.", "OK");
                return;
            }

            string absoluteConfigPath = GetAbsoluteAssetPath(ConfigPath);
            string absoluteEnglishPath = GetAbsoluteAssetPath(EnglishPath);
            string absoluteSpanishPath = GetAbsoluteAssetPath(SpanishPath);
            if (File.Exists(absoluteConfigPath) || File.Exists(absoluteEnglishPath) || File.Exists(absoluteSpanishPath))
            {
                EditorUtility.DisplayDialog("GameStarter", "One or more localization install files already exist. Existing game files were not overwritten.", "OK");
                return;
            }

            var createdFiles = new List<string>();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(absoluteEnglishPath));
                File.Copy(sourceEnglish, absoluteEnglishPath);
                createdFiles.Add(absoluteEnglishPath);
                File.Copy(sourceSpanish, absoluteSpanishPath);
                createdFiles.Add(absoluteSpanishPath);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                TextAsset english = AssetDatabase.LoadAssetAtPath<TextAsset>(EnglishPath);
                TextAsset spanish = AssetDatabase.LoadAssetAtPath<TextAsset>(SpanishPath);
                if (english == null || spanish == null)
                    throw new InvalidOperationException("Unity could not import the example translation files.");

                LocalizationConfig config = ScriptableObject.CreateInstance<LocalizationConfig>();
                var serializedConfig = new SerializedObject(config);
                serializedConfig.FindProperty("defaultLocaleCode").stringValue = "en";
                SerializedProperty languages = serializedConfig.FindProperty("languages");
                languages.arraySize = 2;
                SetLanguage(languages.GetArrayElementAtIndex(0), "en", "English", english);
                SetLanguage(languages.GetArrayElementAtIndex(1), "es", "Español", spanish);
                serializedConfig.ApplyModifiedPropertiesWithoutUndo();
                config.Validate();

                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
            catch (Exception exception)
            {
                if (File.Exists(absoluteConfigPath))
                    AssetDatabase.DeleteAsset(ConfigPath);

                foreach (string createdFile in createdFiles)
                {
                    File.Delete(createdFile);
                    File.Delete(createdFile + ".meta");
                }

                AssetDatabase.Refresh();
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("GameStarter", $"Localization files could not be installed: {exception.Message}", "OK");
            }
        }

        private static void SetLanguage(SerializedProperty language, string localeCode, string displayName, TextAsset translations)
        {
            language.FindPropertyRelative("localeCode").stringValue = localeCode;
            language.FindPropertyRelative("displayName").stringValue = displayName;
            language.FindPropertyRelative("translations").objectReferenceValue = translations;
        }

        private static string GetAbsoluteAssetPath(string assetPath)
        {
            string relativePath = assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(Application.dataPath, relativePath);
        }
    }
}
