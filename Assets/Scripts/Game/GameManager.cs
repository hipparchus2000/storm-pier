using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Stormpier {
  public enum GameMode { Waves, Deathmatch, FreeRoam }
  public class GameManager : MonoBehaviour {
    public static GameManager Instance;
    public GameMode Mode{get;private set;}=GameMode.Waves;
    public bool Playing{get;private set;}
    public int Score{get;private set;} public int Kills{get;private set;}
    public int Deaths{get;private set;} public int Wave{get;private set;}
    // WebGL parity: three respawns before game over (Deathmatch unlimited).
    public int RespawnsLeft{get;private set;}=3;
    public float TimeLeft{get;private set;}
    public PlayerController player; public WeaponSystem weapons; public Health playerHealth;
    readonly List<EnemyAI> alive=new List<EnemyAI>();
    public IReadOnlyList<EnemyAI> Alive=>alive;
    int fragLimit=25; int spawnSeq;
    void Awake(){ Instance=this; }
    public void StartMatch(GameMode mode){
      Mode=mode; Score=0; Kills=0; Deaths=0; Wave=0; TimeLeft=600f;
      RespawnsLeft=mode==GameMode.Deathmatch?-1:3;
      SynthAudio.StopIntro(); SynthAudio.StartSting(); // Deploy sting
      VehicleManager.ForceExit(); SubwaySystem.ResetRide();
      foreach(var e in FindObjectsOfType<EnemyAI>()) Destroy(e.gameObject);
      alive.Clear(); spawnSeq=0;
      RespawnPlayer(true);
      Playing=true; Time.timeScale=1f;
      Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
      if(mode==GameMode.Waves) NextWave();
      else if(mode==GameMode.Deathmatch){ for(int i=0;i<8;i++) SpawnBot(); HUD.Banner("DEATHMATCH","First to "+fragLimit+" frags"); }
      else { for(int i=0;i<6;i++) SpawnBot(); HUD.Banner("FREE ROAM","Explore Stormpier — targets respawn"); }
      SpawnPickups(); HUD.Refresh();
    }
    void Update(){
      if(Input.GetKeyDown(KeyCode.M)) // mute everything (WebGL parity)
        HUD.Banner(SynthAudio.ToggleMute()?"SOUND OFF":"SOUND ON","M to toggle");
      if(!Playing) return;
      if(Mode==GameMode.Deathmatch){ TimeLeft-=Time.deltaTime;
        if(TimeLeft<=0) EndMatch(Kills>=fragLimit); }
      if(Input.GetKeyDown(KeyCode.Escape)) Pause(true);
    }
    public void Pause(bool on){
      Time.timeScale=on?0f:1f;
      Cursor.lockState=on?CursorLockMode.None:CursorLockMode.Locked;
      Cursor.visible=on; MainMenu.ShowPause(on);
    }
    void NextWave(){
      Wave++;
      int count=Mathf.Min(3+Wave*2,16);
      for(int i=0;i<count;i++){
        var kind=Wave<2?EnemyKind.Rifleman:
          (EnemyKind)Random.Range(0,Wave<4?3:4);
        SpawnBot(kind);
      }
      HUD.Banner("WAVE "+Wave,count+" hostiles inbound"); HUD.Refresh();
    }
    EnemyAI SpawnBot(EnemyKind? kind=null){
      var k=kind??(EnemyKind)Random.Range(0,4);
      var go=EnemyFactory.Build(k);
      // First bots deterministic down main road in player's opening view.
      Vector3 pos=MapBuilder.EnemySpawns[spawnSeq<MapBuilder.EnemySpawns.Count?
        spawnSeq++:Random.Range(0,MapBuilder.EnemySpawns.Count)];
      if(UnityEngine.AI.NavMesh.SamplePosition(pos,out var hit,8f,UnityEngine.AI.NavMesh.AllAreas))
        pos=hit.position;
      go.transform.position=pos+Vector3.up*.1f;
      if(player) go.transform.LookAt(new Vector3(player.transform.position.x,pos.y,player.transform.position.z));
      var ai=go.GetComponent<EnemyAI>(); ai.Alert(); alive.Add(ai); return ai;
    }
    public void OnEnemyKilled(EnemyAI ai,string attacker){
      alive.Remove(ai);
      if(attacker=="You"){ Kills++; Score+=ai.kind==EnemyKind.Heavy?400:150;
        SynthAudio.Hit(); HUD.KillFeed("You ▸ "+ai.displayName);
        SteamManager.Unlock(ai.kind==EnemyKind.Heavy?"HEAVY_DOWN":"FIRST_BLOOD"); }
      HUD.Refresh();
      if(Mode==GameMode.Waves&&alive.Count==0){
        Score+=500; HUD.Banner("WAVE CLEARED","+500");
        StartCoroutine(Delayed(2.2f,NextWave));
      } else if(Mode!=GameMode.Waves){
        if(Mode==GameMode.Deathmatch&&Kills>=fragLimit){ EndMatch(true); return; }
        StartCoroutine(Delayed(2.5f,()=>{ if(Playing) SpawnBot(); }));
      }
    }
    IEnumerator Delayed(float t,System.Action a){ yield return new WaitForSeconds(t); a(); }
    public void OnPlayerDied(string attacker){
      Deaths++; HUD.KillFeed(attacker+" ▸ You"); SynthAudio.PlayerDeathCry();
      VehicleManager.ForceExit();
      if(RespawnsLeft==0){ // three respawns used up: game over
        HUD.Banner("YOU DIED",attacker+" got you — no respawns left · score "+Score);
        Playing=false; StartCoroutine(Delayed(3f,()=>EndMatch(false))); return; }
      if(RespawnsLeft>0) RespawnsLeft--;
      HUD.Banner("YOU DIED",attacker+" got you — "+
        (RespawnsLeft<0?"respawning":RespawnsLeft+" respawn(s) left after this"));
      HUD.Refresh();
      StartCoroutine(Delayed(2.5f,()=>RespawnPlayer(false)));
    }
    void RespawnPlayer(bool fresh){
      int si=fresh?0:Random.Range(0,MapBuilder.PlayerSpawns.Count);
      Vector3 pos=MapBuilder.PlayerSpawns[si];
      float yaw=si<MapBuilder.PlayerSpawnYaws.Count?MapBuilder.PlayerSpawnYaws[si]:180f;
      var cc=player.GetComponent<CharacterController>(); cc.enabled=false;
      // never spawn inside geometry: lift/nudge until capsule is clear
      for(int k=0;k<8&&Physics.CheckCapsule(pos+Vector3.up*.45f,
          pos+Vector3.up*1.45f,.34f,~0,QueryTriggerInteraction.Ignore);k++)
        pos+=Quaternion.Euler(0,yaw,0)*Vector3.back*1.2f+Vector3.up*.05f;
      player.transform.position=pos; player.transform.rotation=Quaternion.Euler(0,yaw,0);
      player.SetPitch(0); // death/vehicle pitch must not carry into spawn view
      cc.enabled=true; player.SuppressInput=false; playerHealth.invulnerable=false;
      playerHealth.ResetHealth(); if(fresh) playerHealth.armour=25;
      HUD.Refresh();
    }
    void SpawnPickups(){
      foreach(var spot in MapBuilder.PickupSpots){
        var p=new GameObject("Pickup"); p.transform.position=spot+Vector3.up*.7f;
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(p.transform,false); box.transform.localScale=Vector3.one*.55f;
        var col=spot.y>3?new Color(.3f,.7f,1f):new Color(.25f,.9f,.4f);
        box.GetComponent<Renderer>().material=ProceduralTextures.Flat(col,0,.6f);
        Object.Destroy(box.GetComponent<Collider>());
        var trig=p.AddComponent<SphereCollider>(); trig.isTrigger=true; trig.radius=1.3f;
        p.AddComponent<Pickup>().kind=spot.y>3?PickupKind.Armour:
          (Random.value<.5f?PickupKind.Health:PickupKind.Ammo);
        p.AddComponent<SpinBob>();
      }
    }
    void EndMatch(bool won){
      Playing=false; Time.timeScale=1f;
      Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
      if(won) SteamManager.Unlock(Mode==GameMode.Deathmatch?"DM_WINNER":"PIER_HELD");
      SteamManager.SubmitScore(Score);
      MainMenu.ShowResults(won,Score,Kills,Deaths,Wave);
    }
  }
  public enum PickupKind{Health,Ammo,Armour}
  public class Pickup : MonoBehaviour {
    public PickupKind kind;
    void OnTriggerEnter(Collider c){
      if(!c.CompareTag("Player")) return;
      var hp=c.GetComponent<Health>(); var ws=c.GetComponentInChildren<WeaponSystem>();
      if(kind==PickupKind.Health) hp.Heal(45);
      else if(kind==PickupKind.Armour) hp.AddArmour(50);
      else if(ws) ws.AddAmmo(60);
      SynthAudio.Click(); HUD.Banner(kind.ToString().ToUpper(),"");
      StartCoroutine(Respawn());
    }
    System.Collections.IEnumerator Respawn(){
      foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled=false;
      GetComponent<Collider>().enabled=false;
      yield return new WaitForSeconds(18f);
      foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled=true;
      GetComponent<Collider>().enabled=true;
    }
  }
  public class SpinBob : MonoBehaviour {
    Vector3 basePos; void Start(){ basePos=transform.position; }
    void Update(){ transform.Rotate(0,90f*Time.deltaTime,0);
      transform.position=basePos+Vector3.up*Mathf.Sin(Time.time*2.4f)*.14f; }
  }
}
