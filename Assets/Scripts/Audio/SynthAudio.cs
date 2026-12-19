using UnityEngine;
namespace Stormpier {
  // Procedural audio: no assets needed, replace with recorded clips for Steam.
  public static class SynthAudio {
    static AudioSource src;
    static AudioSource Src(){ if(src==null){ var g=new GameObject("Audio");
      Object.DontDestroyOnLoad(g); src=g.AddComponent<AudioSource>();
      src.volume=PlayerPrefs.GetFloat("vol",.8f); } return src; }
    static AudioClip Tone(float f0,float f1,float dur,float vol,bool noise){
      int rate=44100,n=(int)(rate*dur); var data=new float[n]; var rnd=new System.Random();
      for(int i=0;i<n;i++){ float t=(float)i/n;
        float f=Mathf.Lerp(f0,f1,t);
        float v=noise?(float)(rnd.NextDouble()*2-1):Mathf.Sin(2*Mathf.PI*f*i/rate);
        data[i]=v*vol*Mathf.Pow(1-t,1.6f); }
      var clip=AudioClip.Create("synth",n,1,rate,false); clip.SetData(data,0); return clip; }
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
