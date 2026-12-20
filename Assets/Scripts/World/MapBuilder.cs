using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
namespace Stormpier {
  // Free-roam harbour town, ~170m across: pier + sea, warehouses, container
  // yard with crane, lighthouse, streets of houses, castle headland, cover
  // everywhere, ramps/platforms for vertical play. Built at runtime from
  // primitives + procedural textures; bake NavMesh after build.
  public static class MapBuilder {
    public static List<Vector3> EnemySpawns=new List<Vector3>();
    public static List<Vector3> PlayerSpawns=new List<Vector3>();
    public static List<float> PlayerSpawnYaws=new List<float>();
    public static List<Vector3> PickupSpots=new List<Vector3>();
    static Transform root; static System.Random rng;
    static Material brickRed,brickPale,concrete,asphalt,wood,metalBlue,metalRust,
      grass,roofSlate,roofRed,water,white,black,glass,crateMat,barrelMat,leaf,trunk;
    public static void Build(int seed=7){
      rng=new System.Random(seed);
      EnemySpawns.Clear(); PlayerSpawns.Clear(); PlayerSpawnYaws.Clear(); PickupSpots.Clear();
      root=new GameObject("Map").transform;
      brickRed=ProceduralTextures.Brick(new Color(.52f,.27f,.20f));
      brickPale=ProceduralTextures.Brick(new Color(.68f,.58f,.45f));
      concrete=ProceduralTextures.Concrete(new Color(.55f,.56f,.57f));
      asphalt=ProceduralTextures.Asphalt();
      wood=ProceduralTextures.Wood(new Color(.45f,.30f,.18f));
      metalBlue=ProceduralTextures.Metal(new Color(.16f,.32f,.52f));
      metalRust=ProceduralTextures.Metal(new Color(.52f,.30f,.18f));
      grass=ProceduralTextures.Grass();
      roofSlate=ProceduralTextures.Roof(new Color(.22f,.25f,.32f));
      roofRed=ProceduralTextures.Roof(new Color(.48f,.22f,.16f));
      water=ProceduralTextures.Water();
      white=ProceduralTextures.Flat(new Color(.92f,.92f,.90f));
      black=ProceduralTextures.Flat(new Color(.08f,.09f,.10f),.4f,.4f);
      glass=ProceduralTextures.Flat(new Color(.35f,.55f,.70f),.8f,.95f);
      crateMat=ProceduralTextures.Wood(new Color(.55f,.40f,.24f));
      barrelMat=ProceduralTextures.Metal(new Color(.65f,.18f,.12f));
      leaf=ProceduralTextures.Flat(new Color(.16f,.34f,.15f));
      trunk=ProceduralTextures.Wood(new Color(.32f,.22f,.14f));

      // ground zones: town slab (segmented around the 4 subway stair
      // pits), grass headland, pier, sea
      TownGround();
      Box("Headland",new Vector3(-58,-.4f,-62),new Vector3(70,1.2f,55),grass);
      Box("Pier",new Vector3(28,-.3f,-58),new Vector3(16,.8f,52),wood);
      var sea=Box("Sea",new Vector3(0,-1.6f,-130),new Vector3(420,.5f,150),water);
      sea.GetComponent<Collider>().enabled=false;
      // roads with centre lines
      Road(new Vector3(0,.02f,18),new Vector3(140,.05f,9));
      Road(new Vector3(-6,.02f,-8),new Vector3(9,.05f,80));
      Road(new Vector3(38,.02f,-20),new Vector3(9,.05f,60));

      // streets of houses (both sides, varied)
      for(int i=0;i<7;i++){ House(-60+i*17,34f,0f); House(-52+i*17,2f,180f); }
      // warehouses + container yard + crane
      Warehouse(-42,-34,0); Warehouse(-14,-38,0); Warehouse(58,26,90);
      ContainerYard(30,-34);
      Crane(44,-48);
      Lighthouse(28,-82);
      Castle(-62,-68);
      // cover: crates, barriers, barrels, sandbags, cars
      for(int i=0;i<46;i++){
        float x=Rand(-66,66), z=Rand(-52,52);
        if(Mathf.Abs(z-18)<7||Mathf.Abs(x+6)<7) continue;
        int k=rng.Next(5);
        if(k==0) CrateStack(x,z); else if(k==1) Barrier(x,z,Rand(0,180));
        else if(k==2) BarrelCluster(x,z); else if(k==3) Car(x,z,Rand(0,360));
        else Sandbags(x,z,Rand(0,180));
      }
      // ramps to warehouse roofs / platforms (vertical UT-style routes)
      Ramp(new Vector3(-42,0,-22),new Vector3(-42,6.2f,-30),4f);
      Ramp(new Vector3(52,0,14),new Vector3(58,6.2f,20),4f);
      Platform(new Vector3(0,4.2f,-14),new Vector3(14,.5f,10));
      Ramp(new Vector3(-12,0,-14),new Vector3(-7,4.2f,-14),3.4f);
      Ramp(new Vector3(12,0,-14),new Vector3(7,4.2f,-14),3.4f);
      // lamps, trees, fences
      for(int i=0;i<14;i++) Lamp(-63+i*10,12.5f);
      for(int i=0;i<26;i++) Tree(Rand(-80,80),Rand(-80,58));
      Fence(new Vector3(0,0,58),150,0); Fence(new Vector3(-74,0,0),120,90);
      Fence(new Vector3(74,0,0),120,90); Fence(new Vector3(0,0,-34),60,0);

      // Curated clear spawns on roads/plaza (never facing a house wall):
      // main road west/east, harbour road south, pier approach south.
      // y=.15 = feet just above ground (cc capsule bottom is at origin).
      // All verified clear of houses/containers/vehicles; old (38,6) was
      // inside a house wall and (28,-30) could land in a container.
      PlayerSpawns.AddRange(new[]{new Vector3(0,.15f,18),new Vector3(-44,.15f,18),
        new Vector3(44,.15f,18),new Vector3(-6,.15f,-8),new Vector3(38,.15f,-8)});
      PlayerSpawnYaws.AddRange(new[]{-90f,90f,-90f,180f,180f});
      // Bots on streets/yard/pier approach, in sight lines, not inside
      // houses/containers. First entries are down the main road from spawn.
      EnemySpawns.AddRange(new[]{
        new Vector3(-28,1,18),new Vector3(-46,1,15),new Vector3(30,1,18),
        new Vector3(52,1,21),new Vector3(-6,1,-2),new Vector3(38,1,-16),
        new Vector3(24,1,-28),new Vector3(-34,1,-20),new Vector3(-58,1,18),
        new Vector3(62,1,18),new Vector3(0,1,44),new Vector3(-20,1,44),
        new Vector3(20,1,44),new Vector3(28,1,-46),new Vector3(-48,1,-44),
        new Vector3(58,1,8)});
      SpawnPlaza(); DistrictPylons(); StreetFurniture();
      PickupSpots.AddRange(new[]{new Vector3(0,1,18),new Vector3(-42,7,-34),
        new Vector3(30,1,-34),new Vector3(28,1,-78),new Vector3(-62,1,-62),
        new Vector3(0,5.2f,-14),new Vector3(58,1,26),new Vector3(-20,1,40)});
      ParityWorld.Build(root); // enterable building + subway stations
      BakeNavMesh();
    }
    static void SpawnPlaza(){
      var pad=Box("SpawnPlaza",new Vector3(0,.06f,18),new Vector3(16,.08f,12),
        ProceduralTextures.Flat(new Color(.16f,.42f,.48f)));
      pad.GetComponent<Collider>().enabled=false;
      for(int i=-3;i<=3;i++){ var stripe=Box("Crosswalk",
        new Vector3(i*2f,.11f,18),new Vector3(1f,.03f,8f),white);
        stripe.GetComponent<Collider>().enabled=false; }
    }
    static void DistrictPylons(){
      // Tall coloured landmarks so districts read at a glance / on approach.
      var spots=new[]{new Vector3(-42,0,-18),new Vector3(30,0,-18),
        new Vector3(28,0,-34),new Vector3(-58,0,-48),new Vector3(58,0,14)};
      var cols=new[]{new Color(.95f,.55f,.1f),new Color(.2f,.75f,.35f),
        new Color(.9f,.2f,.2f),new Color(.65f,.4f,.9f),new Color(.15f,.65f,.9f)};
      for(int i=0;i<spots.Length;i++){
        var m=ProceduralTextures.Flat(cols[i],0,.85f);
        Cyl("DistrictPylon",spots[i]+Vector3.up*6f,.35f,12f,m);
        var orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name="DistrictOrb"; orb.transform.SetParent(root,false);
        orb.transform.position=spots[i]+Vector3.up*12.6f;
        orb.transform.localScale=Vector3.one*1.6f;
        orb.GetComponent<Renderer>().sharedMaterial=m;
        Object.Destroy(orb.GetComponent<Collider>()); }
    }
    static void StreetFurniture(){
      for(int i=-6;i<=6;i++){
        if(i==0) continue;
        Lamp(i*11f,12.8f); Lamp(i*11f+5f,23.2f);
        Box("Bench",new Vector3(i*11f,.45f,24.5f),new Vector3(2.2f,.18f,.6f),wood);
        Cyl("Bollard",new Vector3(i*11f+3f,.45f,13.2f),.14f,.9f,metalRust);
        Box("Planter",new Vector3(i*11f-3f,.4f,24.5f),new Vector3(1.6f,.8f,.8f),brickRed);
        var shrub=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shrub.name="Shrub"; shrub.transform.SetParent(root,false);
        shrub.transform.position=new Vector3(i*11f-3f,1.15f,24.5f);
        shrub.transform.localScale=new Vector3(1.5f,.9f,.9f);
        shrub.GetComponent<Renderer>().sharedMaterial=leaf;
        Object.Destroy(shrub.GetComponent<Collider>()); }
    }
    // Town slab x[-75,75] z[-50,70] with rectangular holes at the subway
    // stations (ParityWorld.Holes); built as z-strips, hole bands split in x.
    static void TownGround(){
      float[] zEdges={-50,-26,-10,40,56,70};
      for(int i=0;i<zEdges.Length-1;i++){
        float z0=zEdges[i],z1=zEdges[i+1];
        bool holeBand=(z0==-26||z0==40);
        if(!holeBand){ Box("TownGround",new Vector3(0,-.5f,(z0+z1)/2),
          new Vector3(150,1,z1-z0),concrete); continue; }
        foreach(var seg in new[]{new Vector2(-75,-56),new Vector2(-44,44),
                                 new Vector2(56,75)})
          Box("TownGround",new Vector3((seg.x+seg.y)/2,-.5f,(z0+z1)/2),
            new Vector3(seg.y-seg.x,1,z1-z0),concrete);
      }
    }
    static float Rand(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
    static GameObject Box(string n,Vector3 pos,Vector3 size,Material m,float yaw=0,Transform parent=null){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n;
      g.transform.SetParent(parent?parent:root,false);
      g.transform.position=pos; g.transform.localScale=size;
      g.transform.rotation=Quaternion.Euler(0,yaw,0);
      var r=g.GetComponent<Renderer>(); r.sharedMaterial=m;
      // world-scale UVs so brick courses stay believable on big walls
      r.material.mainTextureScale=new Vector2(Mathf.Max(size.x,size.z)/6f,size.y/6f);
      return g; }
    static GameObject Cyl(string n,Vector3 pos,float r,float h,Material m,Transform parent=null){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name=n;
      g.transform.SetParent(parent?parent:root,false);
      g.transform.position=pos; g.transform.localScale=new Vector3(r*2,h,r*2);
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    static void Road(Vector3 pos,Vector3 size){
      Box("Road",pos,size,asphalt);
      int n=(int)(Mathf.Max(size.x,size.z)/6);
      for(int i=0;i<n;i++){
        Vector3 p=pos; float t=-.5f+(i+.5f)/n;
        if(size.x>size.z) p.x+=t*size.x; else p.z+=t*size.z;
        var dash=Box("Dash",p+Vector3.up*.04f,
          size.x>size.z?new Vector3(2.4f,.02f,.28f):new Vector3(.28f,.02f,2.4f),white);
        dash.GetComponent<Collider>().enabled=false; }
    }
    static void House(float x,float z,float yaw){
      var h=new GameObject("House").transform; h.SetParent(root,false);
      h.position=new Vector3(x,0,z); h.rotation=Quaternion.Euler(0,yaw,0);
      float w=Rand(9,13), d=Rand(8,11), ht=Rand(5.5f,8f);
      var wall=rng.Next(2)==0?brickRed:brickPale;
      Box("Walls",new Vector3(0,ht/2,0),new Vector3(w,ht,d),wall,0,h);
      // pitched roof (two slabs) + chimney
      var roof=rng.Next(2)==0?roofSlate:roofRed;
      var r1=Box("RoofA",new Vector3(0,ht+1.1f,-d/4),new Vector3(w+.7f,.22f,d*.62f),roof,0,h);
      r1.transform.localRotation=Quaternion.Euler(38,0,0);
      var r2=Box("RoofB",new Vector3(0,ht+1.1f,d/4),new Vector3(w+.7f,.22f,d*.62f),roof,0,h);
      r2.transform.localRotation=Quaternion.Euler(-38,0,0);
      Box("Chimney",new Vector3(w*.3f,ht+2.1f,0),new Vector3(.9f,2.2f,.9f),brickRed,0,h);
      // door + windows with frames, some lit
      Box("Door",new Vector3(0,1.15f,d/2+.03f),new Vector3(1.1f,2.3f,.08f),
        ProceduralTextures.Flat(new Color(.14f,.30f,.42f)),0,h);
      for(int f=0;f<2;f++)for(int i=-1;i<=1;i++){
        if(f==0&&i==0) continue;
        var win=Box("Window",new Vector3(i*w*.3f,1.9f+f*2.6f,d/2+.03f),
          new Vector3(1.15f,1.45f,.07f),
          rng.Next(3)==0?ProceduralTextures.Flat(new Color(1f,.78f,.42f),0,.9f):glass,0,h);
        Box("Frame",new Vector3(i*w*.3f,1.9f+f*2.6f,d/2+.015f),
          new Vector3(1.3f,1.6f,.04f),white,0,h); }
    }
    static void Warehouse(float x,float z,float yaw){
      var h=new GameObject("Warehouse").transform; h.SetParent(root,false);
      h.position=new Vector3(x,0,z); h.rotation=Quaternion.Euler(0,yaw,0);
      Box("Walls",new Vector3(0,3.1f,0),new Vector3(20,6.2f,13),metalBlue,0,h);
      var r1=Box("RoofA",new Vector3(0,7.3f,-3.4f),new Vector3(20.8f,.25f,8.4f),metalRust,0,h);
      r1.transform.localRotation=Quaternion.Euler(24,0,0);
      var r2=Box("RoofB",new Vector3(0,7.3f,3.4f),new Vector3(20.8f,.25f,8.4f),metalRust,0,h);
      r2.transform.localRotation=Quaternion.Euler(-24,0,0);
      Box("Shutter",new Vector3(0,2.2f,6.55f),new Vector3(6,4.4f,.15f),
        ProceduralTextures.Metal(new Color(.55f,.58f,.60f)),0,h);
      for(int i=-3;i<=3;i++) Box("Skylight",new Vector3(i*2.6f,5.4f,6.53f),
        new Vector3(1.7f,1.1f,.08f),glass,0,h);
    }
    static void ContainerYard(float cx,float cz){
      var cols=new[]{metalBlue,metalRust,ProceduralTextures.Metal(new Color(.18f,.45f,.28f)),
        ProceduralTextures.Metal(new Color(.62f,.48f,.14f))};
      for(int i=0;i<22;i++){
        float x=cx+Rand(-16,16), z=cz+Rand(-12,12);
        int stack=rng.Next(3);
        for(int s=0;s<=stack;s++)
          Box("Container",new Vector3(x,1.3f+s*2.62f,z),new Vector3(6.1f,2.6f,2.45f),
            cols[rng.Next(cols.Length)],rng.Next(2)==0?0:90);
      }
    }
    static void Crane(float x,float z){
      var c=new GameObject("Crane").transform; c.SetParent(root,false);
      c.position=new Vector3(x,0,z);
      for(int i=0;i<4;i++)
        Box("Leg",new Vector3(i%2==0?-4:4,9,i<2?-4:4),new Vector3(.8f,18,.8f),metalRust,0,c);
      Box("Beam",new Vector3(0,18.4f,0),new Vector3(30,.9f,1.4f),metalRust,0,c);
      Box("Cab",new Vector3(3,17f,1.4f),new Vector3(2.2f,2.2f,2.2f),glass,0,c);
      Box("Cable",new Vector3(-7,12,0),new Vector3(.07f,12,.07f),black,0,c);
      Box("Load",new Vector3(-7,4.6f,0),new Vector3(6.1f,2.6f,2.45f),metalBlue,0,c);
    }
    static void Lighthouse(float x,float z){
      for(int i=0;i<6;i++)
        Cyl("Tower",new Vector3(x,2.2f+i*4.4f,z),3.4f-i*.22f,4.4f,i%2==0?white:
          ProceduralTextures.Flat(new Color(.72f,.16f,.14f)));
      Cyl("Gallery",new Vector3(x,27.2f,z),2.5f,.5f,black);
      Cyl("LampRoom",new Vector3(x,28.6f,z),1.7f,2.4f,
        ProceduralTextures.Flat(new Color(1f,.85f,.45f),0,.95f));
      var roof=Cyl("Cap",new Vector3(x,30.6f,z),.2f,2f,black);
      roof.transform.localScale=new Vector3(4.4f,2f,4.4f);
      var l=new GameObject("Beacon").AddComponent<Light>();
      l.transform.position=new Vector3(x,28.6f,z); l.color=new Color(1f,.85f,.5f);
      l.intensity=2.2f; l.range=60f;
    }
    static void Castle(float x,float z){
      Box("Keep",new Vector3(x,7,z),new Vector3(18,14,14),
        ProceduralTextures.Brick(new Color(.48f,.47f,.46f)));
      foreach(var o in new[]{new Vector3(-9,0,-7),new Vector3(9,0,-7),
                             new Vector3(-9,0,7),new Vector3(9,0,7)}){
        Cyl("Turret",new Vector3(x+o.x,8,z+o.z),3,16,concrete);
        Cyl("TurretCap",new Vector3(x+o.x,17.4f,z+o.z),.3f,3,roofSlate)
          .transform.localScale=new Vector3(7,3,7); }
      for(int i=0;i<9;i++) Box("Battlement",new Vector3(x-8+i*2,14.6f,z+7),
        new Vector3(1.2f,1.2f,.6f),concrete);
    }
    static void CrateStack(float x,float z){
      int n=1+rng.Next(3);
      for(int i=0;i<n;i++) Box("Crate",new Vector3(x+Rand(-.4f,.4f),.65f+i*1.32f,z+Rand(-.4f,.4f)),
        new Vector3(1.3f,1.3f,1.3f),crateMat,Rand(0,40));
    }
    static void Barrier(float x,float z,float yaw){
      Box("Barrier",new Vector3(x,.55f,z),new Vector3(3.2f,1.1f,.55f),concrete,yaw);
      Box("Stripe",new Vector3(x,.95f,z),new Vector3(3.22f,.22f,.57f),
        ProceduralTextures.Flat(new Color(.9f,.55f,.1f)),yaw);
    }
    static void BarrelCluster(float x,float z){
      int n=2+rng.Next(3);
      for(int i=0;i<n;i++){
        var b=Cyl("Barrel",new Vector3(x+Rand(-1,1),.55f,z+Rand(-1,1)),.36f,1.1f,barrelMat);
        b.AddComponent<ExplosiveBarrel>(); }
    }
    static void Car(float x,float z,float yaw){
      var c=new GameObject("Car").transform; c.SetParent(root,false);
      c.position=new Vector3(x,0,z); c.rotation=Quaternion.Euler(0,yaw,0);
      var paint=ProceduralTextures.Flat(new Color(Rand(.15f,.8f),Rand(.15f,.5f),Rand(.2f,.8f)),.7f,.8f);
      Box("Body",new Vector3(0,.55f,0),new Vector3(1.8f,.65f,4.3f),paint,0,c);
      Box("Cabin",new Vector3(0,1.12f,-.2f),new Vector3(1.6f,.6f,2.2f),glass,0,c);
      foreach(var o in new[]{new Vector3(-.82f,.36f,1.45f),new Vector3(.82f,.36f,1.45f),
                             new Vector3(-.82f,.36f,-1.45f),new Vector3(.82f,.36f,-1.45f)}){
        var w=Cyl("Wheel",o,.36f,.24f,black,c);
        w.transform.localRotation=Quaternion.Euler(0,0,90); }
    }
    static void Sandbags(float x,float z,float yaw){
      var m=ProceduralTextures.Flat(new Color(.55f,.50f,.36f));
      for(int r=0;r<3;r++)for(int i=0;i<5-r;i++){
        var b=Box("Sandbag",new Vector3(x,z,0),new Vector3(.85f,.28f,.5f),m,yaw);
        b.transform.position=new Vector3(x, .16f+r*.28f, z)
          +Quaternion.Euler(0,yaw,0)*new Vector3((i-(4-r)/2f)*.88f,0,0); }
    }
    static void Ramp(Vector3 from,Vector3 to,float width){
      Vector3 mid=(from+to)/2; float len=Vector3.Distance(from,to);
      var g=Box("Ramp",mid,new Vector3(width,.35f,len),metalRust);
      g.transform.LookAt(to); g.transform.Rotate(90,0,0);
      // side rails
      for(int s=-1;s<=1;s+=2){
        var rail=Box("Rail",mid+Vector3.up*.55f,new Vector3(.08f,.08f,len),black);
        rail.transform.position+=g.transform.right*s*(width/2);
        rail.transform.rotation=g.transform.rotation; }
    }
    static void Platform(Vector3 pos,Vector3 size){
      Box("Platform",pos,size,metalBlue);
      foreach(var o in new[]{new Vector3(-1,0,-1),new Vector3(1,0,-1),
                             new Vector3(-1,0,1),new Vector3(1,0,1)})
        Box("Leg",new Vector3(pos.x+o.x*(size.x/2-.4f),pos.y/2,pos.z+o.z*(size.z/2-.4f)),
          new Vector3(.4f,pos.y,.4f),black);
    }
    static void Lamp(float x,float z){
      Cyl("LampPost",new Vector3(x,2.6f,z),.09f,5.2f,black);
      var bulb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
      bulb.transform.SetParent(root,false); bulb.transform.position=new Vector3(x,5.35f,z);
      bulb.transform.localScale=Vector3.one*.42f;
      bulb.GetComponent<Renderer>().sharedMaterial=
        ProceduralTextures.Flat(new Color(1f,.82f,.45f),0,.9f);
      Object.Destroy(bulb.GetComponent<Collider>());
      if(QualitySettings.GetQualityLevel()>=2){
        var l=new GameObject("LampLight").AddComponent<Light>();
        l.transform.position=new Vector3(x,5.3f,z); l.color=new Color(1f,.8f,.5f);
        l.intensity=.8f; l.range=13f; }
    }
    static void Tree(float x,float z){
      if(Mathf.Abs(z-18)<8&&Mathf.Abs(x)<72) return;
      Cyl("Trunk",new Vector3(x,1.4f,z),.22f,2.8f,trunk);
      for(int i=0;i<3;i++){
        var s=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.transform.SetParent(root,false);
        s.transform.position=new Vector3(x+Rand(-.7f,.7f),3.6f+i*.9f,z+Rand(-.7f,.7f));
        s.transform.localScale=Vector3.one*Rand(2.2f,3.4f);
        s.GetComponent<Renderer>().sharedMaterial=leaf; }
    }
    static void Fence(Vector3 centre,float length,float yaw){
      var g=Box("Fence",centre+Vector3.up*1.1f,new Vector3(length,2.2f,.18f),
        ProceduralTextures.Metal(new Color(.4f,.42f,.45f)),yaw);
      g.name="Boundary";
    }
    static void BakeNavMesh(){
      var surface=root.gameObject.AddComponent<NavMeshSurface>();
      surface.collectObjects=CollectObjects.All;
      surface.BuildNavMesh();
    }
  }
}
