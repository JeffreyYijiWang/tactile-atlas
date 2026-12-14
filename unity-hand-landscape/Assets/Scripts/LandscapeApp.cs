using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TouchLandscapes {
public class LandscapeApp : MonoBehaviour {
    [Serializable] public class Entry { public string id, label; public bool dense; }
    [Serializable] public class Catalog { public Entry[] items; }
    public Catalog catalog;
    public int selection;
    public float width = 80, relief = 10, speed = 2, noise = .25f, noiseScale = 18, skinBlend = .7f;
    public float focus = 10, blur = .7f, scattering = .35f;
    public bool blurEnabled, dense, underside;
    public int palette, seed = 17;
    public string status = "Loading landscape...";
    public Camera view;
    public Walker walker;
    public MeshCollider surface;
    public Bounds bounds;
    public bool loading;
    Material material;
    Mesh mesh;
    Texture2D texture;
    Transform terrain;
    DepthOfField dof;
    float sourceMin, sourceMax;
    public static readonly Color[,] Palettes = {
        {new Color(.16f,.065f,.035f),new Color(.48f,.25f,.13f),new Color(.74f,.49f,.31f)},
        {new Color(.29f,.105f,.065f),new Color(.69f,.35f,.23f),new Color(.93f,.66f,.47f)},
        {new Color(.09f,.035f,.025f),new Color(.29f,.13f,.08f),new Color(.54f,.31f,.19f)}
    };
    IEnumerator Start() {
        Physics.queriesHitBackfaces=true; // Captured sheets must remain walkable after flipping.
        Application.targetFrameRate=90;
        catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Landscapes/catalog").text);
        var light=new GameObject("Warm grazing light").AddComponent<Light>();
        light.type=LightType.Directional; light.color=new Color(1,.82f,.7f); light.intensity=1.6f;
        light.transform.rotation=Quaternion.Euler(22,-35,0); light.shadows=LightShadows.None;
        RenderSettings.ambientMode=AmbientMode.Flat; RenderSettings.ambientLight=new Color(.16f,.12f,.11f);
        var rig=new GameObject("XR tracking origin"); walker=rig.AddComponent<Walker>(); walker.app=this;
        var cameraObject=new GameObject("Tracked head"); cameraObject.tag="MainCamera"; cameraObject.transform.SetParent(rig.transform);
        view=cameraObject.AddComponent<Camera>(); view.nearClipPlane=.05f; view.farClipPlane=2000;
        view.clearFlags=CameraClearFlags.SolidColor; view.backgroundColor=new Color(.018f,.012f,.014f);
        view.transform.localPosition=new Vector3(0,1.65f,0);
        var data=view.GetUniversalAdditionalCameraData(); data.renderPostProcessing=true; data.requiresDepthTexture=true;
        var volume=new GameObject("Adjustable distant focus").AddComponent<Volume>(); volume.isGlobal=true;
        volume.sharedProfile=Resources.Load<VolumeProfile>("FocusProfile");
        if(!volume.profile.TryGet(out dof))dof=volume.profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian); dof.highQualitySampling.Override(false);
        walker.view=view;
        gameObject.AddComponent<LandscapePanel>().app=this;
        yield return Load();
    }
    public void Change(int delta) { if(loading)return; selection=(selection+delta+catalog.items.Length)%catalog.items.Length; StartCoroutine(Load()); }
    public void ToggleDetail() { if(loading||!catalog.items[selection].dense)return; dense=!dense; StartCoroutine(Load()); }
    public IEnumerator Load() {
        loading=true; status="Loading "+catalog.items[selection].label;
        var id=catalog.items[selection].id;
        var request=Resources.LoadAsync<TextAsset>("Landscapes/"+id+(dense&&catalog.items[selection].dense?"-dense":""));
        yield return request;
        var asset=request.asset as TextAsset;
        if(asset==null){status="Missing mesh "+id;loading=false;yield break;}
        Mesh next;
        try { next=ReadMesh(asset.bytes); } catch(Exception e){Debug.LogException(e);status=e.Message;loading=false;yield break;}
        Resources.UnloadAsset(asset);
        var imageRequest=Resources.LoadAsync<Texture2D>("Landscapes/"+id); yield return imageRequest;
        var nextTexture=imageRequest.asset as Texture2D;
        if(terrain)Destroy(terrain.gameObject); if(mesh)Destroy(mesh);
        if(texture&&texture!=nextTexture)Resources.UnloadAsset(texture);
        mesh=next; texture=nextTexture;
        var obj=new GameObject("Walkable "+id); terrain=obj.transform;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        if(!material)material=new Material(Resources.Load<Shader>("SkinLandscape"));
        material.SetTexture("_BaseMap",texture);
        obj.AddComponent<MeshRenderer>().sharedMaterial=material;
        surface=obj.AddComponent<MeshCollider>(); surface.sharedMesh=mesh;
        sourceMin=mesh.bounds.min.y;sourceMax=mesh.bounds.max.y;
        UpdateSurface(); walker.ResetPosition();
        status=catalog.items[selection].label+" | "+(mesh.triangles.Length/3).ToString("N0")+" triangles";
        Debug.Log(status); loading=false;
    }
    public static Mesh ReadMesh(byte[] bytes) {
        using var r=new BinaryReader(new MemoryStream(bytes));
        if(r.ReadUInt32()!=0x534B494E)throw new InvalidDataException("Invalid landscape header");
        int count=r.ReadInt32(), indexCount=r.ReadInt32();
        if(count<3||count>5000000||indexCount<3||indexCount%3!=0||bytes.Length!=12L+count*32L+indexCount*4L)throw new InvalidDataException("Invalid mesh dimensions");
        var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var indices=new int[indexCount];
        for(int i=0;i<count;i++){
            v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());n[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            if(!float.IsFinite(v[i].x)||!float.IsFinite(v[i].y)||!float.IsFinite(v[i].z))throw new InvalidDataException("Non-finite vertex");
        }
        for(int i=0;i<indexCount;i++){indices[i]=r.ReadInt32();if(indices[i]<0||indices[i]>=count)throw new InvalidDataException("Invalid triangle index");}
        var result=new Mesh{name="Captured surface",indexFormat=IndexFormat.UInt32};result.vertices=v;result.normals=n;result.uv=uv;result.triangles=indices;result.RecalculateBounds();return result;
    }
    public void UpdateSurface() {
        if(!terrain)return;
        terrain.localScale=new Vector3(width,width*relief,width);
        terrain.rotation=Quaternion.Euler(underside?180:0,0,0);
        terrain.position=new Vector3(0,underside?sourceMax*width*relief:-sourceMin*width*relief,0);
        Physics.SyncTransforms(); bounds=surface.bounds;
        if(view)view.farClipPlane=Mathf.Max(2000,bounds.size.magnitude*2);
        material.SetFloat("_MinHeight",bounds.min.y);material.SetFloat("_MaxHeight",bounds.max.y);
    }
    void Update() {
        if(material){
            for(int i=0;i<3;i++)material.SetColor(new[]{"_LowColor","_MidColor","_HighColor"}[i],Palettes[palette,i]);
            material.SetFloat("_NoiseAmount",noise);material.SetFloat("_NoiseScale",noiseScale);
            material.SetFloat("_SkinBlend",skinBlend);material.SetFloat("_Seed",seed);material.SetFloat("_Scattering",scattering);
        }
        if(dof){dof.active=blurEnabled;dof.gaussianStart.Override(focus);dof.gaussianEnd.Override(focus+Mathf.Max(3,focus));dof.gaussianMaxRadius.Override(blur);}
    }
    public bool Ground(Vector3 p,out float height) {
        height=0;if(!surface)return false;
        if(surface.Raycast(new Ray(new Vector3(p.x,bounds.max.y+5,p.z),Vector3.down),out var hit,bounds.size.y+10)){height=hit.point.y;return true;}
        return false;
    }
    public void Flip(){underside=!underside;UpdateSurface();walker.ResetPosition();}
}
}
