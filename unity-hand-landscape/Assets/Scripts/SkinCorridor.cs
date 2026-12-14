using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TouchLandscapes {
public class SkinCorridor:MonoBehaviour {
 [Serializable] public class Point {public float x,y,z; public Vector3 V=>new Vector3(x,y,z);}
 [Serializable] public class Manifest {public Point[] path;public Point hero;}
 public Manifest manifest;
 public float referenceWidth=40,metersPerMicron=.1f,exaggeration=20,density=1,roughness=.55f;
 public bool geometry=true,menu=true;
 int cols,rows,triangleCount;float[] height;float spanX,spanZ;
 Mesh mesh,heroMesh;GameObject surface,hero;Material material;Camera view;CharacterController body;
 Vector3 velocity;float yaw,pitch,frameMs;bool autoPath,fly;int pathIndex;string preset="Ground",message="";
 float Width=>referenceWidth*metersPerMicron;
 float Lift=>.4f*metersPerMicron*exaggeration;
 FrameTiming[] timings=new FrameTiming[1];
 public static float Hash(int x,int z){unchecked{uint n=(uint)x*374761393u+(uint)z*668265263u+17u;n=(n^(n>>13))*1274126177u;n^=n>>16;return(n&65535u)/65535f;}}
 public static float Flake(float x,float z,float width,float density,float lift){
  Vector2 p=new Vector2(x,z)/Mathf.Max(.25f,width)*Mathf.Sqrt(density);int ix=Mathf.FloorToInt(p.x),iz=Mathf.FloorToInt(p.y);float a=1e9f,b=1e9f,r=0;Vector2 delta=Vector2.zero;
  for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
   float h=Hash(ix+i,iz+j);var d=p-new Vector2(ix+i+.15f+.7f*h,iz+j+.15f+.7f*Hash(ix+i+93,iz+j+57));float dist=d.sqrMagnitude;
   if(dist<a){b=a;a=dist;delta=d;r=h;}else b=Mathf.Min(b,dist);
  }
  float gap=b-a,rim=Mathf.Exp(-Mathf.Pow((gap-.09f)/.05f,2)),t=Mathf.Clamp01(gap/.04f);t=t*t*(3-2*t);
  float corner=Mathf.Pow(Mathf.Clamp01(Vector2.Dot(delta,new Vector2(Mathf.Cos(r*6.283f),Mathf.Sin(r*6.283f)))/Mathf.Max(.01f,delta.magnitude)),6);
  return lift*(t*(.15f+.08f*r)+rim*(.12f+.75f*corner));
 }
 void Start(){
  Application.targetFrameRate=90;QualitySettings.vSyncCount=0;
  manifest=JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>("Corridor/manifest").text);
  using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Corridor/terrain").bytes))){cols=r.ReadInt32();rows=r.ReadInt32();spanX=r.ReadSingle();spanZ=r.ReadSingle();height=new float[rows*cols];for(int i=0;i<height.Length;i++)height[i]=r.ReadSingle();}
  material=new Material(Resources.Load<Shader>("CorridorSkin"));
  var light=new GameObject("Shared raking light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.color=new Color(1,.83f,.67f);light.transform.rotation=Quaternion.Euler(14,-35,0);light.shadows=LightShadows.Soft;light.shadowBias=.025f;
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.18f,.14f,.12f);
  var player=new GameObject("Walker");body=player.AddComponent<CharacterController>();body.height=1.7f;body.radius=.22f;body.center=Vector3.up*.85f;body.stepOffset=.35f;body.slopeLimit=65;
  view=new GameObject("Comparison camera").AddComponent<Camera>();view.transform.SetParent(player.transform,false);view.transform.localPosition=Vector3.up*1.55f;view.nearClipPlane=.04f;view.farClipPlane=300;view.fieldOfView=65;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.025f,.018f,.02f);
  view.GetUniversalAdditionalCameraData().renderPostProcessing=false;
  BuildSurface();SetView("Ground");
  var args=Environment.GetCommandLineArgs();int export=Array.IndexOf(args,"-comparison-export");if(export>=0&&export+1<args.Length)StartCoroutine(ExportViews(args[export+1]));
 }
 float Base(float x,float z){float u=Mathf.Clamp((x/spanX+.5f)*(cols-1),0,cols-1.001f),v=Mathf.Clamp((z/spanZ+.5f)*(rows-1),0,rows-1.001f);int ix=(int)u,iz=(int)v;return Mathf.Lerp(Mathf.Lerp(height[iz*cols+ix],height[iz*cols+ix+1],u-ix),Mathf.Lerp(height[(iz+1)*cols+ix],height[(iz+1)*cols+ix+1],u-ix),v-iz);}
 public void BuildSurface(){
  var timer=System.Diagnostics.Stopwatch.StartNew();
  if(surface){surface.SetActive(false);Destroy(surface);}if(hero){hero.SetActive(false);Destroy(hero);}if(mesh)Destroy(mesh);if(heroMesh)Destroy(heroMesh);
  int nx=cols,nz=rows;var p=new Vector3[nx*nz];var uv=new Vector2[p.Length];var indices=new int[(nx-1)*(nz-1)*6];int k=0;
  for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){int i=z*nx+x;float wx=(x/(float)(nx-1)-.5f)*spanX,wz=(z/(float)(nz-1)-.5f)*spanZ;p[i]=new Vector3(wx,Base(wx,wz)+(geometry?Flake(wx,wz,Width,density,Lift):0),wz);uv[i]=new Vector2(x/(float)(nx-1),z/(float)(nz-1));if(x<nx-1&&z<nz-1){indices[k++]=i;indices[k++]=i+nx;indices[k++]=i+1;indices[k++]=i+1;indices[k++]=i+nx;indices[k++]=i+nx+1;}}
  mesh=new Mesh{name="GelSight corridor",indexFormat=IndexFormat.UInt32};mesh.vertices=p;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();
  surface=MeshObject("Corridor",mesh);
  triangleCount=indices.Length/3;if(geometry){BuildHero();triangleCount+=heroMesh.triangles.Length/3;}Physics.SyncTransforms();timer.Stop();message="Rebuild "+timer.ElapsedMilliseconds+" ms";
  material.SetFloat("_Geometry",geometry?1:0);material.SetVector("_Hero",new Vector4(manifest.hero.x,manifest.hero.z,0,0));
  Vector3 probe=new Vector3(manifest.hero.x+Width*.5f,100,manifest.hero.z);
  if(!Physics.Raycast(probe,Vector3.down,out var hit,200)||hit.collider.gameObject!=(geometry?hero:surface)||hit.normal.y<=0)Debug.LogError("CORRIDOR_COLLISION_CHECK_FAILED "+(geometry?"B":"A"));
  else Debug.Log("CORRIDOR_COLLISION_OK "+(geometry?"B lifted flake":"A base terrain")+" hit height "+hit.point.y);
 }
 GameObject MeshObject(string name,Mesh m){var go=new GameObject(name);var collider=go.AddComponent<MeshCollider>();collider.cookingOptions &= ~MeshColliderCookingOptions.UseFastMidphase;go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=material;collider.sharedMesh=m;return go;}
 void BuildHero(){
  int rings=12,segs=64,count=1+rings*segs;var p=new Vector3[count*2];var uv=new Vector2[p.Length];var tris=new System.Collections.Generic.List<int>();
  float hx=manifest.hero.x,hz=manifest.hero.z;
  p[0]=new Vector3(hx,Base(hx,hz)+Lift*.3f,hz);
  for(int r=1;r<=rings;r++)for(int a=0;a<segs;a++){float t=a*2*Mathf.PI/segs,rr=r/(float)rings;float shape=1+.08f*Mathf.Sin(t*3)+.045f*Mathf.Cos(t*7);float x=rr*Mathf.Cos(t)*Width*.7f*shape,z=rr*Mathf.Sin(t)*Width*.55f*shape;int i=1+(r-1)*segs+a;p[i]=new Vector3(hx+x,Base(hx+x,hz+z)+Lift*(.3f+3*Mathf.Pow((x/(Width*.8f)+1)*.5f,4)),hz+z);uv[i]=new Vector2(x/Width+.5f,z/Width+.5f);}
  for(int a=0;a<segs;a++){int next=(a+1)%segs;tris.AddRange(new[]{0,1+next,1+a});}
  for(int r=1;r<rings;r++)for(int a=0;a<segs;a++){int b=1+(r-1)*segs+a,c=1+(r-1)*segs+(a+1)%segs;tris.AddRange(new[]{b,c,b+segs,c,c+segs,b+segs});}
  int topCount=tris.Count;for(int i=0;i<count;i++){p[i+count]=p[i]-Vector3.up*.06f;uv[i+count]=uv[i];}
  for(int i=0;i<topCount;i+=3)tris.AddRange(new[]{tris[i]+count,tris[i+2]+count,tris[i+1]+count});
  for(int a=0;a<segs;a++){int b=1+(rings-1)*segs+a,c=1+(rings-1)*segs+(a+1)%segs;tris.AddRange(new[]{b,b+count,c,c,b+count,c+count});}
  heroMesh=new Mesh{name="Lifted thin flake"};heroMesh.vertices=p;heroMesh.uv=uv;heroMesh.triangles=tris.ToArray();heroMesh.RecalculateNormals();heroMesh.RecalculateBounds();hero=MeshObject("Lifted flake with underside",heroMesh);
 }
 void Place(Vector3 eye,Vector3 look){body.enabled=false;body.transform.position=eye-Vector3.up*1.55f;body.enabled=true;velocity=Vector3.zero;view.transform.rotation=Quaternion.LookRotation(look-eye);yaw=view.transform.eulerAngles.y;pitch=view.transform.eulerAngles.x;if(pitch>180)pitch-=360;}
 void SetView(string name){preset=name;autoPath=false;fly=name!="Ground";var h=manifest.hero;Vector3 target=new Vector3(h.x,Base(h.x,h.z)+Lift,h.z);if(name=="Overhead")Place(new Vector3(0,55,0),Vector3.zero);else if(name=="Raking")Place(target+new Vector3(Width+2,1,-3),target);else {var eye=target+new Vector3(Width+2,1.1f,-7);eye.y=Mathf.Max(eye.y,Base(eye.x,eye.z)+Flake(eye.x,eye.z,Width,density,Lift)+1.7f);Place(eye,target);}}
 void Update(){
  if(!view)return;frameMs=Mathf.Lerp(frameMs,Time.unscaledDeltaTime*1000,.05f);FrameTimingManager.CaptureFrameTimings();
  material.SetFloat("_Width",Width);material.SetFloat("_Density",density);material.SetFloat("_Lift",Lift);material.SetFloat("_Roughness",roughness);
  var kb=Keyboard.current;var mouse=Mouse.current;if(kb==null)return;
  if(kb.tabKey.wasPressedThisFrame||kb.escapeKey.wasPressedThisFrame)menu=!menu;
  Cursor.lockState=menu?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=menu;
  if(kb.digit1Key.wasPressedThisFrame){geometry=false;BuildSurface();SetView(preset);}if(kb.digit2Key.wasPressedThisFrame){geometry=true;BuildSurface();SetView(preset);}
  if(kb.oKey.wasPressedThisFrame)SetView("Overhead");if(kb.rKey.wasPressedThisFrame)SetView("Raking");if(kb.homeKey.wasPressedThisFrame)SetView("Ground");
  if(kb.pKey.wasPressedThisFrame){autoPath=!autoPath;pathIndex=0;menu=false;}
  if(kb.f9Key.wasPressedThisFrame){string folder=Path.Combine(Application.persistentDataPath,"Comparisons");Directory.CreateDirectory(folder);ScreenCapture.CaptureScreenshot(Path.Combine(folder,(geometry?"B":"A")+"-"+preset+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"));message=folder;}
  if(autoPath){var eye=Vector3.MoveTowards(view.transform.position,manifest.path[pathIndex].V,Time.deltaTime*2);var look=manifest.path[Mathf.Min(pathIndex+2,manifest.path.Length-1)].V;Place(eye,look+Vector3.forward*.01f);if(Vector3.Distance(eye,manifest.path[pathIndex].V)<.03f)pathIndex++;if(pathIndex>=manifest.path.Length)autoPath=false;return;}
  if(menu||!Application.isFocused)return;
  if(mouse!=null){yaw+=mouse.delta.ReadValue().x*.12f;pitch=Mathf.Clamp(pitch-mouse.delta.ReadValue().y*.12f,-85,85);view.transform.rotation=Quaternion.Euler(pitch,yaw,0);}
  Vector2 input=new Vector2((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),(kb.wKey.isPressed||mouse!=null&&mouse.rightButton.isPressed?1:0)-(kb.sKey.isPressed?1:0));
  var direction=Walker.WalkDirection(view.transform.forward,input)*3;
  if(fly){body.enabled=false;body.transform.position+=direction*Time.deltaTime;body.enabled=true;return;}
  if(body.isGrounded){velocity.y=-1;if(kb.spaceKey.wasPressedThisFrame)velocity.y=4;}velocity.y-=9.81f*Time.deltaTime;body.Move((direction+velocity)*Time.deltaTime);
  if(body.transform.position.y<-10)SetView("Ground");
 }
 void OnGUI(){
  if(!view)return;GUI.color=Color.white;GUILayout.BeginArea(new Rect(16,16,520,menu?640:100),GUI.skin.box);
  GUILayout.Label("SKIN CORRIDOR  /  "+(geometry?"B · GEOMETRY + COLLISION":"A · SHADER ONLY")+"  /  "+preset);
  uint count=FrameTimingManager.GetLatestTimings(1,timings);string gpu=count>0&&timings[0].gpuFrameTime>0?timings[0].gpuFrameTime.ToString("0.0")+" ms":"unavailable";
  GUILayout.Label("Frame: "+frameMs.ToString("0.0")+" ms | GPU: "+gpu+" | Triangles: "+triangleCount);
  GUILayout.Label("Tab: controls · WASD/mouse · Space: jump · 1/2: A/B · F9: screenshot");
  if(menu){
   GUILayout.BeginHorizontal();if(GUILayout.Button("A: shader")){geometry=false;BuildSurface();SetView(preset);}if(GUILayout.Button("B: real relief")){geometry=true;BuildSurface();SetView(preset);}GUILayout.EndHorizontal();
   GUILayout.BeginHorizontal();foreach(var name in new[]{"Overhead","Raking","Ground"})if(GUILayout.Button(name))SetView(name);GUILayout.EndHorizontal();
   GUILayout.Label("Reference flake width (µm): "+referenceWidth.ToString("0"));referenceWidth=GUILayout.HorizontalSlider(referenceWidth,20,80);
   GUILayout.Label("Display meters per µm: "+metersPerMicron.ToString("0.00"));metersPerMicron=GUILayout.HorizontalSlider(metersPerMicron,.04f,.2f);
   GUILayout.Label("Artistic vertical exaggeration: "+exaggeration.ToString("0"));exaggeration=GUILayout.HorizontalSlider(exaggeration,1,60);
   GUILayout.Label("Density: "+density.ToString("0.00"));density=GUILayout.HorizontalSlider(density,.3f,2);
   GUILayout.Label("Roughness: "+roughness.ToString("0.00"));roughness=GUILayout.HorizontalSlider(roughness,.2f,.95f);
   if(GUILayout.Button("Apply geometry / collision changes")){BuildSurface();SetView(preset);}
   if(GUILayout.Button("Replay identical reference camera path")){autoPath=true;pathIndex=0;menu=false;}
   if(GUILayout.Button("Walk / hide controls")){menu=false;fly=false;}
   GUILayout.Label("GelSight Z is uncalibrated. Flakes and lifted edges are artistic estimates.\nA: surface normals only. B: real silhouettes, shadows and collision.\nPhysical reference and vertical exaggeration are independent.");GUILayout.Label(message);
  }GUILayout.EndArea();
 }
 void OnApplicationFocus(bool focus){if(!focus){menu=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}}
 IEnumerator ExportViews(string folder){
  Directory.CreateDirectory(folder);Application.runInBackground=true;
  foreach(bool mode in new[]{false,true}){geometry=mode;BuildSurface();foreach(string name in new[]{"Overhead","Raking","Ground"}){
   SetView(name);menu=true;yield return new WaitForSeconds(2);yield return new WaitForEndOfFrame();
   string file=Path.Combine(folder,(mode?"B":"A")+"-"+name+".png");ScreenCapture.CaptureScreenshot(file);Debug.Log("CORRIDOR_EXPORT "+file);yield return new WaitForSeconds(1);
  }}
  Debug.Log("CORRIDOR_EXPORT_COMPLETE");Application.Quit();
 }
}
}
