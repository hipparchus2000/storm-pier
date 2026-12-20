using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Stormpier {
  // Code-built uGUI HUD: health/armour, ammo, compass, minimap blips,
  // killfeed, hitmarker, damage direction, banners, crosshair spread.
  public class HUD : MonoBehaviour {
    static HUD I;
    Text hpText, ammoText, weaponText, scoreText, bannerText, subText, compassText, feedText;
    Text pipsText, promptText, vehicleText;
    Image hpFill, hitmarker, vignette, dmgDir;
    readonly System.Collections.Generic.List<Image> vehicleFrame=
      new System.Collections.Generic.List<Image>();
    RectTransform minimap; readonly List<Image> blips=new List<Image>(); Image playerBlip; readonly List<Image> vehicleBlips=new List<Image>();
    float bannerT, hitT, dmgT;
    readonly Queue<string> feed=new Queue<string>();
    public static void Refresh(){ if(I) I.RefreshNow(); }
    public static void SetPrompt(string s){ if(I) I.promptText.text=s; }
    // Vehicle readout; heli=true also shows the occupied-view HUD frame/ring.
    public static void VehicleHud(string s,bool heli){ if(I){
      I.vehicleText.text=s;
      foreach(var im in I.vehicleFrame) im.enabled=heli; } }
    public static void Banner(string m,string s=""){ if(I){ I.bannerText.text=m; I.subText.text=s; I.bannerT=2.6f; } }
    public static void Hitmarker(bool kill){ if(I){ I.hitT=.16f;
      I.hitmarker.color=kill?new Color(1f,.3f,.25f):Color.white; } }
    public static void KillFeed(string s){ if(I){ I.feed.Enqueue(s);
      while(I.feed.Count>5) I.feed.Dequeue();
      I.feedText.text=string.Join("\n",I.feed); } }
    public static void DamageFrom(Vector3 worldPos){ if(I){ I.dmgT=.8f;
      var gm=GameManager.Instance; if(gm==null) return;
      Vector3 to=worldPos-gm.player.transform.position;
      float ang=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg-gm.player.transform.eulerAngles.y;
      I.dmgDir.rectTransform.localRotation=Quaternion.Euler(0,0,-ang); } }
    void Awake(){ I=this; Build(); }
    Text MakeText(Transform p,string s,int size,Vector2 anchor,Vector2 pos,TextAnchor align=TextAnchor.MiddleLeft){
      var go=new GameObject("Text"); go.transform.SetParent(p,false);
      var t=go.AddComponent<Text>(); t.text=s; t.fontSize=size; t.alignment=align;
      t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      t.color=Color.white; var sh=go.AddComponent<Shadow>();
      sh.effectColor=new Color(0,0,0,.85f); sh.effectDistance=new Vector2(2,-2);
      var rt=t.rectTransform; rt.anchorMin=rt.anchorMax=anchor;
      rt.pivot=new Vector2(anchor.x,anchor.y>=1f?1f:.5f); rt.anchoredPosition=pos;
      rt.sizeDelta=new Vector2(560,64); return t; }
    Image MakeImage(Transform p,Color c,Vector2 anchor,Vector2 pos,Vector2 size,Vector2? pivot=null){
      var go=new GameObject("Img"); go.transform.SetParent(p,false);
      var im=go.AddComponent<Image>(); im.color=c;
      var rt=im.rectTransform; rt.anchorMin=rt.anchorMax=anchor;
      if(pivot.HasValue) rt.pivot=pivot.Value;
      rt.anchoredPosition=pos; rt.sizeDelta=size; return im; }
    void Build(){
      var canvas=new GameObject("HUDCanvas").AddComponent<Canvas>();
      canvas.renderMode=RenderMode.ScreenSpaceOverlay;
      canvas.gameObject.AddComponent<CanvasScaler>().uiScaleMode=
        CanvasScaler.ScaleMode.ScaleWithScreenSize;
      canvas.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1920,1080);
      canvas.gameObject.AddComponent<GraphicRaycaster>(); // touch buttons
      var root=canvas.transform;
      // crosshair
      MakeImage(root,new Color(1,1,1,.9f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(3,20));
      MakeImage(root,new Color(1,1,1,.9f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(20,3));
      hitmarker=MakeImage(root,Color.white,new Vector2(.5f,.5f),Vector2.zero,new Vector2(26,26));
      hitmarker.rectTransform.localRotation=Quaternion.Euler(0,0,45);
      hitmarker.color=new Color(1,1,1,0);
      vignette=MakeImage(root,new Color(.7f,0,0,0),new Vector2(.5f,.5f),Vector2.zero,new Vector2(4000,2400));
      dmgDir=MakeImage(root,new Color(1f,.25f,.2f,0),new Vector2(.5f,.5f),new Vector2(0,150),new Vector2(120,26));
      hpText=MakeText(root,"100",54,new Vector2(0,0),new Vector2(48,92));
      MakeImage(root,new Color(0,0,0,.55f),new Vector2(0,0),new Vector2(48,42),new Vector2(280,16),new Vector2(0,.5f));
      hpFill=MakeImage(root,new Color(.25f,.9f,.4f),new Vector2(0,0),new Vector2(48,42),new Vector2(280,16),new Vector2(0,.5f));
      weaponText=MakeText(root,"Carbine",26,new Vector2(1,0),new Vector2(-48,118),TextAnchor.MiddleRight);
      ammoText=MakeText(root,"32 / 180",52,new Vector2(1,0),new Vector2(-48,70),TextAnchor.MiddleRight);
      scoreText=MakeText(root,"",26,new Vector2(.5f,1),new Vector2(0,-44),TextAnchor.MiddleCenter);
      compassText=MakeText(root,"N",24,new Vector2(.5f,1),new Vector2(0,-86),TextAnchor.MiddleCenter);
      bannerText=MakeText(root,"",58,new Vector2(.5f,.72f),Vector2.zero,TextAnchor.MiddleCenter);
      bannerText.color=new Color(1f,.78f,.3f);
      subText=MakeText(root,"",28,new Vector2(.5f,.72f),new Vector2(0,-58),TextAnchor.MiddleCenter);
      feedText=MakeText(root,"",22,new Vector2(1,1),new Vector2(-48,-48),TextAnchor.UpperRight);
      // respawn pips (three respawns before game over), context prompt,
      // vehicle readout + heli frame
      pipsText=MakeText(root,"",34,new Vector2(0,0),new Vector2(48,140));
      pipsText.color=new Color(1f,.78f,.3f);
      promptText=MakeText(root,"",27,new Vector2(.5f,.30f),Vector2.zero,TextAnchor.MiddleCenter);
      vehicleText=MakeText(root,"",28,new Vector2(.5f,0),new Vector2(0,54),TextAnchor.MiddleCenter);
      vehicleText.color=new Color(.55f,.95f,.75f);
      var fc=new Color(.55f,.95f,.75f,.55f);
      vehicleFrame.Add(MakeImage(root,fc,new Vector2(.5f,.5f),new Vector2(0,330),new Vector2(900,4)));
      vehicleFrame.Add(MakeImage(root,fc,new Vector2(.5f,.5f),new Vector2(0,-330),new Vector2(900,4)));
      vehicleFrame.Add(MakeImage(root,fc,new Vector2(.5f,.5f),new Vector2(-450,0),new Vector2(4,664)));
      vehicleFrame.Add(MakeImage(root,fc,new Vector2(.5f,.5f),new Vector2(450,0),new Vector2(4,664)));
      foreach(var im in vehicleFrame) im.enabled=false;
      if(Input.touchSupported) BuildTouchButtons(root);
      // minimap: absolute north-up map with readable features, not empty box.
      // world x[-85,85] z[-95,75] -> 224px at 1.2px/m, centre (140,-140)
      var frame=MakeImage(root,new Color(.10f,.16f,.12f,.88f),new Vector2(0,1),
        new Vector2(140,-140),new Vector2(224,224));
      minimap=frame.rectTransform;
      System.Action<float,float,float,float,Color> feat=(x,z,w,d,c)=>
        MakeImage(root,c,new Vector2(0,1),new Vector2(140+x*1.2f,-140+z*1.2f),
          new Vector2(w*1.2f,d*1.2f));
      feat(0,-105,170,45,new Color(.12f,.35f,.55f,.95f));      // sea
      feat(28,-58,16,52,new Color(.55f,.38f,.2f,.95f));        // pier
      feat(0,18,150,9,new Color(.25f,.25f,.28f,.95f));         // main road
      feat(-6,-8,9,80,new Color(.25f,.25f,.28f,.95f));
      feat(38,-20,9,60,new Color(.25f,.25f,.28f,.95f));
      feat(0,34,130,14,new Color(.62f,.42f,.3f,.9f));          // house rows
      feat(0,2,130,14,new Color(.62f,.42f,.3f,.9f));
      feat(-28,-36,48,16,new Color(.2f,.4f,.65f,.9f));         // warehouses
      feat(30,-34,36,26,new Color(.75f,.5f,.15f,.9f));         // containers
      feat(-62,-68,24,20,new Color(.55f,.55f,.58f,.95f));      // castle
      feat(0,18,16,12,new Color(.16f,.42f,.48f,.95f));         // spawn plaza
      var nLab=MakeText(root,"N",22,new Vector2(0,1),new Vector2(140,-18),TextAnchor.MiddleCenter);
      nLab.rectTransform.sizeDelta=new Vector2(40,30);
      var pLab=MakeText(root,"PIER",18,new Vector2(0,1),new Vector2(174,-226),TextAnchor.MiddleCenter);
      pLab.rectTransform.sizeDelta=new Vector2(70,26);
      for(int i=0;i<24;i++){
        var b=MakeImage(root,new Color(1f,.22f,.15f),new Vector2(0,1),
          new Vector2(140,-140),new Vector2(18,18));
        blips.Add(b); }
      for(int i=0;i<3;i++) vehicleBlips.Add(MakeImage(root,
        new Color(.2f,.9f,1f),new Vector2(0,1),new Vector2(140,-140),new Vector2(12,12)));
      playerBlip=MakeImage(root,Color.white,new Vector2(0,1),
        new Vector2(140,-140),new Vector2(15,15));
    }
    // Android-ready touch buttons (secondary; PC mouse/keyboard primary).
    void BuildTouchButtons(Transform root){
      MakeTouchButton(root,"FIRE",new Vector2(1,0),new Vector2(-130,210),
        ()=>WeaponSystem.TouchFire=true,()=>WeaponSystem.TouchFire=false);
      MakeTouchButton(root,"JUMP",new Vector2(1,0),new Vector2(-290,150),
        ()=>PlayerController.TouchJumpQueued=true,null);
      MakeTouchButton(root,"USE",new Vector2(1,0),new Vector2(-130,360),
        ()=>VehicleManager.TouchUseQueued=true,null);
    }
    void MakeTouchButton(Transform root,string label,Vector2 anchor,Vector2 pos,
        UnityEngine.Events.UnityAction down,UnityEngine.Events.UnityAction up){
      var go=new GameObject("Touch_"+label); go.transform.SetParent(root,false);
      var im=go.AddComponent<Image>(); im.color=new Color(1,1,1,.18f);
      var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor;
      rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(140,110);
      var t=MakeText(go.transform,label,26,Vector2.zero,Vector2.zero,TextAnchor.MiddleCenter);
      t.rectTransform.sizeDelta=new Vector2(140,110);
      var trig=go.AddComponent<UnityEngine.EventSystems.EventTrigger>();
      AddTrigger(trig,UnityEngine.EventSystems.EventTriggerType.PointerDown,down);
      if(up!=null) AddTrigger(trig,UnityEngine.EventSystems.EventTriggerType.PointerUp,up);
    }
    static void AddTrigger(UnityEngine.EventSystems.EventTrigger trig,
        UnityEngine.EventSystems.EventTriggerType type,
        UnityEngine.Events.UnityAction fn){
      var e=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=type};
      e.callback.AddListener(_=>fn()); trig.triggers.Add(e); }
    void RefreshNow(){
      var gm=GameManager.Instance; if(gm==null||gm.playerHealth==null) return;
      hpText.text=Mathf.CeilToInt(gm.playerHealth.Current)+
        (gm.playerHealth.armour>0?"  🛡"+Mathf.CeilToInt(gm.playerHealth.armour):"");
      hpFill.rectTransform.sizeDelta=new Vector2(280*Mathf.Clamp01(gm.playerHealth.Current/100f),16);
      hpFill.color=gm.playerHealth.Current<30?new Color(.95f,.25f,.25f):new Color(.25f,.9f,.4f);
      weaponText.text=gm.weapons.CurrentName+(gm.weapons.Reloading?" — RELOADING":"");
      ammoText.text=gm.weapons.Ammo+" / "+gm.weapons.Reserve;
      pipsText.text=gm.RespawnsLeft<0?"Respawns ∞":
        "Respawns "+new string('●',gm.RespawnsLeft)+
        new string('○',3-gm.RespawnsLeft);
      scoreText.text=gm.Mode==GameMode.Waves?$"Wave {gm.Wave}   Score {gm.Score}   Hostiles {gm.Alive.Count}":
        gm.Mode==GameMode.Deathmatch?$"Frags {gm.Kills}/25   Deaths {gm.Deaths}   {(int)gm.TimeLeft/60}:{(int)gm.TimeLeft%60:00}":
        $"Free Roam   Score {gm.Score}";
    }
    void Update(){
      var gm=GameManager.Instance; if(gm==null||gm.player==null) return;
      bannerT-=Time.deltaTime; if(bannerT<0){ bannerText.text=""; subText.text=""; }
      hitT-=Time.deltaTime; var hc=hitmarker.color; hc.a=Mathf.Max(0,hitT*6f); hitmarker.color=hc;
      dmgT-=Time.deltaTime; var dc=dmgDir.color; dc.a=Mathf.Max(0,dmgT); dmgDir.color=dc;
      float hp=gm.playerHealth.Current;
      vignette.color=new Color(.7f,0,0,hp<45?(.45f-hp/100f):0f);
      float yaw=gm.player.transform.eulerAngles.y;
      string[] dirs={"N","NE","E","SE","S","SW","W","NW"};
      compassText.text=dirs[Mathf.RoundToInt(((yaw%360)+360)%360/45f)%8]+"  "+Mathf.RoundToInt(yaw)+"°";
      // minimap absolute: same transform as the drawn features above
      Vector3 pp=gm.player.transform.position;
      playerBlip.rectTransform.anchoredPosition=
        new Vector2(140+Mathf.Clamp(pp.x,-85,85)*1.2f,-140+Mathf.Clamp(pp.z,-90,75)*1.2f);
      playerBlip.rectTransform.localRotation=
        Quaternion.Euler(0,0,-gm.player.transform.eulerAngles.y);
      var vpos=VehicleManager.Positions;
      for(int i=0;i<vehicleBlips.Count;i++){
        vehicleBlips[i].enabled=i<vpos.Count;
        if(i<vpos.Count) vehicleBlips[i].rectTransform.anchoredPosition=new Vector2(
          140+Mathf.Clamp(vpos[i].x,-85,85)*1.2f,-140+Mathf.Clamp(vpos[i].z,-90,75)*1.2f); }
      for(int i=0;i<blips.Count;i++){
        if(i<gm.Alive.Count&&gm.Alive[i]!=null){
          Vector3 e=gm.Alive[i].transform.position;
          blips[i].enabled=true;
          float pulse=16f+5f*Mathf.Sin(Time.time*6f+i);
          blips[i].rectTransform.sizeDelta=new Vector2(pulse,pulse);
          blips[i].color=new Color(1f,.15f,.1f);
          blips[i].rectTransform.anchoredPosition=new Vector2(
            140+Mathf.Clamp(e.x,-85,85)*1.2f,-140+Mathf.Clamp(e.z,-90,75)*1.2f);
        } else blips[i].enabled=false;
      }
      if(Time.frameCount%20==0) RefreshNow();
    }
  }
}
