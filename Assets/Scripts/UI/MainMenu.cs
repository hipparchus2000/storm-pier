using UnityEngine;
using UnityEngine.UI;
namespace Stormpier {
  // Code-built menu: mode select, quality scaling for modest laptops,
  // sensitivity/FOV/volume, pause + results. No prefab YAML to break.
  public class MainMenu : MonoBehaviour {
    static MainMenu I; GameObject panel; Text title, info; bool titleShown=true;
    void Awake(){ I=this; Build(); }
    void Update(){
      // Title/intro music on first click or key (autoplay-safe, WebGL parity);
      // Enter deploys into Waves from the title screen.
      if(titleShown&&(Input.anyKeyDown||Input.GetMouseButtonDown(0)))
        SynthAudio.PlayIntro();
      if(titleShown&&panel.activeSelf&&
         (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)))
        StartMode(GameMode.Waves);
    }
    public static void ShowPause(bool on){ if(I){ I.titleShown=false; I.panel.SetActive(on);
      if(on){ I.title.text="PAUSED"; I.info.text="Esc or Resume to continue"; } } }
    public static void ShowResults(bool won,int score,int kills,int deaths,int wave){
      if(I){ I.titleShown=false; I.panel.SetActive(true);
        I.title.text=won?"VICTORY":"MISSION FAILED";
        I.info.text=$"Score {score} · Kills {kills} · Deaths {deaths}"+
          (wave>0?$" · Wave {wave}":""); } }
    Text MakeText(Transform p,string s,int size,Vector2 pos,Color col){
      var go=new GameObject("T"); go.transform.SetParent(p,false);
      var t=go.AddComponent<Text>(); t.text=s; t.fontSize=size; t.color=col;
      t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
      t.alignment=TextAnchor.MiddleCenter;
      var rt=t.rectTransform; rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
      rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(900,80); return t; }
    Button MakeButton(Transform p,string s,Vector2 pos,UnityEngine.Events.UnityAction fn){
      var go=new GameObject("Btn_"+s); go.transform.SetParent(p,false);
      var im=go.AddComponent<Image>(); im.color=new Color(.95f,.62f,.16f);
      var b=go.AddComponent<Button>(); b.targetGraphic=im; b.onClick.AddListener(fn);
      var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
      rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(430,64);
      MakeText(go.transform,s,30,Vector2.zero,new Color(.12f,.07f,0));
      return b; }
    Slider MakeSlider(Transform p,string label,Vector2 pos,float min,float max,float val,
        UnityEngine.Events.UnityAction<float> fn){
      MakeText(p,label,24,new Vector2(pos.x-330,pos.y),Color.white);
      var go=new GameObject("Slider"); go.transform.SetParent(p,false);
      var bg=go.AddComponent<Image>(); bg.color=new Color(1,1,1,.25f);
      var s=go.AddComponent<Slider>(); s.minValue=min; s.maxValue=max; s.value=val;
      var fill=new GameObject("Fill"); fill.transform.SetParent(go.transform,false);
      var fi=fill.AddComponent<Image>(); fi.color=new Color(.95f,.62f,.16f);
      s.fillRect=fill.GetComponent<RectTransform>();
      var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
      rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(360,26);
      var frt=fill.GetComponent<RectTransform>();
      frt.anchorMin=Vector2.zero; frt.anchorMax=new Vector2(1,1); frt.sizeDelta=Vector2.zero;
      s.onValueChanged.AddListener(fn); return s; }
    void Build(){
      var canvas=new GameObject("MenuCanvas").AddComponent<Canvas>();
      canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=10;
      canvas.gameObject.AddComponent<CanvasScaler>().uiScaleMode=
        CanvasScaler.ScaleMode.ScaleWithScreenSize;
      canvas.GetComponent<CanvasScaler>().referenceResolution=new Vector2(1920,1080);
      canvas.gameObject.AddComponent<GraphicRaycaster>();
      panel=new GameObject("Panel"); panel.transform.SetParent(canvas.transform,false);
      var bg=panel.AddComponent<Image>(); bg.color=new Color(.02f,.07f,.12f,.82f);
      var prt=panel.GetComponent<RectTransform>();
      prt.anchorMin=Vector2.zero; prt.anchorMax=Vector2.one; prt.sizeDelta=Vector2.zero;
      title=MakeText(panel.transform,"STORMPIER",84,new Vector2(0,330),new Color(1f,.78f,.3f));
      info=MakeText(panel.transform,"Free-roam harbour shooter — WASD move · Mouse look · RMB aim · Shift sprint · C crouch · V vehicle · subway 1/2/3 · M mute · Enter = Deploy",
        24,new Vector2(0,255),Color.white);
      MakeButton(panel.transform,"▶  WAVES",new Vector2(0,150),
        ()=>StartMode(GameMode.Waves));
      MakeButton(panel.transform,"▶  DEATHMATCH",new Vector2(0,70),
        ()=>StartMode(GameMode.Deathmatch));
      MakeButton(panel.transform,"▶  FREE ROAM",new Vector2(0,-10),
        ()=>StartMode(GameMode.FreeRoam));
      MakeButton(panel.transform,"RESUME",new Vector2(0,-90),
        ()=>GameManager.Instance.Pause(false));
      string[] q={"Low (laptop)","Medium","High","Ultra"};
      MakeButton(panel.transform,"QUALITY: "+q[Mathf.Clamp(QualitySettings.GetQualityLevel(),0,3)],
        new Vector2(0,-175),()=>{
          int n=(QualitySettings.GetQualityLevel()+1)%4;
          QualitySettings.SetQualityLevel(n,true); PlayerPrefs.SetInt("quality",n);
          I.BuildRefreshQuality(q[n]); });
      MakeSlider(panel.transform,"Sensitivity",new Vector2(80,-255),.4f,5f,
        PlayerPrefs.GetFloat("sens",2.2f),v=>{ PlayerPrefs.SetFloat("sens",v);
          var pc=FindObjectOfType<PlayerController>(); if(pc) pc.sensitivity=v; });
      MakeSlider(panel.transform,"Field of view",new Vector2(80,-310),65f,100f,
        PlayerPrefs.GetFloat("fov",78f),v=>{ PlayerPrefs.SetFloat("fov",v);
          var pc=FindObjectOfType<PlayerController>(); if(pc) pc.fov=v; });
      MakeSlider(panel.transform,"Volume",new Vector2(80,-365),0f,1f,
        PlayerPrefs.GetFloat("vol",.8f),v=>PlayerPrefs.SetFloat("vol",v));
      MakeText(panel.transform,"Original game · Unity PC build · Steam-ready structure (see Docs/STEAM-PLAN.md)",
        20,new Vector2(0,-440),new Color(1,1,1,.65f));
    }
    void BuildRefreshQuality(string label){ info.text="Quality: "+label+" (applies immediately)"; }
    void StartMode(GameMode m){ titleShown=false; panel.SetActive(false);
      GameManager.Instance.StartMatch(m); }
  }
}
