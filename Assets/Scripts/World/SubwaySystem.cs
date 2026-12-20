using System.Collections;
using UnityEngine;
namespace Stormpier {
  // Subway ride logic (WebGL parity): walk down the station stairs to the
  // platform, press 1/2/3 for one of the other three stations, doors close,
  // ride protected in the tube (invulnerable), alight and walk up the stairs.
  public class SubwaySystem : MonoBehaviour {
    public static SubwaySystem Instance;
    public static bool OnPlatform{get;private set;}
    public static bool Riding{get;private set;}
    int current=-1; bool protectedRide;
    void Awake(){ Instance=this; }
    public static void ResetRide(){ if(Instance){ Instance.StopAllCoroutines();
      Riding=false; OnPlatform=false; Instance.protectedRide=false;
      foreach(var st in ParityWorld.Stations) ParityWorld.SetDoors(st,1f);
      SynthAudio.StopRumble(); HUD.SetPrompt(""); } }
    void Update(){
      var gm=GameManager.Instance;
      if(gm==null||!gm.Playing||gm.player==null||Riding) return;
      Vector3 p=gm.player.transform.position;
      current=-1;
      for(int i=0;i<ParityWorld.Stations.Count;i++){
        Vector3 c=ParityWorld.Stations[i].centre;
        if(Mathf.Abs(p.x-c.x)<7.5f&&p.z>c.z-9f&&p.z<c.z+3.2f&&p.y<-2.2f)
          current=i; }
      OnPlatform=current>=0;
      if(protectedRide&&p.y>-1f){ protectedRide=false; // back at street level
        gm.playerHealth.invulnerable=false; }
      if(!OnPlatform){ if(!VehicleManager.Occupied) HUD.SetPrompt(""); return; }
      // destination keys 1/2/3 map to the other stations, in list order
      var dests=new System.Collections.Generic.List<int>();
      for(int i=0;i<ParityWorld.Stations.Count;i++) if(i!=current) dests.Add(i);
      HUD.SetPrompt("SUBWAY "+ParityWorld.Stations[current].name+" — press  "+
        "1  "+ParityWorld.Stations[dests[0]].name+"    2  "+
        ParityWorld.Stations[dests[1]].name+"    3  "+
        ParityWorld.Stations[dests[2]].name);
      for(int k=0;k<3;k++)
        if(Input.GetKeyDown(KeyCode.Alpha1+k)||Input.GetKeyDown(KeyCode.Keypad1+k)){
          StartCoroutine(Ride(current,dests[k])); return; }
    }
    IEnumerator Ride(int from,int to){
      Riding=true; OnPlatform=false;
      var gm=GameManager.Instance;
      var a=ParityWorld.Stations[from]; var b=ParityWorld.Stations[to];
      gm.playerHealth.invulnerable=true; protectedRide=true; // protected in tube
      gm.player.SuppressInput=true;
      Teleport(gm,a.TrainInterior); // step through the open doors
      HUD.SetPrompt("Doors closing — "+b.name);
      for(float t=0;t<1f;t+=Time.deltaTime/0.8f){
        ParityWorld.SetDoors(a,1f-t); yield return null; }
      ParityWorld.SetDoors(a,0f);
      HUD.Banner("SUBWAY","Riding to "+b.name+" — protected in the tube");
      HUD.SetPrompt("");
      SynthAudio.PlayRumble(); CameraShake.Add(.25f);
      yield return new WaitForSeconds(3.5f);
      Teleport(gm,b.TrainInterior);
      SynthAudio.StopRumble(); SynthAudio.Click();
      for(float t=0;t<1f;t+=Time.deltaTime/0.8f){
        ParityWorld.SetDoors(b,t); yield return null; }
      ParityWorld.SetDoors(b,1f); ParityWorld.SetDoors(a,1f);
      gm.player.SuppressInput=false;
      HUD.Banner(b.name.ToUpper(),"Alight and walk up the stairs");
      Riding=false;
    }
    static void Teleport(GameManager gm,Vector3 pos){
      var cc=gm.player.GetComponent<CharacterController>();
      cc.enabled=false; gm.player.transform.position=pos;
      gm.player.transform.rotation=Quaternion.Euler(0,180,0); cc.enabled=true; }
  }
}
