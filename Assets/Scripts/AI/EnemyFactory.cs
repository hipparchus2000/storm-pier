using UnityEngine;
using UnityEngine.AI;
namespace Stormpier {
  // Procedural soldier: torso+vest, helmet+head, arms/legs on pivots, rifle.
  // Replace with skinned meshes + Animator for Steam; AI contract stays.
  public static class EnemyFactory {
    static Material Mat(Color c){ var m=new Material(Shader.Find("Standard")); m.color=c;
      m.SetFloat("_Metallic",.15f); m.SetFloat("_Glossiness",.35f); return m; }
    static GameObject Part(Transform p,string n,PrimitiveType t,Vector3 pos,Vector3 size,Material m){
      var g=GameObject.CreatePrimitive(t); g.name=n; g.transform.SetParent(p,false);
      g.transform.localPosition=pos; g.transform.localScale=size;
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    public static GameObject Build(EnemyKind kind){
      var root=new GameObject("Enemy_"+kind);
      // Bright hostile colours: bots must read instantly against pier/road.
      Color uniform = kind==EnemyKind.Heavy?new Color(.95f,.55f,.08f):
                      kind==EnemyKind.Marksman?new Color(.95f,.85f,.10f):
                      kind==EnemyKind.Rusher?new Color(1f,.18f,.12f):new Color(.95f,.30f,.10f);
      Material uni=Mat(uniform), vest=Mat(new Color(1f,.12f,.10f)),
          skin=Mat(new Color(.72f,.52f,.38f)), dark=Mat(new Color(.08f,.09f,.10f)),
          accent=Mat(kind==EnemyKind.Heavy?new Color(1f,.65f,.15f):new Color(1f,.45f,.15f));
      accent.EnableKeyword("_EMISSION"); accent.SetColor("_EmissionColor",accent.color*1.6f);
      uni.EnableKeyword("_EMISSION"); uni.SetColor("_EmissionColor",uniform*.45f);
      vest.EnableKeyword("_EMISSION"); vest.SetColor("_EmissionColor",vest.color*.7f);
      float bulk=kind==EnemyKind.Heavy?1.35f:1f;
      var torso=Part(root.transform,"Torso",PrimitiveType.Cube,new Vector3(0,1.12f,0),
        new Vector3(.52f*bulk,.72f,.30f*bulk),uni);
      Part(root.transform,"Vest",PrimitiveType.Cube,new Vector3(0,1.14f,.17f*bulk),
        new Vector3(.46f*bulk,.55f,.07f),vest);
      for(int i=0;i<3;i++) Part(root.transform,"Pouch",PrimitiveType.Cube,
        new Vector3(-.15f+i*.15f,.95f,.23f),new Vector3(.11f,.16f,.05f),vest);
      Part(root.transform,"Belt",PrimitiveType.Cube,new Vector3(0,.74f,0),
        new Vector3(.5f*bulk,.09f,.32f*bulk),dark);
      var head=Part(root.transform,"Head",PrimitiveType.Sphere,new Vector3(0,1.68f,0),
        new Vector3(.30f,.34f,.30f),skin);
      Part(root.transform,"Helmet",PrimitiveType.Sphere,new Vector3(0,1.76f,-.02f),
        new Vector3(.38f,.30f,.38f),uni);
      Part(root.transform,"Visor",PrimitiveType.Cube,new Vector3(0,1.68f,.15f),
        new Vector3(.26f,.07f,.04f),accent);
      var limbs=new Transform[4];
      for(int side=0;side<2;side++){
        float sx=side==0?-.34f*bulk:.34f*bulk;
        var armPivot=new GameObject(side==0?"ArmL":"ArmR").transform;
        armPivot.SetParent(root.transform,false); armPivot.localPosition=new Vector3(sx,1.42f,0);
        Part(armPivot,"UpperArm",PrimitiveType.Capsule,new Vector3(0,-.24f,0),
          new Vector3(.15f,.30f,.15f),uni);
        Part(armPivot,"Hand",PrimitiveType.Sphere,new Vector3(0,-.52f,0),
          new Vector3(.13f,.13f,.13f),skin);
        limbs[side]=armPivot;
        var legPivot=new GameObject(side==0?"LegL":"LegR").transform;
        legPivot.SetParent(root.transform,false);
        legPivot.localPosition=new Vector3(side==0?-.16f:.16f,.78f,0);
        Part(legPivot,"Leg",PrimitiveType.Capsule,new Vector3(0,-.36f,0),
          new Vector3(.19f,.42f,.19f),uni);
        Part(legPivot,"Boot",PrimitiveType.Cube,new Vector3(0,-.74f,.06f),
          new Vector3(.17f,.10f,.30f),dark);
        limbs[2+side]=legPivot;
      }
      // rifle held forward
      var gun=new GameObject("Rifle").transform; gun.SetParent(root.transform,false);
      gun.localPosition=new Vector3(.14f,1.38f,.34f); gun.localRotation=Quaternion.Euler(4f,0,0);
      Part(gun,"Receiver",PrimitiveType.Cube,Vector3.zero,new Vector3(.06f,.10f,.42f),dark);
      Part(gun,"Barrel",PrimitiveType.Cylinder,new Vector3(0,.02f,.42f),
        new Vector3(.035f,.30f,.035f),dark).transform.localRotation=Quaternion.Euler(90,0,0);
      Part(gun,"Mag",PrimitiveType.Cube,new Vector3(0,-.13f,.05f),new Vector3(.045f,.17f,.07f),dark);
      Part(gun,"Stock",PrimitiveType.Cube,new Vector3(0,-.01f,-.30f),new Vector3(.055f,.10f,.22f),uni);
      var tip=new GameObject("GunTip").transform; tip.SetParent(gun,false);
      tip.localPosition=new Vector3(0,.02f,.78f);
      var muzzle=new GameObject("MuzzleLight").AddComponent<Light>();
      muzzle.transform.SetParent(tip,false); muzzle.color=new Color(1f,.65f,.3f);
      muzzle.range=7f; muzzle.intensity=0f;
      // Overhead marker + beam: bots must be findable across the map.
      var marker=Part(root.transform,"BotMarker",PrimitiveType.Cube,
        new Vector3(0,2.65f,0),new Vector3(.55f,.55f,.55f),accent);
      marker.transform.localRotation=Quaternion.Euler(45,45,0);
      Object.Destroy(marker.GetComponent<Collider>());
      var beam=Part(root.transform,"BotBeam",PrimitiveType.Cube,
        new Vector3(0,4.6f,0),new Vector3(.14f,4.4f,.14f),accent);
      Object.Destroy(beam.GetComponent<Collider>());
      root.transform.localScale=Vector3.one*1.18f; // readable at range
      foreach(var r in root.GetComponentsInChildren<Renderer>()){
        r.enabled=true; r.allowOcclusionWhenDynamic=false;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; }
      var cc=root.AddComponent<CapsuleCollider>(); cc.center=new Vector3(0,.95f,0);
      cc.height=1.9f; cc.radius=.38f*bulk;
      var agent=root.AddComponent<NavMeshAgent>(); agent.radius=.42f; agent.height=1.9f;
      agent.acceleration=14f; agent.angularSpeed=420f; agent.stoppingDistance=.6f;
      root.AddComponent<Health>();
      var ai=root.AddComponent<EnemyAI>(); ai.kind=kind; ai.limbs=limbs;
      ai.gunTip=tip; ai.muzzle=muzzle;
      return root;
    }
  }
}
