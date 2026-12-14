using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TouchLandscapes;
using System;
using System.IO;

public class CorridorBuild {
 [MenuItem("Touch Landscapes/Build skin corridor comparison")]
 public static void Windows(){
  var originalScenes=EditorBuildSettings.scenes;
  LandscapeBuild.Prepare();
  var pipeline=GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
  var serialized=new SerializedObject(pipeline);serialized.FindProperty("m_MainLightShadowsSupported").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();pipeline.shadowDistance=120;pipeline.shadowCascadeCount=4;pipeline.mainLightShadowmapResolution=2048;
  PlayerSettings.enableFrameTimingStats=true;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  new GameObject("Skin corridor comparison").AddComponent<SkinCorridor>();
  const string path="Assets/Scenes/SkinCorridor.unity";EditorSceneManager.SaveScene(scene,path);AssetDatabase.SaveAssets();
  float a=SkinCorridor.Flake(1.23f,-4.56f,4,1,.8f),b=SkinCorridor.Flake(1.23f,-4.56f,4,1,1.6f);
  if(!float.IsFinite(a)||Mathf.Abs(b-2*a)>1e-6f)throw new Exception("Flake vertical scaling test failed");
  Directory.CreateDirectory("Builds/SkinCorridorUnity");
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{path},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/SkinCorridorUnity/SkinCorridorUnity.exe"});
  EditorBuildSettings.scenes=originalScenes;
  if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Corridor build failed");
  Debug.Log("SKIN_CORRIDOR_UNITY_BUILD_OK");
 }
}
