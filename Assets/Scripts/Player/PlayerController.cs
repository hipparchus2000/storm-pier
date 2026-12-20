using UnityEngine;
namespace Stormpier {
  [RequireComponent(typeof(CharacterController))]
  public class PlayerController : MonoBehaviour {
    [Header("Move")] public float walk=5.2f, sprint=8.4f, crouchSpeed=2.6f, jump=5.4f, gravity=-18f;
    public float staminaMax=5f;
    [Header("Look")] public float sensitivity=2.2f, fov=78f, adsFov=52f;
    public Transform cameraHolder; public Camera cam;
    CharacterController cc; Vector3 vel; float pitch, stamina, bobPhase, lean;
    bool adsToggle, crouchToggle; float rmbDownAt;
    public bool Sprinting{get;private set;} public bool Crouched{get;private set;}
    public bool SuppressInput; // vehicle/subway drives the camera instead
    public static bool TouchJumpQueued; // Android touch button (secondary)
    Vector2 touchMove, touchLook; int moveTouchId=-1, lookTouchId=-1; Vector2 moveOrigin;
    public void SetPitch(float p){ pitch=Mathf.Clamp(p,-88f,88f);
      if(cameraHolder) cameraHolder.localRotation=Quaternion.Euler(pitch,0,0); }
    public float Pitch=>pitch;
    public bool Ads{get;private set;} public Vector3 Velocity=>cc.velocity;
    public float Speed01 => new Vector3(cc.velocity.x,0,cc.velocity.z).magnitude/sprint;
    void Awake(){ cc=GetComponent<CharacterController>(); stamina=staminaMax;
      sensitivity=PlayerPrefs.GetFloat("sens",2.2f); fov=PlayerPrefs.GetFloat("fov",78f); }
    void Update(){
      if(GameManager.Instance==null||!GameManager.Instance.Playing||SuppressInput) return;
      PollTouch();
      float mx=Input.GetAxisRaw("Mouse X")*sensitivity+touchLook.x*.12f*sensitivity;
      float my=Input.GetAxisRaw("Mouse Y")*sensitivity-touchLook.y*.12f*sensitivity;
      touchLook=Vector2.zero;
      transform.Rotate(0,mx,0); pitch=Mathf.Clamp(pitch-my,-88f,88f);
      // Tap right mouse toggles aim (left button stays free to fire scoped);
      // holding right mouse still aims while held. C toggles crouch.
      if(Input.GetMouseButtonDown(1)){
        if(adsToggle){ adsToggle=false; } else rmbDownAt=Time.time; }
      if(Input.GetMouseButtonUp(1)&&!adsToggle&&Time.time-rmbDownAt<.28f) adsToggle=true;
      Ads = adsToggle||Input.GetMouseButton(1);
      if(Input.GetKeyDown(KeyCode.C)) crouchToggle=!crouchToggle;
      if(Input.GetButtonDown("Jump")) crouchToggle=false;
      Crouched = crouchToggle||Input.GetKey(KeyCode.LeftControl);
      float targetH = Crouched?1.15f:1.8f;
      cc.height=Mathf.Lerp(cc.height,targetH,Time.deltaTime*10f);
      cc.center=new Vector3(0,cc.height/2f,0);
      float f=Mathf.Clamp(Input.GetAxisRaw("Vertical")+touchMove.y,-1f,1f);
      float s=Mathf.Clamp(Input.GetAxisRaw("Horizontal")+touchMove.x,-1f,1f);
      Vector3 wish=(transform.forward*f+transform.right*s);
      if(wish.sqrMagnitude>1) wish.Normalize();
      bool wantSprint=Input.GetKey(KeyCode.LeftShift)&&f>0&&!Ads&&!Crouched;
      Sprinting=wantSprint&&stamina>0;
      stamina=Mathf.Clamp(stamina+(Sprinting?-Time.deltaTime:Time.deltaTime*.7f),0,staminaMax);
      float speed=Crouched?crouchSpeed:(Sprinting?sprint:walk)*(Ads?.55f:1f);
      if(cc.isGrounded){ vel.y=-2f;
        if((Input.GetButtonDown("Jump")||TouchJumpQueued)&&!Crouched) vel.y=jump; }
      TouchJumpQueued=false;
      vel.y+=gravity*Time.deltaTime;
      cc.Move((wish*speed+Vector3.up*vel.y)*Time.deltaTime);
      // lean Q/E, head-bob, ADS zoom
      float leanT=(Input.GetKey(KeyCode.Q)?1f:0f)-(Input.GetKey(KeyCode.E)?-1f:0f);
      lean=Mathf.Lerp(lean,leanT,Time.deltaTime*8f);
      if(wish.sqrMagnitude>.1f&&cc.isGrounded) bobPhase+=Time.deltaTime*speed*1.6f;
      float bobY=Mathf.Sin(bobPhase)*.035f*(Ads?.3f:1f);
      cameraHolder.localPosition=new Vector3(lean*.45f,cc.height-.18f+bobY,0);
      cameraHolder.localRotation=Quaternion.Euler(pitch,0,lean*7f);
      cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,Ads?adsFov:fov,Time.deltaTime*12f);
    }
    // Android-ready touch (PC mouse/keyboard stays primary): left-half drag
    // is a virtual stick, right-half drag looks. Buttons live in HUD.
    void PollTouch(){
      touchMove=Vector2.zero;
      for(int i=0;i<Input.touchCount;i++){ var t=Input.GetTouch(i);
        if(t.phase==TouchPhase.Began){
          if(t.position.x<Screen.width*.45f&&moveTouchId<0){ moveTouchId=t.fingerId; moveOrigin=t.position; }
          else if(lookTouchId<0) lookTouchId=t.fingerId; }
        else if(t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary){
          if(t.fingerId==moveTouchId)
            touchMove=Vector2.ClampMagnitude((t.position-moveOrigin)/90f,1f);
          else if(t.fingerId==lookTouchId) touchLook+=t.deltaPosition; }
        else { if(t.fingerId==moveTouchId) moveTouchId=-1;
               if(t.fingerId==lookTouchId) lookTouchId=-1; } } }
    public Vector3 Eye => cam.transform.position;
    public Vector3 LookDir => cam.transform.forward;
  }
}
