using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using XRDevice=UnityEngine.XR.InputDevice;
using CommonUsages=UnityEngine.XR.CommonUsages;

namespace TouchLandscapes {
public class Walker : MonoBehaviour {
    public LandscapeApp app; public Camera view;
    public bool menuOpen=true, handWalking;
    public bool SelectDown {get;private set;}
    public Ray Pointer {get;private set;}
    readonly List<XRInputSubsystem> inputs=new(); readonly List<XRHandSubsystem> hands=new();
    XRDevice head,left,right;
    bool xr, floor, turnHeld, selectHeld, menuHeld, jumpHeld;
    bool mouseCaptured;
    float yaw,pitch,jumpHeight,jumpVelocity;
    float leftPinchTime;
    void OnEnable(){Application.onBeforeRender+=Track;}
    void OnDisable(){Application.onBeforeRender-=Track;ReleaseMouse();}
    void ReleaseMouse(){mouseCaptured=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void OnApplicationFocus(bool focused){if(!focused){menuOpen=true;ReleaseMouse();}}
    // Follow the view's heading on the ground, including while looking up/down.
    public static Vector3 WalkDirection(Vector3 facing,Vector2 input){
        var forward=Vector3.ProjectOnPlane(facing,Vector3.up).normalized;
        return Vector3.ClampMagnitude(forward*input.y+Vector3.Cross(Vector3.up,forward)*input.x,1);
    }
    void Track(){
        head=InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        xr=head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked,out var tracked)&&tracked;
        if(!xr)return;
        if(head.TryGetFeatureValue(CommonUsages.devicePosition,out var p))view.transform.localPosition=p+(floor?Vector3.zero:Vector3.up*1.65f);
        if(head.TryGetFeatureValue(CommonUsages.deviceRotation,out var q))view.transform.localRotation=q;
    }
    public void ResetPosition(){
        jumpHeight=jumpVelocity=0;
        // Start on a real triangle. The full hand may have holes at the center.
        var p=app.bounds.center;p.y=0;
        bool found=app.Ground(p,out var y);
        for(int i=1;!found&&i<20;i++){
            for(int j=0;j<24&&!found;j++){float a=j*Mathf.PI/12;p=new Vector3(Mathf.Cos(a)*i*app.width/45,0,Mathf.Sin(a)*i*app.width/45);found=app.Ground(p,out y);}
        }
        if(found)transform.position=new Vector3(p.x,y,p.z);
        if(!xr)view.transform.localPosition=Vector3.up*1.65f;
    }
    bool Pinch(XRHand hand){
        return hand.isTracked&&hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var a)&&hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var b)&&Vector3.Distance(a.position,b.position)<.022f;
    }
    void Update(){
        if(!view)return;
        Track();left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if(inputs.Count==0){SubsystemManager.GetSubsystems(inputs);foreach(var sub in inputs){sub.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);floor=sub.GetTrackingOriginMode()==TrackingOriginModeFlags.Floor;}}
        if(hands.Count==0)SubsystemManager.GetSubsystems(hands);
        bool lp=false,rp=false;
        foreach(var sub in hands)if(sub.running){lp=Pinch(sub.leftHand);rp=Pinch(sub.rightHand);break;}
        var kb=Keyboard.current;var mouse=Mouse.current;var pad=Gamepad.current;
        left.TryGetFeatureValue(CommonUsages.primary2DAxis,out var move);
        right.TryGetFeatureValue(CommonUsages.primary2DAxis,out var turn);
        left.TryGetFeatureValue(CommonUsages.menuButton,out var menu);
        left.TryGetFeatureValue(CommonUsages.secondaryButton,out var secondary);menu|=secondary;
        if(pad!=null){move+=pad.leftStick.ReadValue();turn+=pad.rightStick.ReadValue();menu|=pad.startButton.isPressed;}
        if(lp){leftPinchTime+=Time.unscaledDeltaTime;if(leftPinchTime>1&&!menuHeld)menu=true;}else leftPinchTime=0;
        if((menu&&!menuHeld)||(kb!=null&&kb.tabKey.wasPressedThisFrame)){menuOpen=!menuOpen;ReleaseMouse();}
        if(!xr&&kb!=null&&kb.escapeKey.wasPressedThisFrame){menuOpen=true;ReleaseMouse();}
        menuHeld=menu||(lp&&leftPinchTime>1);
        right.TryGetFeatureValue(CommonUsages.triggerButton,out var select);
        select|=rp||(mouse!=null&&mouse.leftButton.isPressed)||(pad!=null&&pad.buttonSouth.isPressed);
        SelectDown=(select&&!selectHeld)||(mouse!=null&&mouse.leftButton.wasPressedThisFrame)||(pad!=null&&pad.buttonSouth.wasPressedThisFrame);selectHeld=select;
        Pointer=new Ray(view.transform.position,view.transform.forward);
        if(right.isValid&&right.TryGetFeatureValue(CommonUsages.devicePosition,out var pos)&&right.TryGetFeatureValue(CommonUsages.deviceRotation,out var rot))
            Pointer=new Ray(transform.TransformPoint(pos+(floor?Vector3.zero:Vector3.up*1.65f)),transform.rotation*rot*Vector3.forward);
        if(!xr&&mouse!=null&&menuOpen)Pointer=view.ScreenPointToRay(mouse.position.ReadValue());
        if(app.loading||menuOpen||!Application.isFocused){ReleaseMouse();return;}
        if(move.magnitude<.15f)move=Vector2.zero;
        if(kb!=null){move+=new Vector2((kb.dKey.isPressed||kb.rightArrowKey.isPressed?1:0)-(kb.aKey.isPressed||kb.leftArrowKey.isPressed?1:0),(kb.wKey.isPressed||kb.upArrowKey.isPressed?1:0)-(kb.sKey.isPressed||kb.downArrowKey.isPressed?1:0));}
        if(xr&&handWalking&&rp)move.y+=1;
        if(!xr&&mouse!=null){
            // Ignore the cursor warp on the first frame after entering the landscape.
            if(!mouseCaptured){yaw=transform.eulerAngles.y;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;mouseCaptured=true;}
            else if(Cursor.lockState!=CursorLockMode.Locked){menuOpen=true;ReleaseMouse();return;}
            else {var delta=mouse.delta.ReadValue();yaw+=delta.x*.12f;pitch=Mathf.Clamp(pitch-delta.y*.12f,-80,80);transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);}
            if(mouse.rightButton.isPressed)move.y=Mathf.Max(move.y,1);
        }else if(mouseCaptured)ReleaseMouse();
        if(Mathf.Abs(turn.x)>.65f&&!turnHeld){var pivot=view.transform.position;transform.RotateAround(pivot,Vector3.up,Mathf.Sign(turn.x)*30);yaw=transform.eulerAngles.y;turnHeld=true;}
        if(Mathf.Abs(turn.x)<.3f)turnHeld=false;
        var deltaMove=WalkDirection(view.transform.forward,move)*app.speed*Time.deltaTime;
        var next=transform.position+deltaMove;
        right.TryGetFeatureValue(CommonUsages.primaryButton,out var jump);
        jump|=(kb!=null&&kb.spaceKey.isPressed)||(pad!=null&&pad.buttonNorth.isPressed);
        if(jump&&!jumpHeld&&jumpHeight<=0)jumpVelocity=3; jumpHeld=jump;
        jumpVelocity-=9.81f*Time.deltaTime;jumpHeight=Mathf.Max(0,jumpHeight+jumpVelocity*Time.deltaTime);if(jumpHeight==0)jumpVelocity=0;
        // Test beneath the tracked head, including physical room-scale displacement.
        var offset=Vector3.ProjectOnPlane(view.transform.position-transform.position,Vector3.up);
        if(app.Ground(next+offset,out var ground))transform.position=new Vector3(next.x,ground+jumpHeight,next.z);
        else if(app.Ground(transform.position+offset,out ground))transform.position=new Vector3(transform.position.x,ground+jumpHeight,transform.position.z);
    }
}
}
