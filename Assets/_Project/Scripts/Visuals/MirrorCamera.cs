using CockpitRacer.Core;
using UnityEngine;

namespace CockpitRacer.Visuals
{
    /// <summary>
    /// Lightweight URP-friendly mirror camera controller.
    /// Renders into a low-res RenderTexture every N frames to hit 60 FPS easily on mobile & integrated GPUs.
    /// </summary>
    public class MirrorCamera : MonoBehaviour
    {
        [SerializeField] private Camera mirrorCam;
        [SerializeField] private Renderer mirrorSurface;
        [SerializeField, Range(1, 4)] private int renderEveryNFrames = 2;
        [SerializeField] private int frameOffset = 0;

        private RenderTexture _rt;
        private Material _liveMat;
        private Material _offMat;
        private int _frameCount;
        private bool _mirrorsEnabled = true;

        public void Setup(Camera cam, Renderer surface, int width, int height, int everyN, int offset)
        {
            mirrorCam = cam;
            mirrorSurface = surface;
            renderEveryNFrames = Mathf.Max(1, everyN);
            frameOffset = offset;

            _rt = new RenderTexture(width, height, 16, RenderTextureFormat.Default)
            {
                name = gameObject.name + "_RT",
                antiAliasing = 1,
                useMipMap = false,
                filterMode = FilterMode.Bilinear
            };
            _rt.Create();

            mirrorCam.targetTexture = _rt;
            mirrorCam.allowHDR = false;
            mirrorCam.allowMSAA = false;
            mirrorCam.farClipPlane = 150f;
            mirrorCam.nearClipPlane = 0.3f;

            _liveMat = MaterialLibrary.CreateEmissiveUnlit("MirrorLive_" + gameObject.name, Color.white, _rt);
            // Flip X so mirror shows true left/right reflection
            MaterialLibrary.SetTextureScaleOffset(_liveMat, new Vector2(-1f, 1f), new Vector2(1f, 0f));

            _offMat = MaterialLibrary.CreateUniqueLit("MirrorOff_" + gameObject.name, new Color(0.16f, 0.20f, 0.26f), 0.9f, 0.8f);

            SetMirrorsEnabled(SaveService.Data.mirrorsEnabled);
        }

        public void SetSkyColor(Color skyColor)
        {
            if (mirrorCam != null)
            {
                mirrorCam.clearFlags = CameraClearFlags.SolidColor;
                mirrorCam.backgroundColor = skyColor;
            }
        }

        public void SetMirrorsEnabled(bool enabled)
        {
            _mirrorsEnabled = enabled;
            if (mirrorCam != null) mirrorCam.enabled = enabled;
            if (mirrorSurface != null)
                mirrorSurface.sharedMaterial = enabled ? _liveMat : _offMat;
        }

        private void Update()
        {
            if (!_mirrorsEnabled || mirrorCam == null) return;
            _frameCount++;
            mirrorCam.enabled = ((_frameCount + frameOffset) % renderEveryNFrames) == 0;
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                if (mirrorCam != null) mirrorCam.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}

