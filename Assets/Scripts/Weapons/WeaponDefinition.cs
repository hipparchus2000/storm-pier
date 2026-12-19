using UnityEngine;
namespace Stormpier {
  [CreateAssetMenu(menuName="Stormpier/Weapon")]
  public class WeaponDefinition : ScriptableObject {
    public string displayName="Carbine";
    public float damage=18f, headshotMult=2.2f, fireRate=.11f, reloadTime=1.5f;
    public float spreadHip=.022f, spreadAds=.003f, range=220f, recoil=.7f;
    public int magSize=32, pellets=1; public bool automatic=true;
    public Color tracer=new Color(.5f,.85f,1f);
    public static WeaponDefinition Make(string n,float dmg,float rate,int mag,bool auto,int pellets,
        float spread,float reload,Color col){
      var w=CreateInstance<WeaponDefinition>(); w.displayName=n; w.damage=dmg; w.fireRate=rate;
      w.magSize=mag; w.automatic=auto; w.pellets=pellets; w.spreadHip=spread;
      w.reloadTime=reload; w.tracer=col; return w; }
    public static WeaponDefinition[] Defaults()=>new[]{
      Make("VK-7 Carbine",18,.105f,32,true,1,.020f,1.45f,new Color(.5f,.85f,1f)),
      Make("Harbour Scattergun",13,.85f,6,false,8,.060f,1.9f,new Color(1f,.5f,.25f)),
      Make("Pier Marksman",72,.9f,8,false,1,.002f,1.8f,new Color(1f,.85f,.3f)),
      Make("Storm SMG",12,.065f,42,true,1,.034f,1.25f,new Color(.6f,1f,.6f))};
  }
}
