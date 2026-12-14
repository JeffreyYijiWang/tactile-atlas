using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
#if UNITY_VISIONOS
using UnityEditor.XR.VisionOS;
#endif
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using TouchLandscapes;

public class LandscapeBuild {
    const string Scene="Assets/Scenes/TouchLandscapes.unity";
    [MenuItem("Touch Landscapes/Prepare project")]
    public static void Prepare(){
        Directory.CreateDirectory("Assets/Settings");Directory.CreateDirectory("Assets/Scenes");AssetDatabase.Refresh();
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Renderer.asset");
        if(!renderer){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,"Assets/Settings/Renderer.asset");}
        renderer.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        if(!renderer.postProcessData)throw new Exception("Missing URP post-processing resources");
        EditorUtility.SetDirty(renderer);
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Pipeline.asset");
        if(!pipeline){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,"Assets/Settings/Pipeline.asset");}
        pipeline.supportsCameraDepthTexture=true;pipeline.msaaSampleCount=4;pipeline.renderScale=1;
        pipeline.supportsHDR=false;pipeline.mainLightShadowmapResolution=1024;
        GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
        var stripping=GraphicsSettings.GetRenderPipelineSettings<URPShaderStrippingSetting>();
        if(stripping!=null){
            stripping.stripUnusedPostProcessingVariants=true;
            var global=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/UniversalRenderPipelineGlobalSettings.asset");
            if(global)EditorUtility.SetDirty(global);
        }
        var focusProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Resources/FocusProfile.asset");
        if(!focusProfile){
            focusProfile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(focusProfile,"Assets/Resources/FocusProfile.asset");
            var effect=focusProfile.Add<DepthOfField>(true);effect.mode.Override(DepthOfFieldMode.Gaussian);
            AssetDatabase.AddObjectToAsset(effect,focusProfile);EditorUtility.SetDirty(focusProfile);
        }
        QualitySettings.vSyncCount=0;PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.companyName="Touch Landscapes";PlayerSettings.productName="Touch Landscapes VR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"art.touchlandscapes.walk");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.VisionOS,"art.touchlandscapes.walk");
        PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution=false;PlayerSettings.resizableWindow=true;
        var serialized=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        serialized.FindProperty("activeInputHandler").intValue=1;serialized.ApplyModifiedPropertiesWithoutUndo();
#if !UNITY_VISIONOS
        ConfigureXR(BuildTargetGroup.Standalone,"UnityEngine.XR.OpenXR.OpenXRLoader");
        if(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            ConfigureXR(BuildTargetGroup.Android,"UnityEngine.XR.OpenXR.OpenXRLoader");
#endif
#if UNITY_VISIONOS
        ConfigureXR(BuildTargetGroup.VisionOS,"UnityEngine.XR.VisionOS.VisionOSLoader");
        var vos=VisionOSSettings.GetOrCreateSettings();vos.appMode=VisionOSSettings.AppMode.Metal;
        vos.metalImmersionStyle=VisionOSSettings.ImmersionStyle.Full;
        vos.handsTrackingUsageDescription="Use pinch gestures to select landscape controls and optionally walk across the skin landscape.";
        EditorUtility.SetDirty(vos);
#endif
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        EditorUtility.SetDirty(pipeline);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("Touch Landscapes").AddComponent<LandscapeApp>();
        EditorSceneManager.SaveScene(scene,Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();Debug.Log("LANDSCAPE_SETUP_OK");
    }
    static void ConfigureXR(BuildTargetGroup group,string loader){
        if(!EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(XRGeneralSettings.k_SettingsKey,out var settings)){
            settings=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings,"Assets/Settings/XR.asset");EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,settings,true);
        }
        if(settings.SettingsForBuildTarget(group)==null)settings.CreateDefaultSettingsForBuildTarget(group);
        if(settings.ManagerSettingsForBuildTarget(group)==null)settings.CreateDefaultManagerSettingsForBuildTarget(group);
        var general=settings.SettingsForBuildTarget(group);general.InitManagerOnStart=true;
        if(!XRPackageMetadataStore.AssignLoader(settings.ManagerSettingsForBuildTarget(group),loader,group))throw new Exception("Could not configure "+loader+" for "+group);
        if(group!=BuildTargetGroup.VisionOS){
            UnityEditor.XR.OpenXR.Features.FeatureHelpers.RefreshFeatures(group);
            var open=OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            open.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            foreach(var feature in open.GetFeatures()){
                string type=feature.GetType().Name;
                if(type=="OculusTouchControllerProfile"||type=="HandTracking"||(group==BuildTargetGroup.Android&&type=="MetaQuestFeature")){feature.enabled=true;EditorUtility.SetDirty(feature);}
            }
            EditorUtility.SetDirty(open);
            if(!open.GetFeatures().Any(f=>f.GetType().Name=="OculusTouchControllerProfile"&&f.enabled))throw new Exception("Touch controller profile was not enabled");
            if(group==BuildTargetGroup.Android&&!open.GetFeatures().Any(f=>f.GetType().Name=="MetaQuestFeature"&&f.enabled))throw new Exception("Quest loader feature was not enabled");
        }
        EditorUtility.SetDirty(general);EditorUtility.SetDirty(settings);
    }
    [MenuItem("Touch Landscapes/Validate geometry and collision")]
    public static void Validate(){
        var forward=Walker.WalkDirection(Quaternion.Euler(60,90,0)*Vector3.forward,Vector2.up);
        if(Vector3.Distance(forward,Vector3.right)>.001f)throw new Exception("Mouse heading must steer walking along the ground");
        if(Mathf.Abs(Walker.WalkDirection(Vector3.forward,Vector2.one).magnitude-1)>.001f)throw new Exception("Diagonal walking must not accelerate");
        if(Walker.WalkDirection(Vector3.forward,Vector2.zero)!=Vector3.zero)throw new Exception("Released movement must stop");
        Physics.queriesHitBackfaces=true;
        int count=0;
        foreach(var path in Directory.GetFiles("Assets/Resources/Landscapes","*.bytes")){
            var m=LandscapeApp.ReadMesh(File.ReadAllBytes(path));
            if(m.normals.Any(n=>n.sqrMagnitude<.8f||n.sqrMagnitude>1.2f))throw new Exception("Invalid normals: "+path);
            var go=new GameObject("Collision test");var col=go.AddComponent<MeshCollider>();col.sharedMesh=m;Physics.SyncTransforms();
            int hits=0;var b=col.bounds;
            for(int x=0;x<10;x++)for(int z=0;z<10;z++){
                var ray=new Ray(new Vector3(Mathf.Lerp(b.min.x,b.max.x,(x+.5f)/10),b.max.y+1,Mathf.Lerp(b.min.z,b.max.z,(z+.5f)/10)),Vector3.down);
                if(col.Raycast(ray,out _,b.size.y+2))hits++;
            }
            if(hits<5)throw new Exception("Unwalkable mesh/winding "+path+" hits="+hits);
            go.transform.rotation=Quaternion.Euler(180,0,0);Physics.SyncTransforms();b=col.bounds;hits=0;
            for(int x=0;x<10;x++)for(int z=0;z<10;z++){
                var ray=new Ray(new Vector3(Mathf.Lerp(b.min.x,b.max.x,(x+.5f)/10),b.max.y+1,Mathf.Lerp(b.min.z,b.max.z,(z+.5f)/10)),Vector3.down);
                if(col.Raycast(ray,out _,b.size.y+2))hits++;
            }
            if(hits<5)throw new Exception("Underside collision failed: "+path);
            UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(m);count++;
        }
        if(count!=9)throw new Exception("Expected 9 native/dense mesh assets, found "+count);
        var shader=Resources.Load<Shader>("SkinLandscape");if(!shader)throw new Exception("Missing skin shader");
        var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity.ToString()=="Error").ToArray();
        if(errors.Length>0)throw new Exception(string.Join("\n",errors.Select(e=>e.message)));
        Debug.Log("LANDSCAPE_VALIDATION_OK: "+count+" meshes, normals, ground collision and shader imports");
    }
    [MenuItem("Touch Landscapes/Build Windows desktop and PC VR")]
    public static void Windows(){Prepare();Validate();Build(BuildTarget.StandaloneWindows64,"Builds/Windows/TouchLandscapes.exe");}
    [MenuItem("Touch Landscapes/Build Quest APK")]
    public static void Quest(){Prepare();Validate();Build(BuildTarget.Android,"Builds/Quest/TouchLandscapes.apk");}
    [MenuItem("Touch Landscapes/Export Vision Pro Xcode project (Mac)")]
    public static void VisionPro(){
        if(Application.platform!=RuntimePlatform.OSXEditor)throw new Exception("Vision Pro export requires Unity on an Apple Silicon Mac with visionOS build support and Xcode.");
#if !UNITY_VISIONOS
        throw new Exception("Install com.unity.xr.visionos 2.2.4 with a qualifying Unity license, then switch the active platform to visionOS before exporting.");
#else
        Prepare();Validate();Build(BuildTarget.VisionOS,"Builds/VisionPro");
#endif
    }
    static void Build(BuildTarget target,string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=path,target=target,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
        Debug.Log("LANDSCAPE_BUILD_OK "+path);
    }
}
public class LandscapeTextureImport:AssetPostprocessor {
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith("Assets/Resources/Landscapes/"))return;
        var t=(TextureImporter)assetImporter;t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;t.wrapMode=TextureWrapMode.Clamp;
        t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.CompressedHQ;
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.ASTC_6x6});
    }
}
