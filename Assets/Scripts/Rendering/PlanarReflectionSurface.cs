using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Optional planar reflection for authored water/puddle surfaces only.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class PlanarReflectionSurface : MonoBehaviour
    {
        [SerializeField, Range(.1f,.5f)] private float resolutionScale=.22f;
        [SerializeField, Range(.05f,.5f)] private float updateInterval=.15f;
        private float nextUpdateTime;
        [SerializeField] private LayerMask reflectionMask=-1;
        [SerializeField] private float clipPlaneOffset=.08f;
        private Camera reflectionCamera;
        private RenderTexture reflectionTexture;
        private static bool rendering;

        private void OnWillRenderObject()
        {
            if(rendering || !enabled || !Camera.current || Time.unscaledTime<nextUpdateTime) return;
            nextUpdateTime=Time.unscaledTime+updateInterval;
            Camera source=Camera.current;
            if(source.cameraType==CameraType.Reflection || source.cameraType==CameraType.Preview) return;
            EnsureCamera(source);
            Vector3 normal=transform.up.normalized, position=transform.position;
            Vector4 plane=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,position)-clipPlaneOffset);
            Matrix4x4 reflection=Matrix4x4.identity; CalculateReflectionMatrix(ref reflection,plane);
            Vector3 reflectedPosition=reflection.MultiplyPoint(source.transform.position);
            reflectionCamera.CopyFrom(source);
            reflectionCamera.transform.position=reflectedPosition;
            reflectionCamera.transform.rotation=Quaternion.LookRotation(
                reflection.MultiplyVector(source.transform.forward),
                reflection.MultiplyVector(source.transform.up));
            reflectionCamera.worldToCameraMatrix=source.worldToCameraMatrix*reflection;
            reflectionCamera.projectionMatrix=source.CalculateObliqueMatrix(CameraSpacePlane(reflectionCamera,position,normal,1f));
            // Never render the receiver water plane into its own reflection pass.
            reflectionCamera.cullingMask=reflectionMask.value & ~(1<<gameObject.layer) & ~(1<<4);
            int uiLayer=LayerMask.NameToLayer("UI");
            if(uiLayer>=0)reflectionCamera.cullingMask&=~(1<<uiLayer);
            reflectionCamera.useOcclusionCulling=false;
            reflectionCamera.targetTexture=reflectionTexture;
            reflectionCamera.enabled=false;
            bool previousInvertCulling=GL.invertCulling;
            rendering=true; GL.invertCulling=true;
            try { reflectionCamera.Render(); }
            finally { GL.invertCulling=previousInvertCulling; rendering=false; }
            var block=new MaterialPropertyBlock();
            Renderer r=GetComponent<Renderer>(); r.GetPropertyBlock(block);
            block.SetTexture("_PlanarReflectionTex",reflectionTexture); r.SetPropertyBlock(block);
        }

        private void EnsureCamera(Camera source)
        {
            int w=Mathf.Max(128,Mathf.RoundToInt(source.pixelWidth*resolutionScale));
            int h=Mathf.Max(128,Mathf.RoundToInt(source.pixelHeight*resolutionScale));
            if(!reflectionTexture || reflectionTexture.width!=w || reflectionTexture.height!=h)
            {
                if(reflectionTexture){reflectionTexture.Release();Destroy(reflectionTexture);}
                reflectionTexture=new RenderTexture(w,h,16,RenderTextureFormat.Default)
                    {name="NammaYatra planar reflection",hideFlags=HideFlags.HideAndDontSave};
            }
            if(!reflectionCamera)
            {
                var go=new GameObject("NammaYatra planar reflection camera"){hideFlags=HideFlags.HideAndDontSave};
                reflectionCamera=go.AddComponent<Camera>(); reflectionCamera.enabled=false;
            }
        }

        public void ConfigureQuality(float scale,float interval)
        {
            resolutionScale=Mathf.Clamp(scale,.1f,.5f);
            updateInterval=Mathf.Clamp(interval,.05f,.5f);
        }

        private void OnDisable()
        {
            if(reflectionTexture){reflectionTexture.Release();Destroy(reflectionTexture);}
            if(reflectionCamera)Destroy(reflectionCamera.gameObject);
        }

        private static Vector4 CameraSpacePlane(Camera cam,Vector3 pos,Vector3 normal,float side)
        {
            Vector3 offset=pos+normal*.08f*side;
            Vector3 cp=cam.worldToCameraMatrix.MultiplyPoint(offset);
            Vector3 cn=cam.worldToCameraMatrix.MultiplyVector(normal)*side;
            return new Vector4(cn.x,cn.y,cn.z,-Vector3.Dot(cp,cn));
        }

        private static void CalculateReflectionMatrix(ref Matrix4x4 m,Vector4 p)
        {
            m.m00=1-2*p.x*p.x; m.m01=-2*p.x*p.y; m.m02=-2*p.x*p.z; m.m03=-2*p.w*p.x;
            m.m10=-2*p.y*p.x; m.m11=1-2*p.y*p.y; m.m12=-2*p.y*p.z; m.m13=-2*p.w*p.y;
            m.m20=-2*p.z*p.x; m.m21=-2*p.z*p.y; m.m22=1-2*p.z*p.z; m.m23=-2*p.w*p.z;
            m.m30=0; m.m31=0; m.m32=0; m.m33=1;
        }
    }
}
