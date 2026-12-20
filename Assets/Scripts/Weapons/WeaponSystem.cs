using System.Collections;
using UnityEngine;
namespace Stormpier {
  public class WeaponSystem : MonoBehaviour {
    public static bool TouchFire; // Android FIRE button (secondary)
    public PlayerController player; public Transform viewRoot; public Transform muzzle;
    public Light muzzleLight; public ParticleSystem muzzleFlash;
    WeaponDefinition[] defs; int[] ammo, reserve; int cur; float cool, reloadT, swayX, swayY, kick;
    GameObject[] viewModels; Vector3 basePos;
    public string CurrentName{get{EnsureInit();return inited?defs[cur].displayName:"Carbine";}}
    public int Ammo{get{EnsureInit();return inited?ammo[cur]:0;}}
    public int Reserve{get{EnsureInit();return inited?reserve[cur]:0;}}
    public bool Reloading=>reloadT>0;
    bool inited;
    // Bootstrap assigns player/viewRoot AFTER AddComponent (Awake already
    // ran) — init lazily once refs exist, never dereference null viewRoot.
    void Awake(){ EnsureInit(); }
    public void EnsureInit(){
      if(inited||viewRoot==null) return; inited=true;
      if(player==null) player=GetComponent<PlayerController>();
      defs=WeaponDefinition.Defaults();
      ammo=new int[defs.Length]; reserve=new[]{180,36,40,252};
      for(int i=0;i<defs.Length;i++) ammo[i]=defs[i].magSize;
      viewModels=new GameObject[defs.Length];
      for(int i=0;i<defs.Length;i++){ viewModels[i]=ViewModelBuilder.Build(i); 
        viewModels[i].transform.SetParent(viewRoot,false); viewModels[i].SetActive(i==0); }
      basePos=viewRoot.localPosition;
    }
    void Update(){
      EnsureInit(); if(!inited||player==null||viewRoot==null) return;
      if(GameManager.Instance==null||!GameManager.Instance.Playing||
         VehicleManager.Occupied||SubwaySystem.Riding) return;
      cool-=Time.deltaTime;
      // 1-4 select weapons, except on a subway platform where 1/2/3 pick
      // the destination station (WebGL parity)
      if(!SubwaySystem.OnPlatform)
        for(int i=0;i<defs.Length;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)) Switch(i);
      if(Input.GetKeyDown(KeyCode.R)) StartReload();
      if(Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
      bool trigger=(defs[cur].automatic?Input.GetMouseButton(0):
        Input.GetMouseButtonDown(0))||TouchFire;
      if(trigger&&cool<=0&&reloadT<=0) Fire();
      if(reloadT>0){ reloadT-=Time.deltaTime;
        viewRoot.localRotation=Quaternion.Euler(Mathf.Sin((1-reloadT/defs[cur].reloadTime)*Mathf.PI)*-38f,0,0);
        if(reloadT<=0){ int need=defs[cur].magSize-ammo[cur], take=Mathf.Min(need,reserve[cur]);
          ammo[cur]+=take; reserve[cur]-=take; viewRoot.localRotation=Quaternion.identity; HUD.Refresh(); } }
      // sway, bob, ADS centring, recoil recovery
      swayX=Mathf.Lerp(swayX,Mathf.Clamp(-Input.GetAxis("Mouse X")*.012f,-.05f,.05f),Time.deltaTime*8f);
      swayY=Mathf.Lerp(swayY,Mathf.Clamp(Input.GetAxis("Mouse Y")*.010f,-.04f,.04f),Time.deltaTime*8f);
      kick=Mathf.Lerp(kick,0,Time.deltaTime*10f);
      Vector3 adsPos=new Vector3(0,-.148f,-.42f);
      Vector3 hip=basePos+new Vector3(swayX,swayY+Mathf.Sin(Time.time*2f)*.002f,kick);
      viewRoot.localPosition=Vector3.Lerp(hip,adsPos,player.Ads?1f:0f);
      if(muzzleLight) muzzleLight.intensity=Mathf.Lerp(muzzleLight.intensity,0,Time.deltaTime*40f);
    }
    void Switch(int i){ EnsureInit(); if(!inited||i==cur||reloadT>0) return; viewModels[cur].SetActive(false);
      cur=i; viewModels[cur].SetActive(true); cool=.28f; SynthAudio.Click(); HUD.Refresh(); }
    void StartReload(){ if(reloadT>0||ammo[cur]>=defs[cur].magSize||reserve[cur]<=0) return;
      reloadT=defs[cur].reloadTime; SynthAudio.Reload(); HUD.Refresh(); }
    void Fire(){
      var w=defs[cur];
      if(ammo[cur]<=0){ SynthAudio.Click(); StartReload(); cool=.3f; return; }
      ammo[cur]--; cool=w.fireRate; kick=.055f*w.recoil*10f*.1f;
      if(muzzleFlash) muzzleFlash.Play();
      if(muzzleLight) muzzleLight.intensity=3.2f;
      SynthAudio.Shot(cur);
      CameraShake.Add(w.pellets>1?.35f:.12f);
      float spread=player.Ads?w.spreadAds:w.spreadHip*(player.Speed01>.7f?1.7f:1f);
      bool hit=false, kill=false;
      for(int p=0;p<w.pellets;p++){
        Vector3 dir=player.LookDir+player.cam.transform.right*Random.Range(-spread,spread)
                   +player.cam.transform.up*Random.Range(-spread,spread);
        dir.Normalize();
        Vector3 end=player.Eye+dir*w.range;
        if(Physics.Raycast(player.Eye,dir,out RaycastHit h,w.range,~0,QueryTriggerInteraction.Ignore)){
          end=h.point;
          var hp=h.collider.GetComponentInParent<Health>();
          bool head=h.collider.name.Contains("Head");
          if(hp!=null&&hp.gameObject!=player.gameObject){
            float dmg=w.damage*(head?w.headshotMult:1f)*Falloff(h.distance);
            bool wasDead=hp.Dead; hp.TakeDamage(dmg,"You"); hit=true; kill=!wasDead&&hp.Dead;
          } else {
            ImpactFX.Spawn(h.point,h.normal,h.collider.sharedMaterial);
            var barrel=h.collider.GetComponentInParent<ExplosiveBarrel>();
            if(barrel) barrel.Detonate("You");
          }
        }
        TracerFX.Spawn(muzzle?muzzle.position:player.Eye,end,w.tracer);
      }
      if(hit) HUD.Hitmarker(kill);
      if(ammo[cur]==0) StartReload();
      HUD.Refresh();
    }
    static float Falloff(float d)=> d<25f?1f:Mathf.Clamp(1f-(d-25f)/160f,.35f,1f);
    void ThrowGrenade(){
      var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
      go.transform.position=player.Eye+player.LookDir*.6f; go.transform.localScale=Vector3.one*.16f;
      var rb=go.AddComponent<Rigidbody>(); rb.velocity=player.LookDir*17f+Vector3.up*4.5f;
      go.AddComponent<Grenade>().owner="You"; SynthAudio.Click();
    }
    public void AddAmmo(int n){ EnsureInit(); if(!inited) return; for(int i=0;i<reserve.Length;i++) reserve[i]+=n; HUD.Refresh(); }
  }
  public class Grenade : MonoBehaviour {
    public string owner=""; float t=2.2f;
    void Update(){ t-=Time.deltaTime; if(t<=0){ Explosion.At(transform.position,7f,95f,owner); Destroy(gameObject);} }
  }
  public static class Explosion {
    // Tank cannon: deliberately bigger than a grenade (7 m / 95 dmg).
    public static void BigAt(Vector3 pos,string owner){
      ImpactFX.Explosion(pos,1.9f); SynthAudio.Cannon();
      At(pos,13f,190f,owner,true); }
    public static void At(Vector3 pos,float radius,float dmg,string owner,
        bool fxDone=false){
      if(!fxDone){ ImpactFX.Explosion(pos); SynthAudio.Boom(); }
      foreach(var c in Physics.OverlapSphere(pos,radius)){
        var hp=c.GetComponentInParent<Health>(); if(hp==null) continue;
        float d=Vector3.Distance(pos,c.transform.position);
        hp.TakeDamage(dmg*Mathf.Clamp01(1f-d/radius)+8f,owner);
        var rb=c.GetComponentInParent<Rigidbody>();
        if(rb) rb.AddExplosionForce(650f,pos,radius);
      }
      CameraShake.Add(.5f);
    }
  }
  public class ExplosiveBarrel : MonoBehaviour {
    bool gone; public void Detonate(string owner){ if(gone) return; gone=true;
      Explosion.At(transform.position+Vector3.up*.6f,8f,110f,owner); Destroy(gameObject); }
  }
}
