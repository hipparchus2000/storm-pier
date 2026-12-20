#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Stormpier.EditorTools {
  public static class StormpierBuildTools {
    [MenuItem("Stormpier/Build Everything (scene + prefabs + materials)")]
    public static void BuildEverything(){
      Directory.CreateDirectory("Assets/Prefabs");
      Directory.CreateDirectory("Assets/Materials");
      Directory.CreateDirectory("Assets/Scenes");
      // materials from procedural textures, saved as assets for artists to tweak
      SaveMat("BrickRed",ProceduralTextures.Brick(new Color(.52f,.27f,.20f)));
      SaveMat("Concrete",ProceduralTextures.Concrete(new Color(.55f,.56f,.57f)));
      SaveMat("Asphalt",ProceduralTextures.Asphalt());
      SaveMat("Wood",ProceduralTextures.Wood(new Color(.45f,.30f,.18f)));
      SaveMat("ContainerBlue",ProceduralTextures.Metal(new Color(.16f,.32f,.52f)));
      SaveMat("Grass",ProceduralTextures.Grass());
      SaveMat("RoofSlate",ProceduralTextures.Roof(new Color(.22f,.25f,.32f)));
      // enemy prefabs (procedural soldiers; swap meshes, keep AI contract)
      foreach(EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind))){
        var go=EnemyFactory.Build(kind);
        PrefabUtility.SaveAsPrefabAsset(go,"Assets/Prefabs/Enemy_"+kind+".prefab");
        Object.DestroyImmediate(go);
      }
      // weapon view-model prefabs
      for(int i=0;i<4;i++){
        var vm=ViewModelBuilder.Build(i);
        PrefabUtility.SaveAsPrefabAsset(vm,"Assets/Prefabs/ViewModel_"+i+".prefab");
        Object.DestroyImmediate(vm);
      }
      // main scene: single Bootstrap object builds the game at runtime
      var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
      var boot=new GameObject("Bootstrap"); boot.AddComponent<Bootstrap>();
      EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");
      EditorBuildSettings.scenes=new[]{
        new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true)};
      AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
      Debug.Log("Stormpier: scene, prefabs and materials built.");
    }
    static void SaveMat(string name,Material m){
      string path="Assets/Materials/"+name+".mat";
      if(AssetDatabase.LoadAssetAtPath<Material>(path)==null)
        AssetDatabase.CreateAsset(m,path);
    }
    // PC is the primary target; Android is secondary (no iOS). Player
    // settings are applied from code so a fresh clone builds identically.
    public static void ConfigurePlayerSettings(){
      PlayerSettings.companyName="Stormpier";
      PlayerSettings.productName="Stormpier";
      PlayerSettings.bundleVersion="0.2.4";
      PlayerSettings.defaultScreenWidth=1920;
      PlayerSettings.defaultScreenHeight=1080;
      PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
      PlayerSettings.SetApplicationIdentifier(
        BuildTargetGroup.Android,"com.stormpier.game");
      PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
      PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel33;
      PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
      PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,
        ScriptingImplementation.IL2CPP);
      PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
    }
    [MenuItem("Stormpier/Build Windows 64 (Steam depot)")]
    public static void BuildWindows(){
      ConfigurePlayerSettings();
      BuildEverything();
      Directory.CreateDirectory("Build/Windows64");
      var opts=new BuildPlayerOptions{
        scenes=new[]{"Assets/Scenes/Main.unity"},
        locationPathName="Build/Windows64/Stormpier.exe",
        target=BuildTarget.StandaloneWindows64,
        options=BuildOptions.None };
      var report=BuildPipeline.BuildPlayer(opts);
      Debug.Log("Stormpier build: "+report.summary.result+
        " ("+report.summary.totalSize/1048576+" MB) -> Build/Windows64/");
    }
    [MenuItem("Stormpier/Build Android APK (secondary target)")]
    public static void BuildAndroid(){
      ConfigurePlayerSettings();
      BuildEverything();
      Directory.CreateDirectory("Build/Android");
      var opts=new BuildPlayerOptions{
        scenes=new[]{"Assets/Scenes/Main.unity"},
        locationPathName="Build/Android/Stormpier.apk",
        target=BuildTarget.Android,
        options=BuildOptions.None };
      var report=BuildPipeline.BuildPlayer(opts);
      Debug.Log("Stormpier Android build: "+report.summary.result+
        " ("+report.summary.totalSize/1048576+" MB) -> Build/Android/"+
        " (needs Android Build Support + SDK/NDK/OpenJDK via Unity Hub)");
    }
    [MenuItem("Stormpier/Quality Presets (laptop-first)")]
    public static void QualityPresets(){
      // Low: no shadows, half particles. Medium: soft shadows 2048.
      // High/Ultra: shadow distance + aniso up. Names must match menu order.
      string[] names={"Low (laptop)","Medium","High","Ultra"};
      Debug.Log("Set these in Project Settings > Quality: "+string.Join(", ",names)+
        ". Runtime menu already switches levels + particle scale.");
    }
  }
}
#endif
