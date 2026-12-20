using UnityEngine;
using UnityEngine.AI;
namespace Stormpier {
  public enum EnemyKind { Rifleman, Rusher, Heavy, Marksman }
  [RequireComponent(typeof(NavMeshAgent),typeof(Health))]
  public class EnemyAI : MonoBehaviour {
    public EnemyKind kind=EnemyKind.Rifleman;
    public string displayName="Rifleman";
    public Transform[] limbs;       // L/R arm, L/R leg pivots for procedural gait
    public Transform gunTip; public Light muzzle;
    NavMeshAgent agent; Health health; Transform player; Health playerHealth;
    float fireT, strafeT, strafeDir=1, gait, burstLeft, burstPause;
    float sightRange=65f, preferred=16f, damage=8f, accuracy=.16f;
    bool alerted; TextMesh plate; Transform hpBar;
    public void Alert(){ alerted=true; }
    void Awake(){
      agent=GetComponent<NavMeshAgent>(); health=GetComponent<Health>();
      switch(kind){
        case EnemyKind.Rusher:   health.max=75;  agent.speed=5.6f; preferred=3f;  damage=13; displayName="Rusher"; break;
        case EnemyKind.Heavy:    health.max=320; agent.speed=2.6f; preferred=11f; damage=11; displayName="Heavy"; break;
        case EnemyKind.Marksman: health.max=90;  agent.speed=3.4f; preferred=34f; damage=22; accuracy=.035f; displayName="Marksman"; break;
        default:                 health.max=110; agent.speed=3.9f; preferred=17f; damage=8; break;
      }
      health.ResetHealth();
      health.Died+=(h,attacker)=>{ GameManager.Instance?.OnEnemyKilled(this,attacker); Die(); };
      var p=GameObject.FindGameObjectWithTag("Player");
      if(p){ player=p.transform; playerHealth=p.GetComponent<Health>(); }
      fireT=Random.Range(.6f,1.8f);
      BuildNameplate();
    }
    // Billboard nameplate + health bar: visible even when body blends in.
    void BuildNameplate(){
      var go=new GameObject("Nameplate"); go.transform.SetParent(transform,false);
      go.transform.localPosition=new Vector3(0,3.25f,0);
      plate=go.AddComponent<TextMesh>(); plate.text=displayName.ToUpper();
      plate.fontSize=64; plate.characterSize=.055f; plate.anchor=TextAnchor.MiddleCenter;
      plate.alignment=TextAlignment.Center; plate.color=new Color(1f,.25f,.18f);
      var bg=GameObject.CreatePrimitive(PrimitiveType.Quad);
      bg.name="HpBg"; bg.transform.SetParent(go.transform,false);
      bg.transform.localPosition=new Vector3(0,-.42f,.01f);
      bg.transform.localScale=new Vector3(1.15f,.16f,1f);
      bg.GetComponent<Renderer>().material=new Material(Shader.Find("Sprites/Default")){color=new Color(0,0,0,.75f)};
      Object.Destroy(bg.GetComponent<Collider>());
      var fg=GameObject.CreatePrimitive(PrimitiveType.Quad);
      fg.name="HpBar"; fg.transform.SetParent(go.transform,false);
      fg.transform.localPosition=new Vector3(0,-.42f,0);
      fg.transform.localScale=new Vector3(1.1f,.11f,1f);
      fg.GetComponent<Renderer>().material=new Material(Shader.Find("Sprites/Default")){color=new Color(1f,.2f,.15f)};
      Object.Destroy(fg.GetComponent<Collider>()); hpBar=fg.transform;
    }
    void LateUpdate(){
      if(plate==null) return;
      var cam=Camera.main; if(cam) plate.transform.rotation=
        Quaternion.LookRotation(plate.transform.position-cam.transform.position);
      float f=health?Mathf.Clamp01(health.Current/health.max):1f;
      if(hpBar){ hpBar.localScale=new Vector3(1.1f*f,.11f,1f);
        hpBar.localPosition=new Vector3(-.55f*(1f-f),-.42f,0); }
    }
    void Update(){
      if(player==null||health.Dead||GameManager.Instance==null||!GameManager.Instance.Playing) return;
      Vector3 to=player.position-transform.position; float dist=to.magnitude;
      bool heli=VehicleManager.InHelicopter;
      bool sees=dist<(heli?110f:sightRange)&&LineOfSight();
      if(sees) alerted=true;
      if(!alerted){ Patrol(); Animate(0); return; }
      // positioning: close to preferred range, strafe, keep cover distance
      strafeT-=Time.deltaTime; if(strafeT<0){ strafeDir*=-1; strafeT=Random.Range(1.2f,3f); }
      Vector3 dest=transform.position;
      if(heli){ dest=player.position; dest.y=transform.position.y; }
      else if(dist>preferred+2||!sees) dest=player.position;
      else if(dist<preferred-3) dest=transform.position-to.normalized*6f;
      dest+=Vector3.Cross(Vector3.up,to.normalized)*strafeDir*3.5f;
      if(agent.isOnNavMesh) agent.SetDestination(dest);
      Vector3 flat=to; flat.y=0;
      if(flat.sqrMagnitude>.01f)
        transform.rotation=Quaternion.Slerp(transform.rotation,
          Quaternion.LookRotation(flat),Time.deltaTime*7f);
      Animate(agent.velocity.magnitude);
      // burst fire with lead + inaccuracy that tightens when player is still
      fireT-=Time.deltaTime;
      if(sees&&dist<(heli?95f:55f)&&fireT<=0){
        if(burstLeft<=0){ burstLeft=kind==EnemyKind.Marksman?1:Random.Range(3,7); burstPause=Random.Range(.7f,1.6f); }
        Shoot(dist); burstLeft--;
        fireT=burstLeft>0?(kind==EnemyKind.Marksman?1.4f:.13f):burstPause;
      }
      if(muzzle) muzzle.intensity=Mathf.Lerp(muzzle.intensity,0,Time.deltaTime*30f);
    }
    bool LineOfSight(){
      Vector3 a=transform.position+Vector3.up*1.55f;
      Vector3 b=player.position+Vector3.up*1.4f;
      return !Physics.Linecast(a,b,~0,QueryTriggerInteraction.Ignore)
             || Physics.Linecast(a,b,out RaycastHit h,~0,QueryTriggerInteraction.Ignore)
                && h.transform.IsChildOf(player);
    }
    void Patrol(){
      if(agent.isOnNavMesh&&(!agent.hasPath||agent.remainingDistance<1.5f)){
        Vector3 c=transform.position+Random.insideUnitSphere*22f; c.y=transform.position.y;
        if(NavMesh.SamplePosition(c,out NavMeshHit hit,24f,NavMesh.AllAreas))
          agent.SetDestination(hit.position);
      }
    }
    void Shoot(float dist){
      if(muzzle) muzzle.intensity=2.6f;
      SynthAudio.Shot(0);
      Vector3 from=gunTip?gunTip.position:transform.position+Vector3.up*1.45f;
      Vector3 target=player.position+Vector3.up*1.35f;
      var pc=player.GetComponent<CharacterController>();
      if(pc) target+=pc.velocity*Mathf.Clamp(dist/60f,0,.45f)*.55f;   // lead
      float err=accuracy*(player.GetComponent<PlayerController>()?.Speed01>.7f?1.8f:1f);
      target+=Random.insideUnitSphere*err*dist*.14f;
      Vector3 dir=(target-from).normalized; Vector3 end=from+dir*90f;
      if(Physics.Raycast(from,dir,out RaycastHit h,90f,~0,QueryTriggerInteraction.Ignore)){
        end=h.point;
        var hp=h.collider.GetComponentInParent<Health>();
        if(hp!=null&&hp==playerHealth){
          if(VehicleManager.Occupied) VehicleManager.DamageCurrent(damage*.7f,displayName);
          else { hp.TakeDamage(damage,displayName); HUD.DamageFrom(transform.position); } }
        else ImpactFX.Spawn(h.point,h.normal,h.collider.sharedMaterial);
      }
      TracerFX.Spawn(from,end,new Color(1f,.45f,.3f));
    }
    void Animate(float speed){
      gait+=Time.deltaTime*(2f+speed*1.7f);
      float swing=Mathf.Sin(gait)*Mathf.Clamp(speed*.16f,0,.75f);
      if(limbs!=null&&limbs.Length>=4){
        limbs[2].localRotation=Quaternion.Euler(swing*57f,0,0);
        limbs[3].localRotation=Quaternion.Euler(-swing*57f,0,0);
        // arms hold the rifle up; slight counter-sway
        limbs[0].localRotation=Quaternion.Euler(-62f+swing*8f,0,-8f);
        limbs[1].localRotation=Quaternion.Euler(-78f-swing*8f,0,10f);
      }
    }
    void Die(){
      SynthAudio.DeathCry(); // loud enemy death cry (WebGL parity)
      if(agent.isOnNavMesh) agent.isStopped=true;
      agent.enabled=false;
      foreach(var c in GetComponentsInChildren<Collider>()) c.enabled=false;
      // fall over, sink after a while (ragdoll placeholder; swap for Animator ragdoll)
      StartCoroutine(Fall());
    }
    System.Collections.IEnumerator Fall(){
      Quaternion from=transform.rotation, to=Quaternion.Euler(-88f,transform.eulerAngles.y,0);
      for(float t=0;t<1;t+=Time.deltaTime*2.4f){
        transform.rotation=Quaternion.Slerp(from,to,t);
        transform.position+=Vector3.down*Time.deltaTime*.25f; yield return null; }
      yield return new WaitForSeconds(6f);
      for(float t=0;t<1;t+=Time.deltaTime*.5f){ transform.position+=Vector3.down*Time.deltaTime*.4f; yield return null; }
      Destroy(gameObject);
    }
  }
}
