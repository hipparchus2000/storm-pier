using System.Collections.Generic;
using UnityEngine;
namespace Stormpier {
  // WebGL-parity world pieces missing from the first Unity slice:
  //  - one enterable 3-storey building (green ENTER sign, open door,
  //    two-lane switchback stairs with solid steps + balustrades to the roof)
  //  - a 4-station subway (sign arch, open stair pit down to a platform,
  //    track + train with sliding doors; ride logic in SubwaySystem)
  // Built from primitives like MapBuilder; called by MapBuilder before the
  // NavMesh bake. Station holes are cut into the town slab by MapBuilder
  // using Holes below (no CSG in Unity, so the slab is segmented around them).
  public static class ParityWorld {
    public class Station {
      public string name; public Vector3 centre; // surface centre of the hole
      public Transform doorL, doorR;             // sliding train doors
      public Vector3 TrainInterior => centre+new Vector3(0,-3.1f,5.5f);
      public Vector3 PlatformPoint => centre+new Vector3(0,-4.4f,1.2f);
    }
    public static readonly List<Station> Stations=new List<Station>();
    // (x, z, width, depth) holes in the town ground slab, one per station.
    public static readonly Vector4[] Holes={
      new Vector4( 50,-18,12,16), new Vector4(-50,-18,12,16),
      new Vector4(-50, 48,12,16), new Vector4( 50, 48,12,16) };
    static readonly string[] Names={"Pier","Castle","High Street","Market"};
    static Transform root;
    static Material brick,concrete,wood,metal,glass,white,black,green,yellow,railMat;
    public static void Build(Transform parent){
      root=new GameObject("ParityWorld").transform; root.SetParent(parent,false);
      brick=ProceduralTextures.Brick(new Color(.58f,.34f,.24f));
      concrete=ProceduralTextures.Concrete(new Color(.58f,.59f,.60f));
      wood=ProceduralTextures.Wood(new Color(.45f,.30f,.18f));
      metal=ProceduralTextures.Metal(new Color(.30f,.38f,.46f));
      glass=ProceduralTextures.Flat(new Color(.35f,.55f,.70f),.8f,.95f);
      white=ProceduralTextures.Flat(new Color(.92f,.92f,.90f));
      black=ProceduralTextures.Flat(new Color(.08f,.09f,.10f),.4f,.4f);
      green=ProceduralTextures.Flat(new Color(.10f,.75f,.25f),0,.7f);
      yellow=ProceduralTextures.Flat(new Color(.95f,.80f,.10f),0,.6f);
      railMat=ProceduralTextures.Flat(new Color(.65f,.68f,.72f),.9f,.8f);
      EnterableBuilding(new Vector3(20,0,48));
      Stations.Clear();
      for(int i=0;i<Holes.Length;i++) SubwayStation(i);
      // roof armour pickup rewards the climb (spot.y>3 => armour in GameManager)
      MapBuilder.PickupSpots.Add(new Vector3(17,9.8f,45));
    }
    // ---- shared primitive helpers (local coords under a parent) ----
    public static GameObject Box(Transform p,string n,Vector3 pos,Vector3 size,
        Material m,float yaw=0){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n;
      g.transform.SetParent(p,false); g.transform.localPosition=pos;
      g.transform.localScale=size; g.transform.localRotation=Quaternion.Euler(0,yaw,0);
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    public static GameObject Cyl(Transform p,string n,Vector3 pos,float r,float h,
        Material m){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name=n;
      g.transform.SetParent(p,false); g.transform.localPosition=pos;
      g.transform.localScale=new Vector3(r*2,h,r*2);
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    public static void Sign(Transform p,string text,Vector3 pos,float size,Color col,
        float yaw=0){
      var g=new GameObject("Sign_"+text); g.transform.SetParent(p,false);
      g.transform.localPosition=pos; g.transform.localRotation=Quaternion.Euler(0,yaw,0);
      var tm=g.AddComponent<TextMesh>(); tm.text=text; tm.fontSize=64;
      tm.characterSize=size; tm.anchor=TextAnchor.MiddleCenter;
      tm.alignment=TextAlignment.Center; tm.color=col;
      tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
    static void Rail(Transform p,Vector3 a,Vector3 b){
      // balustrade: sloped top rail + posts, thin boxes between two points
      Vector3 mid=(a+b)/2f; float len=Vector3.Distance(a,b);
      var g=Box(p,"Balustrade",mid,new Vector3(.07f,.07f,len),black);
      g.transform.localRotation=Quaternion.LookRotation((b-a).normalized);
      for(int i=0;i<=3;i++){ Vector3 q=Vector3.Lerp(a,b,i/3f);
        Box(p,"Baluster",q-Vector3.up*.45f,new Vector3(.05f,.9f,.05f),black); } }
    // Invisible smooth ramp over visual steps: CharacterController
    // stepOffset alone was unreliable on solid-step boxes (Jeff could
    // not climb), a slope collider always works up and down.
    static void RampCollider(Transform p,Vector3 centre,float width,
        float length,float pitchDeg){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
      g.name="StairRamp"; g.transform.SetParent(p,false);
      g.transform.localPosition=centre;
      g.transform.localScale=new Vector3(width,.08f,length);
      g.transform.localRotation=Quaternion.Euler(pitchDeg,0,0);
      g.GetComponent<Renderer>().enabled=false; }
    static void InteriorLight(Transform p,Vector3 pos,float range=14f){
      var l=new GameObject("InteriorLight").AddComponent<Light>();
      l.transform.SetParent(p,false); l.transform.localPosition=pos;
      l.type=LightType.Point; l.color=new Color(1f,.88f,.70f);
      l.intensity=1.15f; l.range=range; l.shadows=LightShadows.None; }
    // ---- enterable building: 12x10 m, 3 floors of 3 m, roof access ----
    static void EnterableBuilding(Vector3 at){
      var b=new GameObject("EnterableBuilding").transform;
      b.SetParent(root,false); b.position=at;
      const float W=12f,D=10f,FH=3f,T=.35f; // width, depth, floor height, wall
      // ground floor slab + interior floor finish
      Box(b,"Floor0",new Vector3(0,-.15f,0),new Vector3(W,.3f,D),concrete);
      for(int floor=0;floor<3;floor++){
        float y0=floor*FH;
        // north wall (z=-D/2) with open doorway on ground floor, framed
        if(floor==0){
          Box(b,"WallN_L",new Vector3(-3.6f,y0+FH/2,-D/2),new Vector3(4.8f,FH,T),brick);
          Box(b,"WallN_R",new Vector3( 3.6f,y0+FH/2,-D/2),new Vector3(4.8f,FH,T),brick);
          Box(b,"Lintel",new Vector3(0,y0+2.65f,-D/2),new Vector3(2.4f,.7f,T),brick);
          Box(b,"DoorFrameL",new Vector3(-1.15f,y0+1.15f,-D/2),new Vector3(.18f,2.3f,.5f),wood);
          Box(b,"DoorFrameR",new Vector3( 1.15f,y0+1.15f,-D/2),new Vector3(.18f,2.3f,.5f),wood);
          Box(b,"DoorFrameT",new Vector3(0,y0+2.36f,-D/2),new Vector3(2.5f,.18f,.5f),wood);
        } else Box(b,"WallN",new Vector3(0,y0+FH/2,-D/2),new Vector3(W,FH,T),brick);
        Box(b,"WallS",new Vector3(0,y0+FH/2,D/2),new Vector3(W,FH,T),brick);
        Box(b,"WallW",new Vector3(-W/2,y0+FH/2,0),new Vector3(T,FH,D),brick);
        Box(b,"WallE",new Vector3( W/2,y0+FH/2,0),new Vector3(T,FH,D),brick);
        // exterior glass panels (visual only, sit proud of the wall)
        for(int i=-1;i<=1;i++){
          var win=Box(b,"Window",new Vector3(i*3.6f,y0+1.8f,-D/2-.2f),
            new Vector3(1.5f,1.6f,.06f),glass);
          Object.Destroy(win.GetComponent<Collider>()); }
        // floor/roof slab above, with stairwell opening over the east lanes
        // (opening x 3.6..6, z -4.2..1.6; slab built from boxes around it)
        float sy=y0+FH;
        Box(b,"SlabMain",new Vector3(-1.2f,sy-.12f,0),new Vector3(9.6f,.24f,D),concrete);
        Box(b,"SlabEastS",new Vector3(4.8f,sy-.12f,3.3f),new Vector3(2.4f,.24f,3.4f),concrete);
        Box(b,"SlabEastN",new Vector3(4.8f,sy-.12f,-4.6f),new Vector3(2.4f,.24f,.8f),concrete);
        Stairs(b,y0);
        // balustrade along the open stairwell edge on the floor above
        if(floor<2) Rail(b,new Vector3(3.6f,sy+.95f,-4.2f),new Vector3(3.6f,sy+.95f,1.6f));
        // a couple of crates per floor for cover/loot feel
        Box(b,"Crate",new Vector3(-4.2f,y0+.65f,3.4f),new Vector3(1.3f,1.3f,1.3f),wood);
        Box(b,"Crate",new Vector3(-4.2f,y0+1.95f,3.4f),new Vector3(1.3f,1.3f,1.3f),wood);
        InteriorLight(b,new Vector3(0,y0+2.7f,0));
      }
      // roof parapet + ENTER sign over the door (green, WebGL parity)
      float ry=3*FH;
      Box(b,"ParapetN",new Vector3(0,ry+.45f,-D/2),new Vector3(W,.9f,T),brick);
      Box(b,"ParapetS",new Vector3(0,ry+.45f, D/2),new Vector3(W,.9f,T),brick);
      Box(b,"ParapetW",new Vector3(-W/2,ry+.45f,0),new Vector3(T,.9f,D),brick);
      Box(b,"ParapetE",new Vector3( W/2,ry+.45f,0),new Vector3(T,.9f,D),brick);
      var signBoard=Box(b,"EnterSignBoard",new Vector3(0,2.95f,-D/2-.28f),
        new Vector3(2.6f,.62f,.1f),green);
      Object.Destroy(signBoard.GetComponent<Collider>());
      Sign(b,"ENTER",new Vector3(0,2.95f,-D/2-.36f),.11f,Color.white,180f);
    }
    // Two-lane switchback flight rising one floor (3 m): lane A climbs
    // north->south, landing, lane B climbs back south->north, arriving at
    // the slab opening. 8+8 solid steps, rise .1875 m, tread .5 m.
    static void Stairs(Transform b,float y0){
      const int steps=8; const float rise=1.5f/steps, tread=.5f;
      for(int i=0;i<steps;i++){ // lane A x=4.25, z from -3.75 climbing to .25
        float top=y0+rise*(i+1);
        Box(b,"Step",new Vector3(4.25f,(y0+top)/2f,-3.75f+tread*(i+.5f)),
          new Vector3(1.1f,top-y0,tread),concrete); }
      Box(b,"Landing",new Vector3(4.8f,y0+1.35f,.9f),new Vector3(2.2f,.3f,1.3f),concrete);
      for(int i=0;i<steps;i++){ // lane B x=5.35, z from .25 climbing to -3.75
        float top=y0+1.5f+rise*(i+1);
        Box(b,"Step",new Vector3(5.35f,(y0+top)/2f,.25f-tread*(i+.5f)),
          new Vector3(1.1f,top-y0,tread),concrete); }
      float ang=Mathf.Atan2(1.5f,4f)*Mathf.Rad2Deg, len=Mathf.Sqrt(1.5f*1.5f+16f);
      RampCollider(b,new Vector3(4.25f,y0+.78f,-1.75f),1.1f,len,-ang);
      RampCollider(b,new Vector3(5.35f,y0+2.28f,-1.75f),1.1f,len,ang);
      Rail(b,new Vector3(3.72f,y0+1.0f,-3.75f),new Vector3(3.72f,y0+2.5f,.25f));
      Rail(b,new Vector3(4.82f,y0+2.5f,.25f),new Vector3(4.82f,y0+4.0f,-3.75f));
    }
    // ---- subway station: arch + stair pit + platform + train ----
    static void SubwayStation(int idx){
      Vector4 h=Holes[idx];
      var st=new Station{name=Names[idx],centre=new Vector3(h.x,0,h.y)};
      Stations.Add(st);
      var s=new GameObject("Subway_"+st.name).transform;
      s.SetParent(root,false); s.position=st.centre;
      const float PY=-4.4f; // platform top height
      // cover slab at street level over the pit except the stair opening
      // (opening x -1.8..1.8, z -8..1.8; stairs descend towards +z)
      Box(s,"CoverW",new Vector3(-3.9f,-.12f,0),new Vector3(4.2f,.24f,16),concrete);
      Box(s,"CoverE",new Vector3( 3.9f,-.12f,0),new Vector3(4.2f,.24f,16),concrete);
      Box(s,"CoverS",new Vector3(0,-.12f,4.9f),new Vector3(3.6f,.24f,6.2f),concrete);
      // underground box: platform floor, walls, ceiling under the cover
      Box(s,"Platform",new Vector3(0,PY-.2f,0),new Vector3(16,.4f,20),concrete);
      Box(s,"WallW",new Vector3(-8,PY+2.2f,0),new Vector3(.4f,4.8f,20),brick);
      Box(s,"WallE",new Vector3( 8,PY+2.2f,0),new Vector3(.4f,4.8f,20),brick);
      Box(s,"WallS",new Vector3(0,PY+2.2f,10),new Vector3(16,4.8f,.4f),brick);
      Box(s,"WallN",new Vector3(0,PY+2.2f,-10),new Vector3(16,4.8f,.4f),brick);
      // yellow platform edge line + track bed + rails (train side, z~5.5)
      var edge=Box(s,"EdgeLine",new Vector3(0,PY+.02f,3.4f),new Vector3(15,.04f,.5f),yellow);
      Object.Destroy(edge.GetComponent<Collider>());
      Box(s,"TrackBed",new Vector3(0,PY-.55f,5.5f),new Vector3(16,.3f,3.4f),black);
      foreach(float dz in new[]{-0.75f,0.75f})
        Box(s,"Rail",new Vector3(0,PY-.32f,5.5f+dz),new Vector3(16,.12f,.12f),railMat);
      // stairs: 22 solid steps from street (z=-7.6) down to platform (z=2.3)
      const int steps=22; float rise=-PY/steps, tread=9.9f/steps;
      for(int i=0;i<steps;i++){
        float top=-rise*(i+1);
        Box(s,"StairStep",new Vector3(0,(top+PY)/2f,-7.6f+tread*(i+.5f)),
          new Vector3(3.4f,top-PY,tread),concrete); }
      float sang=Mathf.Atan2(-PY,9.9f)*Mathf.Rad2Deg;
      RampCollider(s,new Vector3(0,PY/2f+.03f,-2.65f),3.4f,
        Mathf.Sqrt(PY*PY+9.9f*9.9f),sang);
      InteriorLight(s,new Vector3(-4,PY+3.6f,0),18f);
      InteriorLight(s,new Vector3(4,PY+3.6f,0),18f);
      Rail(s,new Vector3(-1.75f,1.0f,-7.6f),new Vector3(-1.75f,PY+1.0f,2.3f));
      Rail(s,new Vector3( 1.75f,1.0f,-7.6f),new Vector3( 1.75f,PY+1.0f,2.3f));
      // sign arch over the stair entrance
      Box(s,"ArchPostL",new Vector3(-2.1f,1.6f,-7.9f),new Vector3(.3f,3.2f,.3f),metal);
      Box(s,"ArchPostR",new Vector3( 2.1f,1.6f,-7.9f),new Vector3(.3f,3.2f,.3f),metal);
      var board=Box(s,"ArchBoard",new Vector3(0,3.35f,-7.9f),new Vector3(4.8f,.8f,.18f),metal);
      Object.Destroy(board.GetComponent<Collider>());
      Sign(s,"SUBWAY · "+st.name.ToUpper(),new Vector3(0,3.35f,-8.02f),.13f,
        new Color(1f,.85f,.3f),180f);
      Sign(s,st.name.ToUpper(),new Vector3(0,PY+3.4f,-9.75f),.16f,Color.white,0f);
      Train(s,st,PY);
    }
    static void Train(Transform s,Station st,float PY){
      var t=new GameObject("Train").transform; t.SetParent(s,false);
      t.localPosition=new Vector3(0,PY,5.5f);
      var paint=ProceduralTextures.Metal(new Color(.72f,.20f,.16f));
      Box(t,"TrainFloor",new Vector3(0,.35f,0),new Vector3(14,.25f,2.7f),metal);
      Box(t,"TrainRoof",new Vector3(0,3.05f,0),new Vector3(14,.25f,2.7f),metal);
      Box(t,"TrainFarWall",new Vector3(0,1.7f,1.3f),new Vector3(14,2.5f,.15f),paint);
      Box(t,"TrainEndL",new Vector3(-7,1.7f,0),new Vector3(.15f,2.5f,2.7f),paint);
      Box(t,"TrainEndR",new Vector3( 7,1.7f,0),new Vector3(.15f,2.5f,2.7f),paint);
      // platform-side wall with a 1.8 m door opening at centre
      Box(t,"TrainWallL",new Vector3(-3.95f,1.7f,-1.3f),new Vector3(6.1f,2.5f,.15f),paint);
      Box(t,"TrainWallR",new Vector3( 3.95f,1.7f,-1.3f),new Vector3(6.1f,2.5f,.15f),paint);
      Box(t,"TrainLintel",new Vector3(0,2.75f,-1.3f),new Vector3(1.8f,.4f,.15f),paint);
      // sliding doors (start open: parked over the wall segments)
      st.doorL=Box(t,"TrainDoorL",new Vector3(-1.35f,1.55f,-1.42f),
        new Vector3(.9f,2.1f,.08f),glass).transform;
      st.doorR=Box(t,"TrainDoorR",new Vector3( 1.35f,1.55f,-1.42f),
        new Vector3(.9f,2.1f,.08f),glass).transform;
      for(int i=-3;i<=3;i++){ if(i==0) continue;
        var win=Box(t,"TrainWindow",new Vector3(i*1.9f,2.1f,-1.4f),
          new Vector3(1.2f,.8f,.05f),glass);
        Object.Destroy(win.GetComponent<Collider>()); }
    }
    // Door slide targets: open = parked at +-1.35, closed = meeting at 0.
    public static void SetDoors(Station st,float open01){
      if(st==null||st.doorL==null) return;
      float x=Mathf.Lerp(.45f,1.35f,open01);
      st.doorL.localPosition=new Vector3(-x,1.55f,-1.42f);
      st.doorR.localPosition=new Vector3( x,1.55f,-1.42f); }
  }
}
