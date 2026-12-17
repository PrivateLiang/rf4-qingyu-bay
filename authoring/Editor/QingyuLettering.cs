using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static partial class QingyuArt
{
    // Render the pack's own cartography and shop names once in the editor.
    // There are no font assets, texts, cameras or canvases in the shipped scene.
    static Font script;
    static Texture2D Print(int w,int h,Color32 paper,Action<Action<string,float,float,int,int,float>> draw,Texture2D background=null) {
        var root=G("PrintingPress");
        root.transform.position=V(-7300,2800,0);
        var cam=root.AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=h*.5f;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=paper;
        cam.nearClipPlane=.03f;cam.farClipPlane=10;
        if(!script)script=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","SimSun"},65);
        if(!script)throw new Exception("未找到中文字体");
        bool fog=RenderSettings.fog;RenderSettings.fog=false;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        RenderTexture old=RenderTexture.active;
        Material skin=null;
        try {
            if(background) {
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.transform.SetParent(root.transform,false);
                quad.transform.localPosition=V(0,0,5);
                quad.transform.localScale=V(w,h,1);
                skin=new Material(Shader.Find("Unlit/Texture")){mainTexture=background};
                quad.GetComponent<MeshRenderer>().sharedMaterial=skin;
            }
            draw((text,x,y,size,col,angle)=>{
                var o=G("Ink",root.transform,V(x-w*.5f,y-h*.5f,1));
                var tm=o.AddComponent<TextMesh>();
                tm.font=script;
                o.GetComponent<MeshRenderer>().sharedMaterial=script.material;
                tm.anchor=TextAnchor.MiddleCenter;
                tm.alignment=TextAlignment.Center;
                tm.fontSize=size;tm.characterSize=10;
                var ink=(Color)C(col,255);
                tm.color=QualitySettings.activeColorSpace==ColorSpace.Linear?ink.linear:ink;
                tm.text=text;
                o.transform.localRotation=Quaternion.Euler(0,0,angle);
            });
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var art=new Texture2D(w,h,TextureFormat.RGBA32,true);
            art.ReadPixels(new Rect(0,0,w,h),0,0);art.Apply(true,false);
            return art;
        } finally {
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            RenderSettings.fog=fog;
            if(skin)Object.DestroyImmediate(skin);
            Object.DestroyImmediate(root);
        }
    }
    static Dictionary<string, Material> boards=new Dictionary<string,Material>();
    static void Board(Transform owner,Vector3 p,float span,string title,string sub,int background,int colour=0xf4efe1,float yaw=0) {
        if(!boards.TryGetValue(title,out var paintwork)) {
            var plate=Print(896,224,C(background,255),t=>{
                t(title,448,142,95,colour,0);
                t(sub,448,47,40,colour,0);
            });
            var mat=new Material(Shader.Find("Standard"));
            string id="Shop"+boards.Count;
            plate.anisoLevel=4;
            mat.mainTexture=Save("Title"+id,plate);
            mat.SetFloat("_Glossiness",.305f);
            mat.SetFloat("_Metallic",.087f);
            paintwork=Save(id,mat);
            boards.Add(title,paintwork);
        }
        var sign=GameObject.CreatePrimitive(PrimitiveType.Quad);
        sign.name="Plaque";
        Object.DestroyImmediate(sign.GetComponent<Collider>());
        sign.transform.SetParent(owner,false);
        sign.transform.localPosition=p;
        sign.transform.localRotation=Quaternion.Euler(0,180+yaw,0);
        sign.transform.localScale=V(span,span*.25f,1);
        sign.GetComponent<MeshRenderer>().sharedMaterial=paintwork;
    }
}
