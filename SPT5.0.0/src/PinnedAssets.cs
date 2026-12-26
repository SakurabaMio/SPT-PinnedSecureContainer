using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PinnedSecureContainer
{
    internal static class PinnedAssets
    {
        internal const int FeatherRows = 14;
        private static Material _glass;
        private static Shader _glassShader;
        private static bool _blurUnavailable;

        private static Texture2D _frostedTex;
        private static Sprite _frostedSprite;

        private static Texture2D _pinBgTex;
        private static Sprite _pinBgSprite;

        private static Texture2D _pinIconTex;
        private static Sprite _pinIconSprite;

        internal static Material GetGlassMaterial()
        {
            if (_glass != null || _blurUnavailable)
                return _glass;

            AssetBundle bundle = null;
            try
            {
                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
                    throw new NotSupportedException("GrabPass requires the built-in render pipeline.");

                using var stream = typeof(PinnedAssets).Assembly.GetManifestResourceStream("psc-backdrop.bundle");
                if (stream == null)
                    throw new InvalidOperationException("Missing embedded backdrop bundle.");
                byte[] data = new byte[stream.Length];
                stream.ReadExactly(data);
                bundle = AssetBundle.LoadFromMemory(data);
                if (bundle == null)
                    throw new InvalidOperationException("Could not load the backdrop bundle.");
                _glassShader = bundle.LoadAsset("assets/backdrop.shader", Il2CppType.Of<Shader>())?.TryCast<Shader>();
                if (_glassShader == null || !_glassShader.isSupported)
                    throw new NotSupportedException("Backdrop shader unavailable on this graphics device.");

                _glass = new Material(_glassShader) { hideFlags = HideFlags.HideAndDontSave };
                return _glass;
            }
            catch (Exception ex)
            {
                _blurUnavailable = true;
                Plugin.LogWarning("Using lightweight backdrop: " + ex.Message);
                return null;
            }
            finally
            {
                if (bundle != null)
                    bundle.Unload(false);
            }
        }

        internal static Sprite GetFrostedBackdropSprite()
        {
            if (_frostedSprite != null)
                return _frostedSprite;

            const int width = 1;
            const int height = 48;

            _frostedTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _frostedTex.name = "PinnedSecureContainer_FrostedTex";
            _frostedTex.wrapMode = TextureWrapMode.Clamp;
            _frostedTex.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                byte alpha;
                int distFromTop = (height - 1) - y;
                if (distFromTop < FeatherRows)
                {
                    float t = distFromTop / (float)(FeatherRows - 1);
                    float smooth = t * t * (3f - 2f * t);
                    alpha = (byte)Mathf.RoundToInt(255f * smooth);
                }
                else
                {
                    alpha = 255;
                }

                pixels[y] = new Color32(255, 255, 255, alpha);
            }

            _frostedTex.SetPixels32(pixels);
            _frostedTex.Apply(false, false);

            _frostedSprite = Sprite.Create(
                _frostedTex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(0f, 0f, 0f, FeatherRows));
            _frostedSprite.name = "PinnedSecureContainer_FrostedSprite";
            return _frostedSprite;
        }

        internal static Sprite GetPinBackgroundSprite()
        {
            if (_pinBgSprite != null)
                return _pinBgSprite;

            const int size = 32;
            const float radius = 4f;
            const float border = 1.25f;

            _pinBgTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _pinBgTex.name = "PinnedSecureContainer_PinBgTex";
            _pinBgTex.wrapMode = TextureWrapMode.Clamp;
            _pinBgTex.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float innerHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - half) - innerHalf, 0f);
                    float dy = Mathf.Max(Mathf.Abs(y - half) - innerHalf, 0f);
                    float sdf = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    float borderBand = Mathf.Clamp01(1f - Mathf.Abs(sdf + border * 0.5f) / 0.9f);
                    float lum = Mathf.Lerp(0.75f, 1.0f, borderBand);
                    byte rgb = (byte)Mathf.RoundToInt(255f * lum);
                    byte a = (byte)Mathf.RoundToInt(255f * alpha);
                    pixels[y * size + x] = new Color32(rgb, rgb, rgb, a);
                }
            }

            _pinBgTex.SetPixels32(pixels);
            _pinBgTex.Apply(false, false);

            _pinBgSprite = Sprite.Create(
                _pinBgTex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(6f, 6f, 6f, 6f));
            _pinBgSprite.name = "PinnedSecureContainer_PinBgSprite";
            return _pinBgSprite;
        }

        internal static Sprite GetPinIconSprite()
        {
            if (_pinIconSprite != null)
                return _pinIconSprite;

            const int size = 48;
            _pinIconTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _pinIconTex.name = "PinnedSecureContainer_PinIconTex";
            _pinIconTex.wrapMode = TextureWrapMode.Clamp;
            _pinIconTex.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x - center;
                    float py = y - center;

                    float dCap = SdfBox(px, py - 14f, 9f, 2.2f);
                    float bodyT = Mathf.Clamp01((py - 1f) / 11f);
                    float bodyHalfW = Mathf.Lerp(4.4f, 6.0f, bodyT);
                    float dBody = SdfBox(px, py - 6.5f, bodyHalfW, 5.5f);
                    float dCollar = SdfBox(px, py + 1f, 12f, 2.2f);
                    float needleT = Mathf.Clamp01((py + 17f) / 14f);
                    float needleHalfW = Mathf.Lerp(0.35f, 2.0f, needleT);
                    float dNeedle = SdfBox(px, py + 10f, needleHalfW, 7.0f);

                    float sdf = Mathf.Min(Mathf.Min(dCap, dBody), Mathf.Min(dCollar, dNeedle));
                    float alpha = Mathf.Clamp01(0.5f - sdf / 1.15f);
                    byte a = (byte)Mathf.RoundToInt(255f * alpha);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            _pinIconTex.SetPixels32(pixels);
            _pinIconTex.Apply(false, false);

            _pinIconSprite = Sprite.Create(
                _pinIconTex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _pinIconSprite.name = "PinnedSecureContainer_PinIconSprite";
            return _pinIconSprite;
        }

        private static float SdfBox(float px, float py, float halfW, float halfH)
        {
            float dx = Mathf.Abs(px) - halfW;
            float dy = Mathf.Abs(py) - halfH;
            float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist;
        }

        internal static void Dispose()
        {
            if (_glass != null) { Object.Destroy(_glass); _glass = null; }
            if (_glassShader != null) { Object.Destroy(_glassShader); _glassShader = null; }
            _blurUnavailable = false;
            if (_frostedSprite != null) { Object.Destroy(_frostedSprite); _frostedSprite = null; }
            if (_frostedTex != null) { Object.Destroy(_frostedTex); _frostedTex = null; }
            if (_pinBgSprite != null) { Object.Destroy(_pinBgSprite); _pinBgSprite = null; }
            if (_pinBgTex != null) { Object.Destroy(_pinBgTex); _pinBgTex = null; }
            if (_pinIconSprite != null) { Object.Destroy(_pinIconSprite); _pinIconSprite = null; }
            if (_pinIconTex != null) { Object.Destroy(_pinIconTex); _pinIconTex = null; }
        }
    }
}
