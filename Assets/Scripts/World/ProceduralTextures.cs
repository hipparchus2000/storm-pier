using UnityEngine;
namespace Stormpier {
  // Procedural albedo textures (brick, concrete, asphalt, wood, metal, grass,
  // roof tiles, container ribs) so the project needs zero binary assets.
  public static class ProceduralTextures {
    static Texture2D Make(int size,System.Func<int,int,Color> px){
      var t=new Texture2D(size,size,TextureFormat.RGB24,true);
      var cols=new Color[size*size];
      for(int y=0;y<size;y++)for(int x=0;x<size;x++) cols[y*size+x]=px(x,y);
      t.SetPixels(cols); t.Apply(true); t.wrapMode=TextureWrapMode.Repeat;
      t.anisoLevel=8; return t; }
    static float Noise(int x,int y,int s=1){
      int h=(x*374761393+y*668265263+s*1442695041); h=(h^(h>>13))*1274126177;
      return ((h^(h>>16))&0xffff)/65535f; }
    static Color Shade(Color c,float f)=>new Color(c.r*f,c.g*f,c.b*f);
    public static Material Brick(Color baseCol)=>Mat(Make(512,(x,y)=>{
      int row=y/64, off=(row%2)*64; bool mortar=(y%64<5)||((x+off)%128<5);
      float n=.82f+Noise(x/8,y/8,row)*.36f;
      return mortar?Shade(new Color(.72f,.68f,.62f),n):Shade(baseCol,n);}),.05f,.25f);
    public static Material Concrete(Color c)=>Mat(Make(512,(x,y)=>{
      float n=.86f+Noise(x,y)*.22f+Noise(x/16,y/16,7)*.12f;
      bool crack=Noise(x/3,y/3,9)>.985f;
      return crack?Shade(c,.55f):Shade(c,n);}),0f,.3f);
    public static Material Asphalt()=>Mat(Make(256,(x,y)=>{
      float n=.75f+Noise(x,y,3)*.5f; return Shade(new Color(.16f,.16f,.17f),n);}),0f,.2f);
    public static Material Wood(Color c)=>Mat(Make(512,(x,y)=>{
      float grain=.78f+Mathf.Sin((x+Noise(x/4,y/32,5)*22f)*.55f)*.14f+Noise(x,y)*.12f;
      bool plank=y%128<5; return plank?Shade(c,.5f):Shade(c,grain);}),0f,.35f);
    public static Material Metal(Color c)=>Mat(Make(512,(x,y)=>{
      float rib=.72f+Mathf.Abs(Mathf.Sin(x*Mathf.PI/16f))*.42f;
      float rust=Noise(x/10,y/10,11)>.86f?.55f:1f;
      return Shade(c,rib*rust);}),.75f,.5f);
    public static Material Grass()=>Mat(Make(256,(x,y)=>{
      float n=.7f+Noise(x,y,13)*.55f;
      return Shade(new Color(.20f,.38f,.16f),n);}),0f,.15f);
    public static Material Roof(Color c)=>Mat(Make(256,(x,y)=>{
      int row=y/36, off=(row%2)*24;
      float shade=.68f+((y%36)/36f)*.45f;
      bool edge=(y%36<3)||((x+off)%48<3);
      return edge?Shade(c,.45f):Shade(c,shade*(.9f+Noise(x/6,y/6)*.2f));}),0f,.3f);
    public static Material Water()=>Mat(Make(256,(x,y)=>{
      float w=.8f+Mathf.Sin((x+y)*.22f)*.12f+Noise(x/6,y/6,17)*.25f;
      return Shade(new Color(.06f,.28f,.42f),w);}),.1f,.92f);
    static Material Mat(Texture2D t,float metallic,float smooth){
      var m=new Material(Shader.Find("Standard")); m.mainTexture=t;
      m.SetFloat("_Metallic",Mathf.Min(metallic,.25f)); m.SetFloat("_Glossiness",smooth); return m; }
    public static Material Flat(Color c,float metallic=0f,float smooth=.3f){
      var m=new Material(Shader.Find("Standard")); m.color=c;
      m.SetFloat("_Metallic",Mathf.Min(metallic,.3f)); m.SetFloat("_Glossiness",smooth); return m; }
  }
}
