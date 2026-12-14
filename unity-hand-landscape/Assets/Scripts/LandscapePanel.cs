using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.Rendering.Universal;

namespace TouchLandscapes {
public class PanelAction:MonoBehaviour { public Action click; public RectTransform rect; public BoxCollider worldHit; }
public class LandscapePanel:MonoBehaviour {
    public LandscapeApp app;
    Canvas canvas;
    RectTransform panel;
    CanvasScaler scaler;
    Camera uiCamera;
    bool xrMode, presentationReady;
    readonly List<PanelAction> buttons=new();
    Text title;
    readonly List<(Text text,Func<string> value)> values=new();
    Transform reticle;
    bool wasOpen, wasLoading;
    Font font;
    void Start(){
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        canvas=new GameObject("Controls above scene effects").AddComponent<Canvas>();
        canvas.gameObject.layer=5;canvas.sortingOrder=32700;
        scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(900,1000);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        panel=new GameObject("Controls panel",typeof(RectTransform)).GetComponent<RectTransform>();
        panel.gameObject.layer=5;panel.SetParent(canvas.transform,false);panel.sizeDelta=new Vector2(820,920);
        var bg=panel.gameObject.AddComponent<Image>();bg.color=new Color(.035f,.025f,.025f,.98f);
        title=Label("TOUCH LANDSCAPES / VR",0,390,760,28);
        Row(0,()=>app.status,()=>app.Change(-1),()=>app.Change(1));
        Row(1,()=>"Landscape width: "+app.width.ToString("0")+" m",()=>Resize(.8f),()=>Resize(1.25f));
        Row(2,()=>"Wrinkle height: "+app.relief.ToString("0.0")+"x",()=>Height(.8f),()=>Height(1.25f));
        Row(3,()=>"Walk speed: "+app.speed.ToString("0.0")+" m/s",()=>app.speed=Mathf.Max(.25f,app.speed-.5f),()=>app.speed=Mathf.Min(12,app.speed+.5f));
        Row(4,()=>"Focus blur: "+(app.blurEnabled?"ON":"OFF"),()=>app.blurEnabled=false,()=>app.blurEnabled=true);
        Row(5,()=>"Sharp until: "+app.focus.ToString("0.0")+" m",()=>app.focus=Mathf.Max(1,app.focus*.8f),()=>app.focus=Mathf.Min(300,app.focus*1.25f));
        Row(6,()=>"Blur radius: "+app.blur.ToString("0.0"),()=>app.blur=Mathf.Max(0,app.blur-.1f),()=>app.blur=Mathf.Min(1.5f,app.blur+.1f));
        Row(7,()=>"Skin palette: "+new[]{"Ochre","Rose","Umber"}[app.palette],()=>app.palette=(app.palette+2)%3,()=>app.palette=(app.palette+1)%3);
        Row(8,()=>"Elevation color blend: "+app.skinBlend.ToString("P0"),()=>app.skinBlend=Mathf.Clamp01(app.skinBlend-.1f),()=>app.skinBlend=Mathf.Clamp01(app.skinBlend+.1f));
        Row(9,()=>"Brownian color variation: "+app.noise.ToString("P0"),()=>app.noise=Mathf.Clamp01(app.noise-.05f),()=>app.noise=Mathf.Clamp01(app.noise+.05f));
        Row(10,()=>"Noise frequency: "+app.noiseScale.ToString("0"),()=>app.noiseScale=Mathf.Max(1,app.noiseScale-3),()=>app.noiseScale=Mathf.Min(100,app.noiseScale+3));
        Row(11,()=>"Warm backlight: "+app.scattering.ToString("P0"),()=>app.scattering=Mathf.Clamp01(app.scattering-.1f),()=>app.scattering=Mathf.Clamp01(app.scattering+.1f));
        Row(12,()=>"Hand pinch walking: "+(app.walker.handWalking?"ON":"OFF"),()=>app.walker.handWalking=false,()=>app.walker.handWalking=true);
        Button("New noise",-280,-305,180,()=>app.seed++);
        Button("Flip side",-80,-305,180,()=>{app.Flip();wasOpen=false;});
        Button("Detail",120,-305,160,()=>app.ToggleDetail());
        Button("Reset",300,-305,140,()=>{app.walker.ResetPosition();wasOpen=false;});
        Label("Desktop: mouse to look; W / ↑ or hold right mouse to walk. Space: jump.\nTab / Esc: panel + cursor. VR: left stick walk; right stick turn; A jump.\nVR panel: Menu / Y or left pinch 1s. Right trigger / pinch selects.",0,-365,780,18);
        Button("ENTER LANDSCAPE",0,-420,420,()=>app.walker.menuOpen=false);
        var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);dot.name="Pointer";Destroy(dot.GetComponent<Collider>());dot.transform.localScale=Vector3.one*.008f;reticle=dot.transform;
        dot.layer=5;
        var m=new Material(Resources.Load<Shader>("Pointer"));dot.GetComponent<Renderer>().material=m;
        app.view.cullingMask&=~(1<<5);
        SetPresentation(XRSettings.isDeviceActive);
    }
    void SetPresentation(bool useXR){
        xrMode=useXR;presentationReady=true;wasOpen=false;
        foreach(var button in buttons)button.worldHit.enabled=useXR;
        scaler.enabled=!useXR;
        if(!useXR){
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
            canvas.transform.localScale=Vector3.one;canvas.transform.rotation=Quaternion.identity;
            if(uiCamera){app.view.GetUniversalAdditionalCameraData().cameraStack.Remove(uiCamera);uiCamera.enabled=false;}
            return;
        }
        // ScreenSpaceOverlay is a desktop HUD. XR needs stereo projection, so draw
        // its panel with a separate camera after the landscape's post-processing.
        if(!uiCamera){
            uiCamera=new GameObject("XR controls without post-processing").AddComponent<Camera>();
            uiCamera.CopyFrom(app.view);uiCamera.tag="Untagged";
            uiCamera.transform.SetParent(app.view.transform,false);
            var data=uiCamera.GetUniversalAdditionalCameraData();data.renderType=CameraRenderType.Overlay;
            data.renderPostProcessing=false;data.requiresDepthTexture=false;data.volumeLayerMask=0;
            uiCamera.cullingMask=1<<5;
        }
        uiCamera.enabled=true;
        var stack=app.view.GetUniversalAdditionalCameraData().cameraStack;
        if(!stack.Contains(uiCamera))stack.Add(uiCamera);
        canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=uiCamera;
        canvas.GetComponent<RectTransform>().sizeDelta=new Vector2(820,920);canvas.transform.localScale=Vector3.one*.002f;
    }
    void Resize(float factor){app.width=Mathf.Clamp(app.width*factor,5,800);app.UpdateSurface();app.walker.ResetPosition();wasOpen=false;}
    void Height(float factor){app.relief=Mathf.Clamp(app.relief*factor,.1f,100);app.UpdateSurface();app.walker.ResetPosition();wasOpen=false;}
    Text Label(string text,float x,float y,float width,int size){
        var go=new GameObject("Label",typeof(RectTransform));go.layer=5;go.transform.SetParent(panel,false);
        var r=go.GetComponent<RectTransform>();r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,60);
        var t=go.AddComponent<Text>();t.text=text;t.font=font;t.fontSize=size;t.color=new Color(.95f,.88f,.8f);t.alignment=TextAnchor.MiddleCenter;return t;
    }
    void Row(int row,Func<string> value,Action minus,Action plus){
        float y=330-row*47;var text=Label("",-50,y,620,22);values.Add((text,value));
        Button("−",300,y,52,minus);Button("+",365,y,52,plus);
    }
    void Button(string label,float x,float y,float width,Action action){
        var go=new GameObject(label,typeof(RectTransform));go.layer=5;go.transform.SetParent(panel,false);
        var r=go.GetComponent<RectTransform>();r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,39);
        go.AddComponent<Image>().color=new Color(.23f,.12f,.09f);
        var collider=go.AddComponent<BoxCollider>();collider.size=new Vector3(width,39,8);
        var target=go.AddComponent<PanelAction>();target.click=action;target.rect=r;target.worldHit=collider;buttons.Add(target);
        var text=Label(label,x,y,width,22);text.raycastTarget=false;
    }
    void LateUpdate(){
        if(!canvas||!app.walker)return;
        if(!presentationReady||xrMode!=XRSettings.isDeviceActive)SetPresentation(XRSettings.isDeviceActive);
        bool open=app.walker.menuOpen;
        if(xrMode&&open&&(!wasOpen||wasLoading)){canvas.transform.position=app.view.transform.position+app.view.transform.forward*2.2f;canvas.transform.rotation=Quaternion.LookRotation(app.view.transform.forward,Vector3.up);}
        wasLoading=app.loading;
        canvas.gameObject.SetActive(open);reticle.gameObject.SetActive(open&&xrMode);wasOpen=open;
        if(!open)return;
        foreach(var item in values)item.text.text=item.value();
        title.text="TOUCH LANDSCAPES / "+(app.dense?"DENSE":"NATIVE")+" / "+(app.underside?"UNDERSIDE":"TOP");
        if(!xrMode){
            var point=Mouse.current!=null?Mouse.current.position.ReadValue():new Vector2(Screen.width*.5f,Screen.height*.5f);
            // Canvas-space hit testing stays aligned with the scaled desktop HUD.
            if(app.walker.SelectDown)for(int i=buttons.Count-1;i>=0;i--){
                if(RectTransformUtility.RectangleContainsScreenPoint(buttons[i].rect,point,null)){buttons[i].click.Invoke();break;}
            }
            return;
        }
        var ray=app.walker.Pointer;
        reticle.position=ray.GetPoint(2);
        if(Physics.Raycast(ray,out var hit,10,1<<5)){
            reticle.position=hit.point-ray.direction*.01f;
            if(app.walker.SelectDown)hit.collider.GetComponent<PanelAction>()?.click?.Invoke();
        }
    }
    void OnDestroy(){
        if(uiCamera){if(app&&app.view)app.view.GetUniversalAdditionalCameraData().cameraStack.Remove(uiCamera);Destroy(uiCamera.gameObject);}
        if(canvas)Destroy(canvas.gameObject);
        if(reticle){Destroy(reticle.GetComponent<Renderer>().sharedMaterial);Destroy(reticle.gameObject);}
    }
}
}
