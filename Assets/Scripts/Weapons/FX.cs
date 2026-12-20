using UnityEngine;
namespace Stormpier {
  public static class TracerFX {
    static Material mat;
    public static void Spawn(Vector3 a,Vector3 b,Color col){
      if(mat==null){ mat=new Material(Shader.Find("Sprites/Default")); }
      var go=new GameObject("Tracer"); var lr=go.AddComponent<LineRenderer>();
      lr.material=mat; lr.startColor=lr.endColor=new Color(col.r,col.g,col.b,.9f);
      lr.startWidth=.035f; lr.endWidth=.008f; lr.positionCount=2;
      lr.SetPosition(0,a); lr.SetPosition(1,b);
      Object.Destroy(go,.07f);
    }
  }
  public static class ImpactFX {
    public static void Spawn(Vector3 pos,Vector3 normal,PhysicMaterial pm){
      Burst(pos,normal,new Color(.85f,.8f,.7f),10,2.6f,.35f,.035f);
      if(QualitySettings.GetQualityLevel()>0) Decal(pos,normal);
    }
    public static void Explosion(Vector3 pos,float scale=1f){
      Burst(pos,Vector3.up,new Color(1f,.55f,.15f),
        Mathf.RoundToInt(70*scale),8f*scale,.9f,.16f*scale);
      Burst(pos,Vector3.up,new Color(.25f,.25f,.25f),
        Mathf.RoundToInt(36*scale),4f*scale,1.8f,.30f*scale);
      var l=new GameObject("BoomLight").AddComponent<Light>();
      l.transform.position=pos; l.color=new Color(1f,.6f,.25f);
      l.intensity=6f*scale; l.range=18f*scale;
      Object.Destroy(l.gameObject,.28f);
    }
    static void Burst(Vector3 pos,Vector3 dir,Color col,int n,float speed,float life,float size){
      int scaled=Mathf.Max(3,Mathf.RoundToInt(n*Quality.ParticleScale));
      var go=new GameObject("FX"); go.transform.position=pos;
      go.transform.rotation=Quaternion.LookRotation(dir==Vector3.zero?Vector3.up:dir);
      var ps=go.AddComponent<ParticleSystem>();
      ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
      var main=ps.main; main.duration=.12f; main.loop=false; main.startLifetime=life;
      main.startSpeed=speed; main.startSize=size; main.startColor=col;
      main.gravityModifier=.7f; main.simulationSpace=ParticleSystemSimulationSpace.World;
      var em=ps.emission; em.rateOverTime=0;
      em.SetBursts(new[]{new ParticleSystem.Burst(0,(short)scaled)});
      var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=38f;
      var rend=ps.GetComponent<ParticleSystemRenderer>();
      rend.material=new Material(Shader.Find("Sprites/Default"));
      ps.Play(); Object.Destroy(go,life+1f);
    }
    static void Decal(Vector3 pos,Vector3 normal){
      var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
      Object.Destroy(q.GetComponent<Collider>());
      q.transform.position=pos+normal*.012f;
      q.transform.rotation=Quaternion.LookRotation(-normal);
      q.transform.localScale=Vector3.one*Random.Range(.09f,.16f);
      var m=new Material(Shader.Find("Sprites/Default"));
      m.color=new Color(0,0,0,.55f); q.GetComponent<Renderer>().material=m;
      Object.Destroy(q,14f);
    }
  }
  public static class CameraShake {
    static float amount;
    public static void Add(float n){ amount=Mathf.Min(1f,amount+n); }
    public static Vector3 Offset(float t){
      amount=Mathf.Lerp(amount,0,Time.deltaTime*7f);
      return new Vector3(Mathf.PerlinNoise(t*31f,0)-.5f,
                         Mathf.PerlinNoise(0,t*29f)-.5f,0)*amount*.06f;
    }
  }
  public static class Quality {
    public static float ParticleScale =>
      new[]{.35f,.65f,1f,1.5f}[Mathf.Clamp(QualitySettings.GetQualityLevel(),0,3)];
  }
}
