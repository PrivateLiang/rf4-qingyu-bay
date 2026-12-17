using UnityEngine;
using Object=UnityEngine.Object;

public static partial class QingyuArt
{
    // An editorial reflection pass for the location card, after the playable
    // scene has been saved. Never loaded by the player or exported in a bundle.
    static Renderer seaProof;

    static void Seascape(Camera camera)
    {
        var rt=camera.targetTexture;
        var mirror=RenderTexture.GetTemporary(rt.width,rt.height,24,RenderTextureFormat.ARGBHalf);
        var reflection=G("HarbourFilm").AddComponent<Camera>();
        var invert=GL.invertCulling;
        try {
            reflection.CopyFrom(camera);
            reflection.targetTexture=mirror;
            reflection.enabled=false;
            var tide=seaProof.transform.position;
            var flip=Matrix4x4.Scale(V(1,-1,1));
            flip.m13=tide.y*2;
            reflection.transform.position=flip.MultiplyPoint(camera.transform.position);
            reflection.transform.forward=flip.MultiplyVector(camera.transform.forward);
            var mv=camera.worldToCameraMatrix*flip;
            reflection.worldToCameraMatrix=mv;
            var p=mv.MultiplyPoint(tide-.036f*Vector3.up);
            var n=mv.MultiplyVector(Vector3.up);
            reflection.projectionMatrix=camera.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(p,n)));
            GL.invertCulling=!invert;
            seaProof.enabled=false;
            reflection.Render();
            GL.invertCulling=invert;
            seaProof.enabled=true;
            seaProof.sharedMaterial.SetTexture("_Mirror",mirror);
            camera.depthTextureMode=DepthTextureMode.Depth;
            camera.Render();
        } finally {
            GL.invertCulling=invert;
            seaProof.enabled=true;
            seaProof.sharedMaterial.SetTexture("_Mirror",null);
            reflection.targetTexture=null;
            Object.DestroyImmediate(reflection.gameObject);
            RenderTexture.ReleaseTemporary(mirror);
        }
    }
}
