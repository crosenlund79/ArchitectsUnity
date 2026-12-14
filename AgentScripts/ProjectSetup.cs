// Idempotent project settings. Run: unity command --project-path . script eval --file AgentScripts/ProjectSetup.cs
using UnityEditor; using UnityEditor.Build; using UnityEngine; using UnityEngine.Rendering;
PlayerSettings.companyName = "FrogBox Games";
PlayerSettings.productName = "The Architects";
PlayerSettings.runInBackground = true;
PlayerSettings.colorSpace = ColorSpace.Linear;
PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 });
PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
PlayerSettings.resizableWindow = true;
PlayerSettings.enableFrameTimingStats = true;
EditorSettings.serializationMode = SerializationMode.ForceText;
VersionControlSettings.mode = "Visible Meta Files";
AssetDatabase.SaveAssets();
return $"{PlayerSettings.companyName} / {PlayerSettings.productName} | RIB={PlayerSettings.runInBackground} | {EditorSettings.serializationMode} | {VersionControlSettings.mode} | autoRefresh={EditorPrefs.GetInt("kAutoRefreshMode", -1)} | target={EditorUserBuildSettings.activeBuildTarget} | RP={GraphicsSettings.currentRenderPipeline} | apis={string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64))}";
