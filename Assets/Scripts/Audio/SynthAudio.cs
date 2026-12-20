using UnityEngine;
namespace Stormpier {
  // Procedural audio: no assets needed, replace with recorded clips for Steam.
  // Parity slice: title/intro music loop, Deploy start sting, loud enemy and
  // player death cries, tank cannon, heli minigun, subway rumble, M mute.
  public static class SynthAudio {
    static AudioSource src, music, rumble;
    static bool introStarted;
    public static bool Muted => PlayerPrefs.GetInt("muted",0)==1;
    static AudioSource Src(){ if(src==null){ var g=new GameObject("Audio");
      Object.DontDestroyOnLoad(g); src=g.AddComponent<AudioSource>();
      src.volume=PlayerPrefs.GetFloat("vol",.8f);
      AudioListener.volume=Muted?0f:1f; } return src; }
    public static bool ToggleMute(){
      bool m=!Muted; PlayerPrefs.SetInt("muted",m?1:0); PlayerPrefs.Save();
      AudioListener.volume=m?0f:1f; return m; }
    static AudioClip Tone(float f0,float f1,float dur,float vol,bool noise){
      int rate=44100,n=(int)(rate*dur); var data=new float[n]; var rnd=new System.Random();
      double phase=0;
      for(int i=0;i<n;i++){ float t=(float)i/n;
        float f=Mathf.Lerp(f0,f1,t); phase+=2*Mathf.PI*f/rate;
        float v=noise?(float)(rnd.NextDouble()*2-1):(float)System.Math.Sin(phase);
        data[i]=v*vol*Mathf.Pow(1-t,1.6f); }
      var clip=AudioClip.Create("synth",n,1,rate,false); clip.SetData(data,0); return clip; }
    // Multi-note clip: notes are (freq Hz, start s, length s, gain); sine +
    // first harmonic with attack/decay envelope. Used for music/sting.
    static AudioClip Compose(string name,float dur,float[,] notes){
      int rate=44100,n=(int)(rate*dur); var data=new float[n];
      for(int k=0;k<notes.GetLength(0);k++){
        float f=notes[k,0],start=notes[k,1],len=notes[k,2],gain=notes[k,3];
        int i0=(int)(start*rate), i1=Mathf.Min(n,(int)((start+len)*rate));
        for(int i=i0;i<i1;i++){ float t=(i-i0)/(float)rate;
          float env=Mathf.Min(1f,t*24f)*Mathf.Pow(1f-t/len,1.4f);
          data[i]+=(Mathf.Sin(2*Mathf.PI*f*t)+.35f*Mathf.Sin(4*Mathf.PI*f*t))*gain*env; } }
      for(int i=0;i<n;i++) data[i]=Mathf.Clamp(data[i],-.95f,.95f);
      var clip=AudioClip.Create(name,n,1,rate,false); clip.SetData(data,0); return clip; }
    // Title/intro music: harbour-fanfare loop. Started on first click/key
    // (autoplay-safe, same as WebGL), stopped on Deploy.
    public static void PlayIntro(){
      if(introStarted) return; introStarted=true; Src();
      if(music==null){ music=src.gameObject.AddComponent<AudioSource>();
        music.loop=true; music.volume=.42f; }
      float[,] notes={
        {262,0,.5f,.30f},{330,.5f,.5f,.30f},{392,1,.5f,.32f},{523,1.5f,1,.36f},
        {392,2.5f,.5f,.28f},{440,3,.5f,.30f},{392,3.5f,.5f,.28f},{330,4,1,.30f},
        {262,5,.5f,.30f},{330,5.5f,.5f,.30f},{392,6,.5f,.32f},{659,6.5f,1,.36f},
        {587,7.5f,.5f,.30f},{523,8,.5f,.32f},{494,8.5f,.5f,.28f},{523,9,1.4f,.36f},
        {131,0,2,.22f},{98,2,2,.22f},{110,4,2,.22f},{131,6,2,.22f},
        {98,8,2.4f,.22f} };
      music.clip=Compose("intro",10.6f,notes); music.Play(); }
    public static void StopIntro(){ if(music&&music.isPlaying) music.Stop(); }
    public static void StartSting(){ // Deploy sting, WebGL parity
      float[,] notes={{392,0,.22f,.34f},{523,.16f,.22f,.36f},{784,.32f,.7f,.40f},
                      {131,0,.9f,.24f}};
      Src().PlayOneShot(Compose("sting",1.1f,notes)); }
    public static void DeathCry(){ // loud enemy death cry, pitch varies
      float f=Random.Range(880f,1180f);
      Src().PlayOneShot(Tone(f,f*.32f,.72f,.95f,false)); }
    public static void PlayerDeathCry(){
      Src().PlayOneShot(Tone(620f,140f,1.05f,.95f,false)); }
    public static void Cannon()=>Src().PlayOneShot(Tone(64,24,1.25f,1f,true));
    public static void Minigun()=>Src().PlayOneShot(Tone(1500,700,.05f,.34f,true));
    public static void PlayRumble(){
      Src(); if(rumble==null){ rumble=src.gameObject.AddComponent<AudioSource>();
        rumble.loop=true; rumble.volume=.55f;
        int rate=44100,n=rate*2; var data=new float[n]; var rnd=new System.Random();
        float lp=0; for(int i=0;i<n;i++){ float w=(float)(rnd.NextDouble()*2-1);
          lp+=.04f*(w-lp); data[i]=lp*2.4f*(0.8f+0.2f*Mathf.Sin(2*Mathf.PI*3f*i/rate)); }
        var clip=AudioClip.Create("rumble",n,1,rate,false); clip.SetData(data,0);
        rumble.clip=clip; }
      if(!rumble.isPlaying) rumble.Play(); }
    public static void StopRumble(){ if(rumble&&rumble.isPlaying) rumble.Stop(); }
    public static void Shot(int kind){
      float f=kind==1?140f:(kind==2?220f:520f);
      Src().PlayOneShot(Tone(f,f*.35f,kind==1?.28f:.13f,.5f,true)); }
    public static void Click()=>Src().PlayOneShot(Tone(900,500,.05f,.25f,false));
    public static void Reload()=>Src().PlayOneShot(Tone(320,180,.18f,.3f,true));
    public static void Boom()=>Src().PlayOneShot(Tone(90,32,.8f,.9f,true));
    public static void Hit()=>Src().PlayOneShot(Tone(1250,1250,.05f,.22f,false));
    public static void Hurt()=>Src().PlayOneShot(Tone(160,90,.18f,.4f,false));
  }
}
