using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildQuest
{
    private const string ScenePath = "Assets/Scenes/HOLLOW_LIVING.unity";
    private const string DiagnosticScenePath = "Assets/Scenes/QuestBootDiagnostic.unity";
    private const string OutputPath = "Builds/HOLLOW_LIVING_Quest3S.apk";
    private const string XRSettingsFolder = "Assets/XR/Settings";

    public static void BuildAPK()
    {
        try
        {
            bool lightweightBoot = string.Equals(
                Environment.GetEnvironmentVariable("QUEST_BOOT_SCENE"),
                "lightweight",
                StringComparison.OrdinalIgnoreCase);
            Debug.Log("[BuildQuest] Configuring Android Player settings...");
            ConfigureAndroid();
            Debug.Log("[BuildQuest] Configuring Android OpenXR loader and Meta Quest feature...");
            ConfigureOpenXR();
            if (lightweightBoot)
            {
                Debug.Log("[BuildQuest] Creating lightweight Quest boot diagnostic scene...");
                CreateDiagnosticScene();
                SetMainScene(DiagnosticScenePath);
            }
            else
            {
                Debug.Log("[BuildQuest] Creating HOLLOW_LIVING VR scene...");
                CreateScene();
                SetMainScene(ScenePath);
            }
            AssetDatabase.SaveAssets();

            Debug.Log("[BuildQuest] Starting Android ARM64 IL2CPP APK build...");
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { lightweightBoot ? DiagnosticScenePath : ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || !File.Exists(OutputPath))
                throw new Exception($"APK build failed: {report.summary.result}; errors={report.summary.totalErrors}");
            Debug.Log($"[BuildQuest] SUCCESS: {Path.GetFullPath(OutputPath)} ({report.summary.totalSize} bytes)");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError("[BuildQuest] FAILED: " + e);
            EditorApplication.Exit(1);
        }
    }

    private static void ConfigureAndroid()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (Application.isBatchMode) throw new InvalidOperationException("Start Unity with -buildTarget Android.");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Could not switch to Android.");
        }
        EditorUserBuildSettings.buildAppBundle = false;
        ConfigureRendering();
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.productName = "HOLLOW LIVING";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.hollowliving.quest");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.stereoRenderingPath = StereoRenderingPath.SinglePass;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
    }

    private static void ConfigureRendering()
    {
        var pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if (pipeline == null) throw new InvalidOperationException("Mobile URP asset is missing.");
        UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pipeline;
        int previous = QualitySettings.GetQualityLevel();
        try
        {
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
        }
        finally { QualitySettings.SetQualityLevel(previous, false); }
    }

    // Use reflection for XR Management metadata APIs so optional XR package API changes do not
    // create hard compile-time coupling. The package IDs remain resolved by Package Manager.
    private static void ConfigureOpenXR()
    {
        var xrGeneralType = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
        var xrManagerType = FindType("UnityEngine.XR.Management.XRManagerSettings");
        var metadataType = FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
        var loaderType = FindType("UnityEngine.XR.OpenXR.OpenXRLoader");
        if (xrGeneralType == null || xrManagerType == null || metadataType == null || loaderType == null)
            throw new InvalidOperationException("XR Management/OpenXR types are unavailable. Allow Package Manager resolution, then rerun this build.");

        if (!AssetDatabase.IsValidFolder(XRSettingsFolder))
        {
            Directory.CreateDirectory(XRSettingsFolder);
            AssetDatabase.Refresh();
        }
        var perTarget = AssetDatabase.LoadAssetAtPath(XRSettingsFolder + "/XRGeneralSettingsPerBuildTarget.asset", xrGeneralType);
        if (perTarget == null)
        {
            perTarget = ScriptableObject.CreateInstance(xrGeneralType);
            AssetDatabase.CreateAsset(perTarget, XRSettingsFolder + "/XRGeneralSettingsPerBuildTarget.asset");
        }
        var getSettings = xrGeneralType.GetMethod("SettingsForBuildTarget", BindingFlags.Public | BindingFlags.Instance);
        var general = getSettings?.Invoke(getSettings.IsStatic ? null : perTarget, new object[] { BuildTargetGroup.Android });
        if (general == null)
        {
            var generalType = FindType("UnityEngine.XR.Management.XRGeneralSettings");
            if (generalType == null) throw new InvalidOperationException("XRGeneralSettings type is missing.");
            general = ScriptableObject.CreateInstance(generalType);
            AssetDatabase.CreateAsset((UnityEngine.Object)general, XRSettingsFolder + "/XRGeneralSettingsAndroid.asset");
            var setSettings = xrGeneralType.GetMethod("SetSettingsForBuildTarget", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            if (setSettings == null) throw new InvalidOperationException("XRGeneralSettingsPerBuildTarget.SetSettingsForBuildTarget API is missing.");
            setSettings.Invoke(setSettings.IsStatic ? null : perTarget, new[] { (object)BuildTargetGroup.Android, general });
        }

        var initialize = general.GetType().GetProperty("InitManagerOnStart", BindingFlags.Public | BindingFlags.Instance);
        initialize?.SetValue(general, true);
        EditorBuildSettings.AddConfigObject("com.unity.xr.management.loader_settings", perTarget, true);
        var managerProperty = general.GetType().GetProperty("Manager", BindingFlags.Public | BindingFlags.Instance);
        var manager = managerProperty?.GetValue(general);
        if (manager == null)
        {
            manager = ScriptableObject.CreateInstance(xrManagerType);
            AssetDatabase.AddObjectToAsset((UnityEngine.Object)manager, (UnityEngine.Object)general);
            managerProperty?.SetValue(general, manager);
        }
        var assign = metadataType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => m.Name == "AssignLoader" && m.GetParameters().Length == 3);
        if (assign == null) throw new InvalidOperationException("XRPackageMetadataStore.AssignLoader API is missing.");
        var assigned = assign.Invoke(null, new[] { manager, (object)loaderType.FullName, BuildTargetGroup.Android });
        if (assigned is bool ok && !ok) throw new InvalidOperationException("OpenXRLoader assignment was rejected by XR Management.");

        TryEnableMetaQuestFeature();
        EditorUtility.SetDirty((UnityEngine.Object)perTarget);
        EditorUtility.SetDirty((UnityEngine.Object)general);
        EditorUtility.SetDirty((UnityEngine.Object)manager);
        AssetDatabase.SaveAssets();
    }

    private static void TryEnableMetaQuestFeature()
    {
        var helpers = FindType("UnityEditor.XR.OpenXR.Features.FeatureHelpers");
        var refresh = helpers?.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "RefreshFeatures"
                && method.GetParameters().Length == 1
                && method.GetParameters()[0].ParameterType == typeof(BuildTargetGroup));
        if (refresh == null) throw new InvalidOperationException("OpenXR feature discovery is unavailable.");
        refresh.Invoke(null, new object[] { BuildTargetGroup.Android });
        var settingsType = FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
        var getSettings = settingsType?.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(method => method.Name == "GetSettingsForBuildTargetGroup"
                && method.GetParameters().Length == 1
                && method.GetParameters()[0].ParameterType == typeof(BuildTargetGroup));
        var settings = getSettings?.Invoke(null, new object[] { BuildTargetGroup.Android });
        if (settings == null) throw new InvalidOperationException("OpenXR Android settings are unavailable.");
        var getFeatures = settings.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(method => method.Name == "GetFeatures"
                && method.GetParameters().Length == 0
                && !method.ContainsGenericParameters
                && typeof(System.Collections.IEnumerable).IsAssignableFrom(method.ReturnType));
        if (getFeatures == null) throw new InvalidOperationException("OpenXR settings feature enumeration API is unavailable.");
        var features = getFeatures.Invoke(settings, null) as System.Collections.IEnumerable;
        if (features == null) throw new InvalidOperationException("OpenXR settings returned no feature collection.");
        var found = false;
        foreach (var feature in features)
        {
            if (feature == null) continue;
            string featureName = feature.GetType().Name;
            if (featureName != "MetaQuestFeature" && featureName != "MetaQuestTouchPlusControllerProfile" && featureName != "HandInteractionProfile") continue;
            var enabled = feature.GetType().GetProperty("enabled", BindingFlags.Public | BindingFlags.Instance);
            enabled?.SetValue(feature, true);
            EditorUtility.SetDirty((UnityEngine.Object)feature);
            if (featureName == "MetaQuestFeature") found = true;
        }
        if (!found) throw new InvalidOperationException("Meta Quest Support was not found in the installed OpenXR feature set.");
        EditorUtility.SetDirty((UnityEngine.Object)settings);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("HOLLOW LIVING/Prepare VR Scene")]
    public static void PrepareVRScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateScene();
        SetMainScene(ScenePath);
        AssetDatabase.SaveAssets();
    }

    private static void SetMainScene(string scenePath)
    {
        var others = EditorBuildSettings.scenes.Where(s => s.path != scenePath).ToArray();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) }.Concat(others).ToArray();
    }

    private static void CreateScene()
    {
        if (File.Exists(ScenePath))
        {
            var loaded = SceneManager.GetSceneByPath(ScenePath);
            if (!loaded.IsValid() || !loaded.isLoaded)
                loaded = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            bool ready = loaded.GetRootGameObjects().Any(root =>
                root.GetComponentInChildren<HollowLiving.Core.LivingExperience>(true) != null);
            if (!ready) throw new InvalidOperationException("Existing HOLLOW_LIVING scene lacks LivingExperience. Preserve and update it before building.");
            EnsureBootDebugOverlay(loaded);
            Debug.Log("[BuildQuest] Preserving existing scene: " + ScenePath);
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.6f);


        var manager = new GameObject("XR Interaction Manager");
        AddComponent(manager, "UnityEngine.XR.Interaction.Toolkit.XRInteractionManager");
        var origin = new GameObject("XR Origin (Action-based)");
        var xrOrigin = AddComponent(origin, "Unity.XR.CoreUtils.XROrigin");
        var offset = new GameObject("Camera Offset");
        offset.transform.SetParent(origin.transform, false);
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(offset.transform, false);
        cameraObject.transform.localPosition = new Vector3(0, 1.65f, -2.5f);
        AddComponent(cameraObject, "UnityEngine.Camera");
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<HollowLiving.VR.BootDebugOverlay>();
        cameraObject.AddComponent<HollowLiving.VR.TrackedDevicePose>().Configure(HollowLiving.VR.TrackedDevicePose.Device.Head);
        SetMember(xrOrigin, "Camera", cameraObject.GetComponent<Camera>());
        SetMember(xrOrigin, "CameraFloorOffsetObject", offset);

        var left = CreateController(origin.transform, "LeftHand Controller", new Vector3(-.25f, 1.25f, -.5f));
        var right = CreateController(origin.transform, "RightHand Controller", new Vector3(.25f, 1.25f, -.5f));
        left.AddComponent<HollowLiving.VR.TrackedDevicePose>().Configure(HollowLiving.VR.TrackedDevicePose.Device.Left);
        right.AddComponent<HollowLiving.VR.TrackedDevicePose>().Configure(HollowLiving.VR.TrackedDevicePose.Device.Right);
        AddComponent(left, "UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor");
        AddComponent(left, "UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor");
        AddComponent(right, "UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor");
        AddComponent(right, "UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor");
        AddComponent(left, "UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor");
        AddComponent(right, "UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor");

        var apartment = new GameObject("Hollow Living Apartment");
        apartment.AddComponent<HollowLiving.Core.ApartmentWorld>();
        apartment.AddComponent<HollowLiving.Furniture.FurniturePlacementController>().SetAimOrigin(right.transform);
        apartment.AddComponent<HollowLiving.Core.LivingExperience>().Configure(right.transform, origin.transform, cameraObject.transform);
        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.1f; light.transform.rotation = Quaternion.Euler(45,-30,0);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildQuest] Scene saved: " + ScenePath);
    }

    private static void CreateDiagnosticScene()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.6f);
        var origin = new GameObject("XR Origin (Boot Diagnostic)");
        var xrOrigin = AddComponent(origin, "Unity.XR.CoreUtils.XROrigin");
        if (xrOrigin == null) throw new InvalidOperationException("XROrigin is unavailable for the lightweight boot scene.");
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(origin.transform, false);
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<HollowLiving.VR.BootDebugOverlay>();
        SetMember(xrOrigin, "Camera", cameraObject.GetComponent<Camera>());
        EditorSceneManager.SaveScene(scene, DiagnosticScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildQuest] Lightweight diagnostic scene saved: " + DiagnosticScenePath);
    }

    private static void EnsureBootDebugOverlay(Scene scene)
    {
        var camera = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(candidate => candidate.CompareTag("MainCamera"));
        if (camera == null)
            throw new InvalidOperationException("The HOLLOW_LIVING scene has no MainCamera for the boot debug overlay.");
        if (camera.GetComponent<HollowLiving.VR.BootDebugOverlay>() == null)
            camera.gameObject.AddComponent<HollowLiving.VR.BootDebugOverlay>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject CreateController(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPosition;
        return go;
    }

    private static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.position = position; go.transform.localScale = scale;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader); material.color = color; go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private static Component AddComponent(GameObject go, string typeName)
    {
        var type = FindType(typeName);
        if (type == null) { Debug.LogWarning("[BuildQuest] Optional component not found: " + typeName); return null; }
        return go.GetComponent(type) ?? go.AddComponent(type);
    }

    private static void SetMember(object target, string name, object value)
    {
        if (target == null || value == null) return;
        var type = target.GetType();
        var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (property != null && property.CanWrite && property.PropertyType.IsInstanceOfType(value)) { property.SetValue(target, value); return; }
        var field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (field != null && field.FieldType.IsInstanceOfType(value)) field.SetValue(target, value);
    }

    private static Type FindType(string fullName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(fullName, false);
            if (type != null) return type;
        }
        return null;
    }
}





