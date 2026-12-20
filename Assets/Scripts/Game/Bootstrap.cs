using UnityEngine;
namespace Stormpier {
  // One empty scene + this component = whole game. Builds sky/sun/fog,
  // map, player, weapons, HUD, menu at runtime. Editor tooling can bake
  // the same content into prefabs/scenes (Stormpier > Build Everything).
  public class Bootstrap : MonoBehaviour {
    [Header("Time of day")] public float sunAngle=42f;
    public Color skyTop=new Color(.24f,.48f,.78f);
    public Color skyHorizon=new Color(.78f,.86f,.94f);
    void Awake(){
      // PC first; Android defaults to Low quality for a safe frame rate.
      int defQ=Application.platform==RuntimePlatform.Android?0:1;
      QualitySettings.SetQualityLevel(PlayerPrefs.GetInt("quality",defQ),true);
      if(Application.platform==RuntimePlatform.Android)
        Screen.orientation=ScreenOrientation.LandscapeLeft;
      Application.targetFrameRate=0; // uncapped; Quality settings govern cost
      BuildEnvironment();
      MapBuilder.Build();
      BuildPlayer();
      gameObject.AddComponent<GameManager>();
      gameObject.AddComponent<VehicleManager>();
      gameObject.AddComponent<SubwaySystem>();
      gameObject.AddComponent<HUD>();
      gameObject.AddComponent<MainMenu>();
      // uGUI buttons/sliders/touch need an EventSystem (was missing)
      if(FindObjectOfType<UnityEngine.EventSystems.EventSystem>()==null){
        var es=new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>(); }
      gameObject.AddComponent<SteamManager>();
      var gm=GetComponent<GameManager>();
      var pc=FindObjectOfType<PlayerController>();
      gm.player=pc; gm.weapons=pc.GetComponentInChildren<WeaponSystem>();
      gm.playerHealth=pc.GetComponent<Health>();
      gm.playerHealth.Died+=(h,attacker)=>gm.OnPlayerDied(attacker);
      Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
    }
    void BuildEnvironment(){
      RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
      RenderSettings.fogColor=skyHorizon; RenderSettings.fogDensity=.0026f;
      RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
      RenderSettings.ambientSkyColor=new Color(.78f,.86f,1.0f);
      RenderSettings.ambientEquatorColor=new Color(.66f,.68f,.70f);
      RenderSettings.ambientGroundColor=new Color(.48f,.45f,.40f);
      RenderSettings.ambientIntensity=1.35f;
      RenderSettings.reflectionIntensity=1.1f;
      var sky=new Material(Shader.Find("Skybox/Procedural"));
      sky.SetColor("_SkyTint",skyTop); sky.SetColor("_GroundColor",new Color(.32f,.36f,.40f));
      sky.SetFloat("_AtmosphereThickness",1.15f); sky.SetFloat("_Exposure",1.25f);
      RenderSettings.skybox=sky;
      var sun=new GameObject("Sun").AddComponent<Light>();
      sun.type=LightType.Directional; sun.intensity=1.5f;
      sun.color=new Color(1f,.94f,.82f);
      sun.transform.rotation=Quaternion.Euler(sunAngle,-38f,0);
      sun.shadows=QualitySettings.GetQualityLevel()>=1?LightShadows.Soft:LightShadows.None;
      sun.shadowStrength=.55f; // softer: shaded sides stay readable
      // drifting clouds (flat shaded puffs) + distant headlands
      var cloudMat=ProceduralTextures.Flat(new Color(1,1,1),0,.1f);
      for(int i=0;i<26;i++){
        var c=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        c.name="Cloud"; Object.Destroy(c.GetComponent<Collider>());
        c.transform.position=new Vector3(Random.Range(-260,260),Random.Range(65,105),
          Random.Range(-280,160));
        c.transform.localScale=new Vector3(Random.Range(28,64),Random.Range(5,9),Random.Range(14,26));
        c.GetComponent<Renderer>().sharedMaterial=cloudMat;
        c.AddComponent<CloudDrift>();
      }
      var hillMat=ProceduralTextures.Flat(new Color(.24f,.36f,.32f));
      foreach(var p in new[]{new Vector3(-190,-6,-190),new Vector3(210,-8,-170),
                             new Vector3(0,-10,-300)}){
        var h=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        h.name="Headland"; Object.Destroy(h.GetComponent<Collider>());
        h.transform.position=p; h.transform.localScale=new Vector3(190,42,90);
        h.GetComponent<Renderer>().sharedMaterial=hillMat;
      }
    }
    void BuildPlayer(){
      var player=new GameObject("Player"); player.tag="Player";
      player.transform.position=new Vector3(0,.15f,18); // feet on plaza, not dropped in
      player.transform.rotation=Quaternion.Euler(0,-90,0); // west along main road, clear view
      var cc=player.AddComponent<CharacterController>();
      cc.height=1.8f; cc.radius=.36f; cc.center=new Vector3(0,.9f,0);
      cc.slopeLimit=62f; cc.stepOffset=.58f; cc.skinWidth=.04f;
      player.AddComponent<Health>();
      var holder=new GameObject("CameraHolder").transform;
      holder.SetParent(player.transform,false); holder.localPosition=new Vector3(0,1.62f,0);
      var camGo=new GameObject("Main Camera"); camGo.tag="MainCamera";
      camGo.transform.SetParent(holder,false);
      var cam=camGo.AddComponent<Camera>();
      cam.nearClipPlane=.06f; cam.farClipPlane=520f; cam.fieldOfView=78f;
      camGo.AddComponent<AudioListener>();
      // view-model root (separate FOV feel via position; depth cleared by near plane)
      var viewRoot=new GameObject("ViewRoot").transform;
      viewRoot.SetParent(camGo.transform,false);
      viewRoot.localPosition=new Vector3(.24f,-.24f,-.45f);
      var muzzle=new GameObject("Muzzle").transform;
      muzzle.SetParent(viewRoot,false); muzzle.localPosition=new Vector3(0,.02f,-1.05f);
      var flash=new GameObject("MuzzleFlash").AddComponent<ParticleSystem>();
      flash.transform.SetParent(muzzle,false);
      flash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
      var fm=flash.main; fm.duration=.05f; fm.loop=false; fm.startLifetime=.06f;
      fm.startSpeed=2.2f; fm.startSize=.16f; fm.startColor=new Color(1f,.72f,.25f);
      var fe=flash.emission; fe.rateOverTime=0;
      fe.SetBursts(new[]{new ParticleSystem.Burst(0,(short)10)});
      flash.GetComponent<ParticleSystemRenderer>().material=
        new Material(Shader.Find("Sprites/Default"));
      var mLight=new GameObject("MuzzleLight").AddComponent<Light>();
      mLight.transform.SetParent(muzzle,false); mLight.color=new Color(1f,.7f,.35f);
      mLight.range=9f; mLight.intensity=0f;
      var pc=player.AddComponent<PlayerController>();
      pc.cameraHolder=holder; pc.cam=cam;
      var ws=player.AddComponent<WeaponSystem>();
      ws.player=pc; ws.viewRoot=viewRoot; ws.muzzle=muzzle;
      ws.muzzleLight=mLight; ws.muzzleFlash=flash; ws.EnsureInit();
    }
  }
  public class CloudDrift : MonoBehaviour {
    void Update(){ transform.position+=Vector3.right*Time.deltaTime*1.1f;
      if(transform.position.x>300) transform.position=new Vector3(-300,
        transform.position.y,transform.position.z); }
  }
}
