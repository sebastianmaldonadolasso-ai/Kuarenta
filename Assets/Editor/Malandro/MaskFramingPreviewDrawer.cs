using Malandro.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Previa de máscara idéntica a Scene: UV por GetWorldCorners / InverseTransformPoint,
    /// o blit por cámara a RenderTexture (misma cadena de transforms UI).
    /// </summary>
    public static class MaskFramingPreviewDrawer
    {
        private static RenderTexture cachedRt;
        private static Texture2D cachedReadback;
        private static int cachedKey;
        private static double cachedAt;

        /// <summary>
        /// UV de la ventana de máscara en espacio del sprite Art (0..1 sobre sprite.rect),
        /// usando corners mundo → Art.InverseTransformPoint (replica Scene).
        /// </summary>
        public static bool TryGetMaskUvInArt(
            RectTransform maskRt,
            RectTransform artRt,
            out float uMin,
            out float vMin,
            out float uMax,
            out float vMax)
        {
            uMin = vMin = 0f;
            uMax = vMax = 1f;
            if (maskRt == null || artRt == null) return false;

            Canvas.ForceUpdateCanvases();
            Vector3[] maskCorners = new Vector3[4];
            maskRt.GetWorldCorners(maskCorners);

            Rect artRect = artRt.rect;
            if (artRect.width < 0.01f || artRect.height < 0.01f) return false;

            float minU = 1f;
            float minV = 1f;
            float maxU = 0f;
            float maxV = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = artRt.InverseTransformPoint(maskCorners[i]);
                float u = (local.x - artRect.xMin) / artRect.width;
                float v = (local.y - artRect.yMin) / artRect.height;
                if (u < minU) minU = u;
                if (v < minV) minV = v;
                if (u > maxU) maxU = u;
                if (v > maxV) maxV = v;
            }

            uMin = minU;
            vMin = minV;
            uMax = maxU;
            vMax = maxV;
            return maxU > minU && maxV > minV;
        }

        /// <summary>
        /// Math pura equivalente a InverseTransformPoint con padre sin rotación:
        /// artLocal = (maskLocal - artPos) / artScale.
        /// </summary>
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

        public static void Draw(
            Rect previewRect,
            CharacterPortraitMaskView view,
            Sprite art,
            Sprite maskOverlay,
            Vector2 fallbackMaskSize,
            float fallbackSizeW,
            float fallbackSizeH,
            float fallbackPosX,
            float fallbackPosY,
            float fallbackSx,
            float fallbackSy,
            float fallbackRot)
        {
            if (art == null)
            {
                GUI.Label(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            Rect maskBox = FitMaskBox(previewRect, fallbackMaskSize);

            // 1) Preferí blit real de la máscara en Scene (idéntico por construcción).
            if (view != null && TryDrawCaptured(maskBox, view))
            {
                DrawMaskOverlay(maskBox, maskOverlay);
                Handles.DrawSolidRectangleWithOutline(
                    maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
                return;
            }

            // 2) UV por world corners del Art/Mask vivos.
            if (view != null
                && view.MaskRoot != null
                && view.ArtRect != null
                && TryGetMaskUvInArt(view.MaskRoot, view.ArtRect, out float uMin, out float vMin, out float uMax, out float vMax))
            {
                DrawSpriteUvWindow(maskBox, art, uMin, vMin, uMax, vMax, fallbackSx < 0f, fallbackSy < 0f);
                DrawMaskOverlay(maskBox, maskOverlay);
                Handles.DrawSolidRectangleWithOutline(
                    maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
                return;
            }

            // 3) Fallback: UV axis-aligned desde layout (mismo math que InverseTransformPoint).
            float maskW = Mathf.Max(1f, fallbackMaskSize.x);
            float maskH = Mathf.Max(1f, fallbackMaskSize.y);
            float artW = Mathf.Max(0.01f, fallbackSizeW);
            float artH = Mathf.Max(0.01f, fallbackSizeH);
            MaskUvFromAxisAlignedLocals(
                -maskW * 0.5f, -maskH * 0.5f, maskW * 0.5f, maskH * 0.5f,
                fallbackPosX, fallbackPosY, fallbackSx, fallbackSy,
                -artW * 0.5f, -artH * 0.5f, artW, artH,
                out uMin, out vMin, out uMax, out vMax);
            DrawSpriteUvWindow(maskBox, art, uMin, vMin, uMax, vMax, fallbackSx < 0f, fallbackSy < 0f);
            DrawMaskOverlay(maskBox, maskOverlay);
            Handles.DrawSolidRectangleWithOutline(
                maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
        }

        private static bool TryDrawCaptured(Rect maskBox, CharacterPortraitMaskView view)
        {
            Texture2D tex = CaptureMask(view, 256);
            if (tex == null) return false;
            GUI.DrawTexture(maskBox, tex, ScaleMode.ScaleToFit, true);
            return true;
        }

        /// <summary>
        /// Renderiza el RectTransform de la máscara con cámara ortho (World Space temporal).
        /// </summary>
        public static Texture2D CaptureMask(CharacterPortraitMaskView view, int resolution)
        {
            if (view == null || view.MaskRoot == null) return null;
            RectTransform maskRt = view.MaskRoot;
            Canvas canvas = maskRt.GetComponentInParent<Canvas>();
            if (canvas == null) return null;

            int key = (view.MaskRoot != null ? view.MaskRoot.GetHashCode() : 0)
                      ^ (view.ArtRect != null ? view.ArtRect.GetHashCode() : 0);
            double now = EditorApplication.timeSinceStartup;
            if (cachedReadback != null && cachedKey == key && now - cachedAt < 0.05)
                return cachedReadback;

            Canvas.ForceUpdateCanvases();
            Vector3[] corners = new Vector3[4];
            maskRt.GetWorldCorners(corners);
            Vector3 bl = corners[0];
            Vector3 tl = corners[1];
            Vector3 tr = corners[2];
            float worldH = Vector3.Distance(bl, tl);
            float worldW = Vector3.Distance(tl, tr);
            if (worldW < 1e-4f || worldH < 1e-4f) return null;

            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            Vector3 prevScale = canvas.transform.localScale;
            bool touchedCanvas = false;

            GameObject camGo = null;
            Camera cam = null;
            RenderTexture rt = null;
            try
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    // Overlay no se ve con Camera.Render: pasar a World Space solo para el blit.
                    canvas.renderMode = RenderMode.WorldSpace;
                    touchedCanvas = true;
                    maskRt.GetWorldCorners(corners);
                    bl = corners[0];
                    tl = corners[1];
                    tr = corners[2];
                    worldH = Vector3.Distance(bl, tl);
                    worldW = Vector3.Distance(tl, tr);
                }

                Vector3 center = (corners[0] + corners[2]) * 0.5f;
                Vector3 forward = Vector3.Cross(
                    (corners[1] - corners[0]).normalized,
                    (corners[3] - corners[0]).normalized);
                if (forward.sqrMagnitude < 1e-6f)
                    forward = -canvas.transform.forward;
                forward.Normalize();
                Vector3 up = (corners[1] - corners[0]).normalized;

                camGo = EditorUtility.CreateGameObjectWithHideFlags(
                    "MalandroMaskPreviewCam",
                    HideFlags.HideAndDontSave,
                    typeof(Camera));
                cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = worldH * 0.5f;
                cam.aspect = worldW / Mathf.Max(1e-4f, worldH);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 500f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f, 1f);
                cam.enabled = false;
                cam.transform.position = center - forward * 5f;
                cam.transform.rotation = Quaternion.LookRotation(forward, up);

                if (canvas.renderMode != RenderMode.WorldSpace && canvas.worldCamera == null)
                    canvas.worldCamera = cam;

                int rw = resolution;
                int rh = Mathf.Max(1, Mathf.RoundToInt(resolution * (worldH / worldW)));
                if (cachedRt != null && (cachedRt.width != rw || cachedRt.height != rh))
                {
                    cachedRt.Release();
                    Object.DestroyImmediate(cachedRt);
                    cachedRt = null;
                }

                if (cachedRt == null)
                {
                    cachedRt = new RenderTexture(rw, rh, 16, RenderTextureFormat.ARGB32);
                    cachedRt.hideFlags = HideFlags.HideAndDontSave;
                }

                cam.targetTexture = cachedRt;
                cam.Render();

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = cachedRt;
                if (cachedReadback == null
                    || cachedReadback.width != rw
                    || cachedReadback.height != rh)
                {
                    if (cachedReadback != null)
                        Object.DestroyImmediate(cachedReadback);
                    cachedReadback = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                    cachedReadback.hideFlags = HideFlags.HideAndDontSave;
                }

                cachedReadback.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
                cachedReadback.Apply(false, false);
                RenderTexture.active = prev;

                cachedKey = key;
                cachedAt = now;
                return cachedReadback;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (cam != null)
                    cam.targetTexture = null;
                if (camGo != null)
                    Object.DestroyImmediate(camGo);
                if (touchedCanvas)
                {
                    canvas.renderMode = prevMode;
                    canvas.worldCamera = prevCam;
                    canvas.transform.localScale = prevScale;
                }
            }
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

        private static void DrawSpriteUvWindow(
            Rect dest,
            Sprite sprite,
            float uMin,
            float vMin,
            float uMax,
            float vMax,
            bool flipH,
            bool flipV)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect tr = sprite.textureRect;
            float texW = sprite.texture.width;
            float texH = sprite.texture.height;
            // u/v están en espacio sprite.rect (0..1 del mesh del sprite).
            float su0 = (tr.x + tr.width * uMin) / texW;
            float su1 = (tr.x + tr.width * uMax) / texW;
            float sv0 = (tr.y + tr.height * vMin) / texH;
            float sv1 = (tr.y + tr.height * vMax) / texH;
            if (flipH)
            {
                float t = su0;
                su0 = su1;
                su1 = t;
            }

            if (flipV)
            {
                float t = sv0;
                sv0 = sv1;
                sv1 = t;
            }

            GUI.DrawTextureWithTexCoords(
                dest,
                sprite.texture,
                new Rect(su0, sv0, su1 - su0, sv1 - sv0),
                true);
        }

        private static void DrawMaskOverlay(Rect maskBox, Sprite maskSprite)
        {
            if (maskSprite == null || maskSprite.texture == null) return;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.28f);
            Rect tr = maskSprite.textureRect;
            float u = tr.x / maskSprite.texture.width;
            float v = tr.y / maskSprite.texture.height;
            float uw = tr.width / maskSprite.texture.width;
            float vh = tr.height / maskSprite.texture.height;
            GUI.DrawTextureWithTexCoords(maskBox, maskSprite.texture, new Rect(u, v, uw, vh), true);
            GUI.color = prev;
        }
    }
}
