using Malandro.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Previa = captura literal del Mask+Art.
    /// Clona el subárbol a un Canvas World Space + Camera → RenderTexture.
    /// 60f940b falló porque mutaba el Canvas Overlay del Prefab Mode (captura vacía /
    /// excepción → fallback UV ≠ Scene) y dejaba <c>RenderTexture rt</c> sin usar (CS0219).
    /// </summary>
    public static class MaskFramingPreviewDrawer
    {
        private static RenderTexture cachedRt;
        private static Texture2D cachedReadback;
        private static int cachedKey;
        private static double cachedAt;
        private static string lastCaptureError;
        private static bool lastCaptureOk;
        private static bool playModeHooked;

        static MaskFramingPreviewDrawer()
        {
            EnsurePlayModeHook();
        }

        private static void EnsurePlayModeHook()
        {
            if (playModeHooked) return;
            playModeHooked = true;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseCaptureCaches;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            // No dejar RT/Texture HideAndDontSave vivos al entrar/salir de Play.
            if (state == PlayModeStateChange.ExitingEditMode
                || state == PlayModeStateChange.EnteredEditMode
                || state == PlayModeStateChange.ExitingPlayMode)
            {
                ReleaseCaptureCaches();
            }
        }

        public static void ReleaseCaptureCaches()
        {
            if (cachedRt != null)
            {
                cachedRt.Release();
                Object.DestroyImmediate(cachedRt);
                cachedRt = null;
            }

            if (cachedReadback != null)
            {
                Object.DestroyImmediate(cachedReadback);
                cachedReadback = null;
            }

            cachedKey = 0;
            cachedAt = 0;
            lastCaptureOk = false;
        }

        public static string LastCaptureError
        {
            get { return lastCaptureError; }
        }

        public static bool LastCaptureOk
        {
            get { return lastCaptureOk; }
        }

        /// <summary>UV axis-aligned (solo tests / diagnóstico).</summary>
        public static void MaskUvFromAxisAlignedLocals(
            float maskMinX,
            float maskMinY,
            float maskMaxX,
            float maskMaxY,
            float artPosX,
            float artPosY,
            float artScaleX,
            float artScaleY,
            float artRectMinX,
            float artRectMinY,
            float artRectW,
            float artRectH,
            out float uMin,
            out float vMin,
            out float uMax,
            out float vMax)
        {
            float sx = artScaleX == 0f ? 1f : artScaleX;
            float sy = artScaleY == 0f ? 1f : artScaleY;

            float MapU(float maskX)
            {
                float artLocalX = (maskX - artPosX) / sx;
                return (artLocalX - artRectMinX) / artRectW;
            }

            float MapV(float maskY)
            {
                float artLocalY = (maskY - artPosY) / sy;
                return (artLocalY - artRectMinY) / artRectH;
            }

            float u0 = MapU(maskMinX);
            float u1 = MapU(maskMaxX);
            float v0 = MapV(maskMinY);
            float v1 = MapV(maskMaxY);
            uMin = u0 < u1 ? u0 : u1;
            uMax = u0 < u1 ? u1 : u0;
            vMin = v0 < v1 ? v0 : v1;
            vMax = v0 < v1 ? v1 : v0;
        }

        public static int BuildCaptureCacheKey(CharacterPortraitMaskView view)
        {
            if (view == null || view.MaskRoot == null || view.ArtRect == null) return 0;
            RectTransform art = view.ArtRect;
            RectTransform mask = view.MaskRoot;
            unchecked
            {
                int key = 17;
                key = key * 31 + HashFloat(art.anchoredPosition.x);
                key = key * 31 + HashFloat(art.anchoredPosition.y);
                key = key * 31 + HashFloat(art.sizeDelta.x);
                key = key * 31 + HashFloat(art.sizeDelta.y);
                key = key * 31 + HashFloat(art.localScale.x);
                key = key * 31 + HashFloat(art.localScale.y);
                key = key * 31 + HashFloat(art.localEulerAngles.z);
                key = key * 31 + HashFloat(mask.rect.width);
                key = key * 31 + HashFloat(mask.rect.height);
                if (view.ArtImage != null && view.ArtImage.sprite != null)
                    key = key * 31 + view.ArtImage.sprite.GetHashCode();
                return key;
            }
        }

        private static int HashFloat(float v)
        {
            return Mathf.RoundToInt(v * 100f);
        }

        public static void Draw(Rect previewRect, CharacterPortraitMaskView view, Sprite art, Vector2 maskPixelSize)
        {
            EnsurePlayModeHook();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                GUI.Label(previewRect, "Previa pausada en Play", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            if (art == null)
            {
                GUI.Label(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            Rect maskBox = FitMaskBox(previewRect, maskPixelSize);
            lastCaptureOk = false;

            Texture2D captured = view != null ? CaptureMaskClone(view, 384) : null;
            if (captured != null)
            {
                lastCaptureOk = true;
                GUI.DrawTexture(maskBox, captured, ScaleMode.ScaleToFit, true);
                Handles.DrawSolidRectangleWithOutline(
                    maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
                return;
            }

            string err = string.IsNullOrEmpty(lastCaptureError)
                ? (view == null
                    ? "Sin Mask vivo: abrí MatchCanvas (Portrait) o SuperCaidaBanner.prefab (SuperCaida)."
                    : "No se pudo capturar el Mask. Revisá Art/sprite y tamaño del rect.")
                : lastCaptureError;
            GUI.Label(maskBox, err, EditorStyles.wordWrappedMiniLabel);
            Handles.DrawSolidRectangleWithOutline(
                maskBox, Color.clear, new Color(0.9f, 0.4f, 0.3f, 0.9f));
        }

        /// <summary>
        /// Clona Mask+Art a Canvas World Space + Camera dedicada → RenderTexture → Texture2D.
        /// </summary>
        public static Texture2D CaptureMaskClone(CharacterPortraitMaskView view, int resolution)
        {
            lastCaptureError = null;
            if (view == null || view.MaskRoot == null || view.ArtRect == null)
            {
                lastCaptureError = "Vista sin MaskRoot/ArtRect.";
                return null;
            }

            if (view.ArtImage == null || view.ArtImage.sprite == null)
            {
                lastCaptureError = "Art sin sprite.";
                return null;
            }

            int key = BuildCaptureCacheKey(view);
            double now = EditorApplication.timeSinceStartup;
            if (cachedReadback != null && cachedKey == key && now - cachedAt < 0.08)
                return cachedReadback;

            RectTransform srcMask = view.MaskRoot;
            RectTransform srcArt = view.ArtRect;
            Canvas.ForceUpdateCanvases();

            float maskW = Mathf.Abs(srcMask.rect.width);
            float maskH = Mathf.Abs(srcMask.rect.height);
            if (maskW < 1f || maskH < 1f)
            {
                lastCaptureError = "Máscara sin tamaño de rect (" + maskW + "×" + maskH + ").";
                return null;
            }

            int layer = ResolvePreviewLayer();
            GameObject camGo = null;
            GameObject canvasGo = null;
            Camera cam = null;
            try
            {
                camGo = EditorUtility.CreateGameObjectWithHideFlags(
                    "MalandroMaskPreviewCam",
                    HideFlags.HideAndDontSave,
                    typeof(Camera));
                camGo.layer = layer;
                cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f, 1f);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 50f;
                cam.enabled = false;
                cam.cullingMask = 1 << layer;
                cam.allowHDR = false;
                cam.allowMSAA = false;

                const float pxToWorld = 0.01f;
                float worldW = maskW * pxToWorld;
                float worldH = maskH * pxToWorld;
                cam.orthographicSize = worldH * 0.5f;
                cam.aspect = worldW / Mathf.Max(1e-4f, worldH);
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.transform.rotation = Quaternion.identity;

                canvasGo = EditorUtility.CreateGameObjectWithHideFlags(
                    "MalandroMaskPreviewCanvas",
                    HideFlags.HideAndDontSave,
                    typeof(RectTransform),
                    typeof(Canvas));
                canvasGo.layer = layer;
                Canvas canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                canvas.sortingOrder = 32000;

                RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
                canvasRt.sizeDelta = new Vector2(maskW, maskH);
                canvasRt.pivot = new Vector2(0.5f, 0.5f);
                canvasRt.anchorMin = canvasRt.anchorMax = new Vector2(0.5f, 0.5f);
                canvasRt.position = Vector3.zero;
                canvasRt.localScale = Vector3.one * pxToWorld;
                canvasRt.localRotation = Quaternion.identity;

                // Mask clone — tamaño exacto del rect fuente, pivot centro (clip UI = Scene).
                GameObject maskGo = new GameObject(
                    "PreviewMask",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Mask));
                maskGo.hideFlags = HideFlags.HideAndDontSave;
                maskGo.layer = layer;
                maskGo.transform.SetParent(canvasRt, false);

                RectTransform maskRt = maskGo.GetComponent<RectTransform>();
                maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
                maskRt.pivot = new Vector2(0.5f, 0.5f);
                maskRt.sizeDelta = new Vector2(maskW, maskH);
                maskRt.anchoredPosition = Vector2.zero;
                maskRt.localScale = Vector3.one;
                maskRt.localRotation = Quaternion.identity;
                maskRt.localPosition = Vector3.zero;

                Image maskImage = maskGo.GetComponent<Image>();
                maskImage.raycastTarget = false;
                maskImage.preserveAspect = false;
                maskImage.color = Color.white;
                if (view.MaskImage != null && view.MaskImage.sprite != null)
                {
                    maskImage.sprite = view.MaskImage.sprite;
                    maskImage.type = view.MaskImage.type;
                }
                else
                {
                    // Sprite blanco 1×1 para stencil rectangular.
                    maskImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                }

                Mask uiMask = maskGo.GetComponent<Mask>();
                uiMask.showMaskGraphic = false;

                GameObject artGo = new GameObject(
                    "PreviewArt",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                artGo.hideFlags = HideFlags.HideAndDontSave;
                artGo.layer = layer;
                artGo.transform.SetParent(maskRt, false);

                RectTransform artRt = artGo.GetComponent<RectTransform>();
                artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
                artRt.pivot = srcArt.pivot;
                artRt.sizeDelta = srcArt.sizeDelta;
                artRt.anchoredPosition = srcArt.anchoredPosition;
                artRt.localScale = srcArt.localScale;
                artRt.localRotation = srcArt.localRotation;

                Image artImage = artGo.GetComponent<Image>();
                artImage.sprite = view.ArtImage.sprite;
                artImage.color = view.ArtImage.color;
                artImage.type = Image.Type.Simple;
                artImage.preserveAspect = false;
                artImage.maskable = true;
                artImage.raycastTarget = false;
                if (view.ArtImage.material != null)
                    artImage.material = view.ArtImage.material;

                Canvas.ForceUpdateCanvases();

                int rw = Mathf.Max(8, resolution);
                int rh = Mathf.Max(8, Mathf.RoundToInt(resolution * (maskH / maskW)));
                EnsureRenderTexture(rw, rh);

                // La RT se asigna a la cámara y se usa en Render + ReadPixels (nada de variable muerta).
                cam.targetTexture = cachedRt;
                cam.Render();

                RenderTexture prevActive = RenderTexture.active;
                RenderTexture.active = cachedRt;
                EnsureReadback(rw, rh);
                cachedReadback.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
                cachedReadback.Apply(false, false);
                RenderTexture.active = prevActive;

                if (!HasVisiblePixels(cachedReadback))
                {
                    lastCaptureError = "Captura vacía tras cam.Render().";
                    return null;
                }

                cachedKey = key;
                cachedAt = now;
                return cachedReadback;
            }
            catch (System.Exception ex)
            {
                lastCaptureError = ex.GetType().Name + ": " + ex.Message;
                return null;
            }
            finally
            {
                if (cam != null)
                    cam.targetTexture = null;
                if (canvasGo != null)
                    Object.DestroyImmediate(canvasGo);
                if (camGo != null)
                    Object.DestroyImmediate(camGo);
            }
        }

        private static void EnsureRenderTexture(int rw, int rh)
        {
            if (cachedRt != null && (cachedRt.width != rw || cachedRt.height != rh))
            {
                cachedRt.Release();
                Object.DestroyImmediate(cachedRt);
                cachedRt = null;
            }

            if (cachedRt == null)
            {
                cachedRt = new RenderTexture(rw, rh, 24, RenderTextureFormat.ARGB32);
                cachedRt.antiAliasing = 1;
                cachedRt.hideFlags = HideFlags.HideAndDontSave;
                cachedRt.Create();
            }
        }

        private static void EnsureReadback(int rw, int rh)
        {
            if (cachedReadback != null
                && (cachedReadback.width != rw || cachedReadback.height != rh))
            {
                Object.DestroyImmediate(cachedReadback);
                cachedReadback = null;
            }

            if (cachedReadback == null)
            {
                cachedReadback = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                cachedReadback.hideFlags = HideFlags.HideAndDontSave;
                cachedReadback.filterMode = FilterMode.Bilinear;
            }
        }

        private static bool HasVisiblePixels(Texture2D tex)
        {
            if (tex == null) return false;
            Color32[] pixels = tex.GetPixels32();
            int step = Mathf.Max(1, pixels.Length / 256);
            for (int i = 0; i < pixels.Length; i += step)
            {
                if (pixels[i].a > 8)
                    return true;
            }

            int w = tex.width;
            int h = tex.height;
            return pixels[(h / 2) * w + (w / 2)].a > 8;
        }

        private static int ResolvePreviewLayer()
        {
            int layer = LayerMask.NameToLayer("Ignore Raycast");
            return layer >= 0 ? layer : 0;
        }

        private static Rect FitMaskBox(Rect previewRect, Vector2 maskPixelSize)
        {
            float maskW = Mathf.Max(1f, maskPixelSize.x);
            float maskH = Mathf.Max(1f, maskPixelSize.y);
            float maskAspect = maskW / maskH;
            float boxW = previewRect.width * 0.92f;
            float boxH = previewRect.height * 0.92f;
            if (boxW / boxH > maskAspect)
            {
                float w = boxH * maskAspect;
                return new Rect(previewRect.center.x - w * 0.5f, previewRect.center.y - boxH * 0.5f, w, boxH);
            }

            float h = boxW / maskAspect;
            return new Rect(previewRect.center.x - boxW * 0.5f, previewRect.center.y - h * 0.5f, boxW, h);
        }
    }
}
