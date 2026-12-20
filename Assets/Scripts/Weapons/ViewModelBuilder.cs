using UnityEngine;
namespace Stormpier {
  // Detailed procedural view-models: receiver, barrel, handguard rails, mag,
  // stock, grip, sights/optic, charging handle. One builder, 4 silhouettes.
  public static class ViewModelBuilder {
    static Material Mat(Color c,float met=.65f,float smooth=.45f){
      var m=new Material(Shader.Find("Standard")); m.color=c;
      m.SetFloat("_Metallic",met); m.SetFloat("_Glossiness",smooth); return m; }
    static GameObject Box(Transform p,string n,Vector3 pos,Vector3 size,Material m,Vector3 rot=default){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n;
      Object.Destroy(g.GetComponent<Collider>());
      g.transform.SetParent(p,false); g.transform.localPosition=pos;
      g.transform.localScale=size; g.transform.localRotation=Quaternion.Euler(rot);
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    static GameObject Cyl(Transform p,string n,Vector3 pos,float r,float len,Material m){
      var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name=n;
      Object.Destroy(g.GetComponent<Collider>());
      g.transform.SetParent(p,false); g.transform.localPosition=pos;
      g.transform.localScale=new Vector3(r*2,len,r*2);
      g.transform.localRotation=Quaternion.Euler(90,0,0);
      g.GetComponent<Renderer>().sharedMaterial=m; return g; }
    public static GameObject Build(int kind){
      var root=new GameObject("ViewModel"+kind);
      Material dark=Mat(new Color(.10f,.11f,.13f)), steel=Mat(new Color(.32f,.34f,.38f),.85f,.6f);
      Material wood=Mat(new Color(.38f,.22f,.12f),0f,.35f), tan=Mat(new Color(.45f,.38f,.26f),.1f,.3f);
      var accent=Mat(new Color(.85f,.45f,.12f),.3f,.5f);
      Material body = kind==1?wood:(kind==3?tan:dark);
      float len = kind==2?1.05f:(kind==1?.8f:.72f);
      Box(root.transform,"Receiver",new Vector3(0,0,-.18f),new Vector3(.055f,.085f,.34f),body);
      Cyl(root.transform,"Barrel",new Vector3(0,.012f,-.18f-len/2),.016f,len/2,steel);
      Box(root.transform,"Handguard",new Vector3(0,-.005f,-.42f),new Vector3(.062f,.07f,.30f),body);
      for(int i=0;i<6;i++) Box(root.transform,"Rail",new Vector3(0,.045f,-.30f-i*.05f),
        new Vector3(.045f,.014f,.02f),dark);
      Box(root.transform,"Magazine",new Vector3(0,-.105f,-.22f),new Vector3(.04f,.15f,.065f),dark,
        new Vector3(14,0,0));
      Box(root.transform,"Grip",new Vector3(0,-.085f,-.035f),new Vector3(.042f,.115f,.05f),dark,
        new Vector3(22,0,0));
      Box(root.transform,"Stock",new Vector3(0,-.012f,.10f),new Vector3(.05f,.09f,.20f),body);
      Box(root.transform,"TriggerGuard",new Vector3(0,-.062f,-.10f),new Vector3(.018f,.035f,.09f),steel);
      // optic / sights
      if(kind==2){ Cyl(root.transform,"Scope",new Vector3(0,.085f,-.20f),.032f,.11f,dark);
        var lens=Cyl(root.transform,"Lens",new Vector3(0,.085f,-.315f),.027f,.006f,
          Mat(new Color(.15f,.45f,.75f),.9f,.95f)); }
      else { Box(root.transform,"RearSight",new Vector3(0,.062f,-.06f),new Vector3(.05f,.045f,.02f),dark);
             Box(root.transform,"FrontPost",new Vector3(0,.062f,-.56f),new Vector3(.008f,.05f,.008f),dark);
             Box(root.transform,"RedDot",new Vector3(0,.075f,-.24f),new Vector3(.045f,.055f,.07f),dark); }
      if(kind==1){ Cyl(root.transform,"Pump",new Vector3(0,-.045f,-.48f),.034f,.09f,wood);
        Cyl(root.transform,"Tube",new Vector3(0,-.045f,-.30f),.020f,.20f,steel); }
      if(kind==3){ Cyl(root.transform,"Suppressor",new Vector3(0,.012f,-.78f),.030f,.10f,dark);
        Box(root.transform,"Foregrip",new Vector3(0,-.09f,-.45f),new Vector3(.035f,.10f,.045f),dark,
          new Vector3(-12,0,0)); }
      Box(root.transform,"AccentStripe",new Vector3(.029f,.01f,-.20f),new Vector3(.003f,.02f,.20f),accent);
      // gloved hands (simple, shaded)
      var glove=Mat(new Color(.16f,.20f,.16f),0f,.25f);
      Box(root.transform,"HandRear",new Vector3(.01f,-.10f,-.03f),new Vector3(.055f,.07f,.09f),glove,
        new Vector3(20,0,0));
      Box(root.transform,"HandFront",new Vector3(0,-.055f,-.46f),new Vector3(.06f,.055f,.11f),glove);
      return root;
    }
  }
}
