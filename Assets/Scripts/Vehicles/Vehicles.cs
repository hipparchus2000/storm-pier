using System.Collections.Generic;
using UnityEngine;
namespace Stormpier {
  // Drivable vehicles (WebGL parity): press V near the car / tank /
  // helicopter to enter or exit. Car: WASD drive. Tank: WASD hull, mouse
  // turret, click/hold cannon (blast bigger than a grenade). Helicopter:
  // mouse yaw/pitch, WASD move, Space up, C down, hold LMB pod minigun;
  // land on ground or a flat roof (yellow H pad) before exiting. Occupied
  // heli view is a HUD frame/ring and its own glass is hidden.
  // Movement is kinematic with a ground raycast + forward obstruction check;
  // no rigidbody vehicle physics (keeps the modest-laptop budget).
  public enum VehicleKind { Car, Tank, Helicopter }
  public class Vehicle : MonoBehaviour {
    public VehicleKind kind; public string displayName;
    public Transform turret, barrelTip, rotor, glass, podL, podR, tailRotor;
    public Vector3 seatLocal; public float speed, yaw, pitch, cannonCool, gunCool;
    public bool grounded=true; public bool podFlip; public float health=300f;
    public Vector3 velocity;
    public Vector3 SeatWorld => transform.TransformPoint(seatLocal);
  }
  public class VehicleManager : MonoBehaviour {
    public static VehicleManager Instance;
    public static bool Occupied => Instance!=null&&Instance.current!=null;
    public static bool TouchUseQueued;
    public static bool InHelicopter=>Instance!=null&&Instance.current!=null&&
      Instance.current.kind==VehicleKind.Helicopter;
    public static System.Collections.Generic.List<Vector3> Positions{
      get{ var l=new System.Collections.Generic.List<Vector3>();
        if(Instance) foreach(var v in Instance.vehicles) l.Add(v.transform.position);
        return l; } }
    public static void DamageCurrent(float dmg,string attacker){
      var i=Instance; if(i==null||i.current==null) return;
      i.current.health-=dmg; HUD.DamageFrom(i.current.transform.position+Vector3.back*8f);
      if(i.current.health<=0){ HUD.Banner("VEHICLE DESTROYED","Forced landing");
        i.current.health=80f; i.current.grounded=true;
        var p=i.current.transform.position; p.y=GroundHeight(p,i.current.transform)+1.15f;
        i.current.transform.position=p; } } // Android USE button (secondary)
    readonly List<Vehicle> vehicles=new List<Vehicle>();
    Vehicle current;
    void Awake(){ Instance=this; }
    void Start(){ SpawnAll(); } // after MapBuilder, so NavMesh ignores vehicles
    public static void ForceExit(){ if(Instance&&Instance.current) Instance.Exit(true); }
    void SpawnAll(){
      // Clear, findable spots on/near main road from player spawn (0,18)
      vehicles.Add(BuildCar(new Vector3(12,0,14),90f));
      vehicles.Add(BuildTank(new Vector3(-16,0,22),-90f));
      vehicles.Add(BuildHeli(new Vector3(52,0,18),-90f));
    }
    // ---------- enter / exit ----------
    void Update(){
      var gm=GameManager.Instance;
      if(gm==null||!gm.Playing||gm.player==null) return;
      bool use=Input.GetKeyDown(KeyCode.V)||TouchUseQueued; TouchUseQueued=false;
      if(current!=null){ Drive(gm,current); if(use) TryExit(gm); return; }
      Vehicle near=null; float best=5f;
      foreach(var v in vehicles){ float d=Vector3.Distance(
          gm.player.transform.position,v.transform.position);
        if(d<best){ best=d; near=v; } }
      if(near!=null&&!SubwaySystem.OnPlatform)
        HUD.SetPrompt("V — Enter "+near.displayName);
      else if(!SubwaySystem.OnPlatform&&!SubwaySystem.Riding) HUD.SetPrompt("");
      if(use&&near!=null) Enter(gm,near);
    }
    void Enter(GameManager gm,Vehicle v){
      current=v; v.yaw=v.transform.eulerAngles.y; v.pitch=0; v.speed=0;
      gm.player.SuppressInput=true; gm.playerHealth.invulnerable=true;
      gm.player.GetComponent<CharacterController>().enabled=false;
      if(gm.weapons&&gm.weapons.viewRoot) gm.weapons.viewRoot.gameObject.SetActive(false);
      if(v.glass) v.glass.gameObject.SetActive(false); // own glass hidden
      HUD.Banner(v.displayName.ToUpper(), v.kind==VehicleKind.Helicopter?
        "Space up · C down · hold LMB minigun · land before V to exit":
        v.kind==VehicleKind.Tank?"WASD drive · mouse turret · LMB cannon · V exit":
        "WASD drive · V exit");
      SynthAudio.Click();
    }
    void TryExit(GameManager gm){
      if(current.kind==VehicleKind.Helicopter&&!current.grounded){
        HUD.Banner("HELICOPTER","Land on the ground or a flat roof before exiting");
        return; }
      Exit(false);
    }
    void Exit(bool forced){
      var gm=GameManager.Instance; if(gm==null||current==null) return;
      var v=current; current=null;
      Vector3 side=v.transform.position+v.transform.right*2.6f;
      side.y=GroundHeight(side,v.transform)+1.05f;
      var cc=gm.player.GetComponent<CharacterController>();
      gm.player.transform.position=side;
      gm.player.transform.rotation=Quaternion.Euler(0,v.yaw,0);
      cc.enabled=true; gm.player.SuppressInput=false;
      gm.playerHealth.invulnerable=false; gm.player.SetPitch(0);
      if(gm.weapons&&gm.weapons.viewRoot) gm.weapons.viewRoot.gameObject.SetActive(true);
      if(v.glass) v.glass.gameObject.SetActive(true);
      HUD.VehicleHud("",false); HUD.SetPrompt("");
      if(!forced) SynthAudio.Click();
    }
    // ---------- driving ----------
    void Drive(GameManager gm,Vehicle v){
      float dt=Time.deltaTime;
      float mx=Input.GetAxisRaw("Mouse X")*gm.player.sensitivity;
      float my=Input.GetAxisRaw("Mouse Y")*gm.player.sensitivity;
      float f=Input.GetAxisRaw("Vertical"), s=Input.GetAxisRaw("Horizontal");
      if(v.kind==VehicleKind.Car){
        v.speed=Mathf.MoveTowards(v.speed,f*(f>=0?22f:8f),dt*(f!=0?14f:20f));
        v.yaw+=s*Mathf.Clamp(v.speed,-6f,6f)*dt*7f;
        MoveGround(v,Quaternion.Euler(0,v.yaw,0)*Vector3.forward*v.speed*dt,.55f);
        v.pitch=Mathf.Clamp(v.pitch-my,-40f,40f);
        HUD.VehicleHud("CAR  "+Mathf.RoundToInt(Mathf.Abs(v.speed)*3.6f)+" km/h",false);
      } else if(v.kind==VehicleKind.Tank){
        v.speed=Mathf.MoveTowards(v.speed,f*11f,dt*9f);
        v.yaw+=s*dt*38f; // turn in place
        MoveGround(v,Quaternion.Euler(0,v.yaw,0)*Vector3.forward*v.speed*dt,.95f);
        // mouse turret, independent of hull
        v.turret.Rotate(0,mx,0,Space.Self);
        v.pitch=Mathf.Clamp(v.pitch-my,-14f,26f);
        v.barrelTip.parent.localRotation=Quaternion.Euler(v.pitch,0,0);
        v.cannonCool-=dt;
        if(Input.GetMouseButton(0)&&v.cannonCool<=0) FireCannon(gm,v);
        HUD.VehicleHud("TANK  "+Mathf.RoundToInt(Mathf.Abs(v.speed)*3.6f)+
          " km/h   Cannon "+(v.cannonCool<=0?"READY":"…"),false);
      } else { // helicopter
        v.yaw+=mx; v.pitch=Mathf.Clamp(v.pitch-my,-55f,55f);
        Quaternion face=Quaternion.Euler(0,v.yaw,0);
        float boost=Input.GetKey(KeyCode.LeftShift)?1.8f:1f;
        // W flies toward camera pitch as well as forward; velocity smoothed
        Vector3 wish=(Quaternion.Euler(v.pitch,v.yaw,0)*Vector3.forward*f+
          face*Vector3.right*s)*17f*boost;
        float vy=(Input.GetKey(KeyCode.Space)?8f:0f)-
                 (Input.GetKey(KeyCode.C)||Input.GetKey(KeyCode.LeftControl)?8f:0f);
        wish.y+=vy;
        v.velocity=Vector3.Lerp(v.velocity,wish,1f-Mathf.Exp(-dt*2.2f));
        Vector3 move=v.velocity;
        Vector3 next=v.transform.position+move*dt;
        // sphere collision vs buildings/props, ignoring own airframe
        Vector3 step=next-v.transform.position;
        if(step.sqrMagnitude>.0001f)
          foreach(var h in Physics.SphereCastAll(v.transform.position,1.5f,
              step.normalized,step.magnitude,~0,QueryTriggerInteraction.Ignore)){
            if(h.transform.IsChildOf(v.transform)) continue;
            if(h.point.y<GroundHeight(h.point,v.transform)+.3f) continue;
            next=v.transform.position; v.velocity*=.25f; break; }
        next.x=Mathf.Clamp(next.x,-72f,72f); next.z=Mathf.Clamp(next.z,-72f,64f);
        float floor=GroundHeight(next,v.transform)+1.15f;
        v.grounded=next.y<=floor+.05f&&vy<=0f;
        next.y=Mathf.Clamp(next.y,floor,62f);
        v.transform.position=next;
        v.transform.rotation=Quaternion.Euler(f*7f,v.yaw,-s*9f); // tilt feel
        if(v.rotor) v.rotor.Rotate(0,dt*900f,0,Space.Self);
        if(v.tailRotor) v.tailRotor.Rotate(dt*1400f,0,0,Space.Self);
        v.gunCool-=dt;
        if(Input.GetMouseButton(0)&&v.gunCool<=0) FireMinigun(gm,v);
        float alt=Mathf.Max(0f,next.y-floor+1.15f);
        HUD.VehicleHud("HELICOPTER  HULL "+Mathf.CeilToInt(v.health)+"  ALT "+Mathf.RoundToInt(alt)+" m   SPD "+
          Mathf.RoundToInt(move.magnitude*3.6f)+" km/h   HDG "+
          Mathf.RoundToInt(((v.yaw%360)+360)%360)+"°"+
          (v.grounded?"   LANDED — V to exit":""),true);
      }
      // seat the player/camera; tank camera follows the turret
      float camYaw=v.kind==VehicleKind.Tank?
        v.turret.eulerAngles.y:v.yaw;
      gm.player.transform.position=v.SeatWorld-Vector3.up*1.62f;
      gm.player.transform.rotation=Quaternion.Euler(0,camYaw,0);
      gm.player.SetPitch(v.pitch);
      if(v.rotor&&v.kind!=VehicleKind.Helicopter) v.rotor.Rotate(0,dt*360f,0,Space.Self);
    }
    void MoveGround(Vehicle v,Vector3 delta,float rideHeight){
      Vector3 next=v.transform.position+delta;
      next.x=Mathf.Clamp(next.x,-72f,72f); next.z=Mathf.Clamp(next.z,-72f,64f);
      // stop for walls/props ahead (ignore ground-like hits below ride height)
      if(delta.sqrMagnitude>.0001f){
        Vector3 dir=delta.normalized;
        foreach(var h in Physics.RaycastAll(v.transform.position+Vector3.up*1.1f,
            dir,delta.magnitude+1.9f,~0,QueryTriggerInteraction.Ignore)){
          if(h.transform.IsChildOf(v.transform)) continue;
          if(h.point.y<GroundHeight(h.point,v.transform)+.4f) continue;
          next=v.transform.position; v.speed=0; break; } }
      next.y=GroundHeight(next,v.transform)+rideHeight;
      v.transform.position=next;
      v.transform.rotation=Quaternion.Euler(0,v.yaw,0);
      v.grounded=true;
    }
    static float GroundHeight(Vector3 at,Transform ignore){
      float best=0f;
      foreach(var h in Physics.RaycastAll(at+Vector3.up*40f,Vector3.down,90f,~0,
          QueryTriggerInteraction.Ignore)){
        if(ignore&&h.transform.IsChildOf(ignore)) continue;
        if(h.point.y<at.y+6f&&h.point.y>best) best=h.point.y; }
      return best; }
    void FireCannon(GameManager gm,Vehicle v){
      v.cannonCool=1.6f; SynthAudio.Cannon(); CameraShake.Add(.7f);
      Vector3 dir=v.barrelTip.forward;
      // Spawn clear of the barrel: tip sat inside the barrel capsule
      // collider, so the round visibly blew up in the barrel.
      Vector3 from=v.barrelTip.position+dir*1.4f;
      Vector3 end=from+dir*160f;
      // RaycastAll skipping own vehicle/player and point-blank hits
      RaycastHit best=default; bool found=false;
      foreach(var h in Physics.RaycastAll(from,dir,160f,~0,
          QueryTriggerInteraction.Ignore)){
        if(h.distance<2.5f) continue;
        if(h.transform.IsChildOf(v.transform)||
           h.transform.IsChildOf(gm.player.transform)) continue;
        if(!found||h.distance<best.distance){ best=h; found=true; } }
      if(found) end=best.point;
      TracerFX.Spawn(from,end,new Color(1f,.6f,.2f));
      ImpactFX.Explosion(from,.55f); // muzzle blast, not the impact
      Explosion.BigAt(end,"You"); // bigger than a grenade, WebGL parity
    }
    void FireMinigun(GameManager gm,Vehicle v){
      v.gunCool=1f/12f; SynthAudio.Minigun(); v.podFlip=!v.podFlip;
      Vector3 from=(v.podFlip?v.podL:v.podR).position;
      Vector3 dir=gm.player.LookDir;
      dir=(dir+gm.player.cam.transform.right*Random.Range(-.012f,.012f)+
           gm.player.cam.transform.up*Random.Range(-.012f,.012f)).normalized;
      Vector3 end=from+dir*220f;
      // RaycastAll + skip own airframe/player: pod ray used to hit itself
      RaycastHit best=default; bool found=false;
      foreach(var h in Physics.RaycastAll(from,dir,220f,~0,
          QueryTriggerInteraction.Ignore)){
        if(h.transform.IsChildOf(v.transform)||
           h.transform.IsChildOf(gm.player.transform)) continue;
        if(!found||h.distance<best.distance){ best=h; found=true; } }
      if(found){ end=best.point;
        var hp=best.collider.GetComponentInParent<Health>();
        if(hp!=null){ bool wasDead=hp.Dead;
          hp.TakeDamage(14f,"You"); HUD.Hitmarker(!wasDead&&hp.Dead);
          var ai=best.collider.GetComponentInParent<EnemyAI>();
          if(ai) ai.Alert();
        } else ImpactFX.Spawn(best.point,best.normal,best.collider.sharedMaterial); }
      foreach(var ai in gm.Alive) if(ai) ai.Alert(); // gunfire alerts map
      TracerFX.Spawn(from,end,new Color(1f,.85f,.4f));
    }
    // ---------- procedural vehicle models ----------
    static Material M(Color c,float met=0f,float sm=.4f)=>
      ProceduralTextures.Flat(c,met,sm);
    Vehicle BuildCar(Vector3 at,float yaw){
      var g=new GameObject("Vehicle_Car"); g.transform.position=at+Vector3.up*.55f;
      g.transform.rotation=Quaternion.Euler(0,yaw,0);
      var paint=M(new Color(.75f,.25f,.18f),.6f,.8f);
      ParityWorld.Box(g.transform,"Body",new Vector3(0,0,0),
        new Vector3(1.8f,.65f,4.3f),paint);
      var glass=ParityWorld.Box(g.transform,"Cabin",new Vector3(0,.57f,-.2f),
        new Vector3(1.6f,.6f,2.2f),M(new Color(.35f,.55f,.70f),.8f,.95f));
      foreach(var o in new[]{new Vector3(-.82f,-.19f,1.45f),new Vector3(.82f,-.19f,1.45f),
                             new Vector3(-.82f,-.19f,-1.45f),new Vector3(.82f,-.19f,-1.45f)}){
        var w=ParityWorld.Cyl(g.transform,"Wheel",o,.36f,.24f,M(Color.black));
        w.transform.localRotation=Quaternion.Euler(0,0,90); }
      var v=g.AddComponent<Vehicle>(); v.kind=VehicleKind.Car;
      v.displayName="Car"; v.seatLocal=new Vector3(-.4f,1.05f,-.1f);
      v.glass=glass.transform; return v; }
    Vehicle BuildTank(Vector3 at,float yaw){
      var g=new GameObject("Vehicle_Tank"); g.transform.position=at+Vector3.up*.95f;
      g.transform.rotation=Quaternion.Euler(0,yaw,0);
      var armour=M(new Color(.32f,.38f,.26f),.35f,.5f);
      ParityWorld.Box(g.transform,"Hull",Vector3.zero,
        new Vector3(3.1f,1.0f,6.4f),armour);
      foreach(float sx in new[]{-1.45f,1.45f})
        ParityWorld.Box(g.transform,"Track",new Vector3(sx,-.45f,0),
          new Vector3(.7f,.9f,6.6f),M(new Color(.12f,.12f,.12f)));
      var turret=new GameObject("Turret").transform;
      turret.SetParent(g.transform,false); turret.localPosition=new Vector3(0,.85f,-.3f);
      ParityWorld.Box(turret,"TurretBody",Vector3.zero,
        new Vector3(2.2f,.75f,3.0f),armour);
      var barrelPivot=new GameObject("BarrelPivot").transform;
      barrelPivot.SetParent(turret,false);
      barrelPivot.localPosition=new Vector3(0,.12f,1.4f);
      var barrel=ParityWorld.Cyl(barrelPivot,"Barrel",new Vector3(0,0,2.1f),
        .11f,4.2f,M(new Color(.2f,.22f,.2f),.6f,.6f));
      barrel.transform.localRotation=Quaternion.Euler(90,0,0);
      barrel.GetComponent<Collider>().enabled=false; // never block own shell
      var tip=new GameObject("BarrelTip").transform;
      tip.SetParent(barrelPivot,false); tip.localPosition=new Vector3(0,0,4.3f);
      var v=g.AddComponent<Vehicle>(); v.kind=VehicleKind.Tank;
      v.displayName="Tank"; v.turret=turret; v.barrelTip=tip;
      v.seatLocal=new Vector3(0,1.75f,-.3f); return v; }
    Vehicle BuildHeli(Vector3 at,float yaw){
      // yellow H pad (WebGL parity) under the helicopter
      var pad=new GameObject("HeliPad"); pad.transform.position=at;
      var disc=ParityWorld.Cyl(pad.transform,"Pad",new Vector3(0,.06f,0),
        5f,.12f,M(new Color(.25f,.27f,.30f)));
      Object.Destroy(disc.GetComponent<Collider>());
      ParityWorld.Sign(pad.transform,"H",new Vector3(0,1.1f,-5.2f),.55f,
        new Color(.95f,.80f,.10f));
      var g=new GameObject("Vehicle_Helicopter");
      g.transform.position=at+Vector3.up*1.15f;
      g.transform.rotation=Quaternion.Euler(0,yaw,0);
      var paint=M(new Color(.20f,.42f,.55f),.5f,.7f);
      var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);
      body.name="Body"; body.transform.SetParent(g.transform,false);
      body.transform.localScale=new Vector3(2.1f,1.9f,4.6f);
      body.GetComponent<Renderer>().sharedMaterial=paint;
      var glass=GameObject.CreatePrimitive(PrimitiveType.Sphere);
      glass.name="Glass"; glass.transform.SetParent(g.transform,false);
      glass.transform.localPosition=new Vector3(0,.15f,1.55f);
      glass.transform.localScale=new Vector3(1.7f,1.35f,1.6f);
      glass.GetComponent<Renderer>().sharedMaterial=
        M(new Color(.35f,.60f,.75f),.8f,.95f);
      ParityWorld.Box(g.transform,"Tail",new Vector3(0,.35f,-4.2f),
        new Vector3(.45f,.55f,4.4f),paint);
      ParityWorld.Box(g.transform,"TailFin",new Vector3(0,.95f,-6.2f),
        new Vector3(.1f,1.3f,.8f),paint);
      var rotor=new GameObject("Rotor").transform;
      rotor.SetParent(g.transform,false); rotor.localPosition=new Vector3(0,1.25f,0);
      ParityWorld.Box(rotor,"BladeA",Vector3.zero,new Vector3(11f,.06f,.42f),
        M(Color.black));
      ParityWorld.Box(rotor,"BladeB",Vector3.zero,new Vector3(.42f,.06f,11f),
        M(Color.black));
      foreach(var b in rotor.GetComponentsInChildren<Collider>()) b.enabled=false;
      foreach(float sx in new[]{-1.05f,1.05f}){
        ParityWorld.Box(g.transform,"Skid",new Vector3(sx,-1.05f,0),
          new Vector3(.12f,.12f,3.6f),M(Color.black));
        ParityWorld.Box(g.transform,"SkidLeg",new Vector3(sx,-.65f,.9f),
          new Vector3(.1f,.8f,.1f),M(Color.black));
        ParityWorld.Box(g.transform,"SkidLeg",new Vector3(sx,-.65f,-.9f),
          new Vector3(.1f,.8f,.1f),M(Color.black)); }
      ParityWorld.Box(g.transform,"Stripe",new Vector3(0,-.25f,.4f),
        new Vector3(2.16f,.32f,3.4f),M(new Color(.95f,.55f,.1f),.4f,.6f));
      ParityWorld.Box(g.transform,"Intake",new Vector3(0,1.05f,-.6f),
        new Vector3(1.1f,.45f,1.6f),M(new Color(.12f,.14f,.16f),.6f,.5f));
      var tailRotor=new GameObject("TailRotor").transform;
      tailRotor.SetParent(g.transform,false);
      tailRotor.localPosition=new Vector3(.32f,.95f,-6.2f);
      ParityWorld.Box(tailRotor,"TailBlade",Vector3.zero,
        new Vector3(.06f,1.7f,.22f),M(Color.black));
      foreach(var b in tailRotor.GetComponentsInChildren<Collider>()) b.enabled=false;
      var podL=new GameObject("PodL").transform; podL.SetParent(g.transform,false);
      podL.localPosition=new Vector3(-1.35f,-.45f,1.2f);
      var podR=new GameObject("PodR").transform; podR.SetParent(g.transform,false);
      podR.localPosition=new Vector3(1.35f,-.45f,1.2f);
      ParityWorld.Box(g.transform,"PodBodyL",podL.localPosition,
        new Vector3(.42f,.42f,1.5f),M(new Color(.16f,.18f,.20f),.5f,.6f));
      ParityWorld.Box(g.transform,"PodBodyR",podR.localPosition,
        new Vector3(.42f,.42f,1.5f),M(new Color(.16f,.18f,.20f),.5f,.6f));
      var v=g.AddComponent<Vehicle>(); v.kind=VehicleKind.Helicopter;
      v.displayName="Helicopter"; v.rotor=rotor; v.glass=glass.transform;
      v.podL=podL; v.podR=podR; v.tailRotor=tailRotor; v.seatLocal=new Vector3(0,.45f,1.1f);
      return v; }
  }
}
