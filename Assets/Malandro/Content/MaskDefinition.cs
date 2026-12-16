using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Content
{
    public enum MaskSourceKind
    {
        SpriteAlpha = 0,
        GeneratedRoundedRect = 1
    }

    /// <summary>
    /// Máscara reutilizable: PNG blanco+alpha o rectángulo redondeado generado (editable).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Mask Definition", fileName = "Mask")]
    public sealed class MaskDefinition : ScriptableObject
    {
        [Header("Fuente")]
        public MaskSourceKind SourceKind = MaskSourceKind.GeneratedRoundedRect;

        [Tooltip("PNG blanco con alpha (importado como Sprite). Usado si SourceKind = SpriteAlpha.")]
        public Sprite AlphaMaskSprite;

        [Header("Generado (rounded rect)")]
        [Min(8f)] public float GenWidth = 220f;
        [Min(8f)] public float GenHeight = 320f;
        [Min(0f)] public float GenCornerRadius = 28f;
        [Range(0.25f, 4f)] public float GenPixelsPerUnit = 1f;

        [Header("Caché generada (no editar a mano)")]
        [SerializeField] private Sprite generatedSprite;

        [System.NonSerialized] private Sprite runtimeSprite;
        [System.NonSerialized] private Texture2D runtimeTex;

#if UNITY_EDITOR
        /// <summary>Evita encolar el mismo rebuild varias veces desde OnValidate (Unity 6000.6+: EntityId).</summary>
        private static readonly HashSet<EntityId> PendingDeferredRebuildIds = new HashSet<EntityId>();
#endif

        public Sprite ResolvedMaskSprite
        {
            get
            {
                if (SourceKind == MaskSourceKind.SpriteAlpha && AlphaMaskSprite != null)
                    return AlphaMaskSprite;
                if (generatedSprite != null)
                    return generatedSprite;
                return EnsureGeneratedSprite();
            }
        }

        public Vector2 ResolvedSize
        {
            get
            {
                Sprite s = ResolvedMaskSprite;
                if (s != null) return s.rect.size;
                return new Vector2(GenWidth, GenHeight);
            }
        }

        /// <summary>
        /// API siempre presente en el DLL (Editor la llama). En player es no-op /
        /// solo cache runtime; persistencia AssetDatabase queda bajo UNITY_EDITOR.
        /// </summary>
        public void RebuildGeneratedSprite()
        {
            RebuildGeneratedSprite(persistAsSubAsset: true);
        }

        public void RebuildGeneratedSprite(bool persistAsSubAsset)
        {
            ClearRuntimeCache();
            int w = Mathf.Max(8, Mathf.RoundToInt(GenWidth));
            int h = Mathf.Max(8, Mathf.RoundToInt(GenHeight));
            float r = Mathf.Clamp(GenCornerRadius, 0f, Mathf.Min(w, h) * 0.5f);

            Texture2D tex = BuildTexture(w, h, r);
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                Mathf.Max(0.01f, 100f * GenPixelsPerUnit));
            sprite.name = name + "_Sprite";

#if UNITY_EDITOR
            // AddObjectToAsset está prohibido en import workers / mientras isUpdating.
            bool mayPersist = persistAsSubAsset && MaskDefinitionPersistRules.MayPersistSubAsset(
                AssetDatabase.IsAssetImportWorkerProcess(),
                EditorApplication.isUpdating,
                EditorApplication.isCompiling);

            if (mayPersist)
            {
                string path = AssetDatabase.GetAssetPath(this);
                if (!string.IsNullOrEmpty(path))
                {
                    tex.hideFlags = HideFlags.None;
                    Object[] existing = AssetDatabase.LoadAllAssetsAtPath(path);
                    for (int i = 0; i < existing.Length; i++)
                    {
                        Object o = existing[i];
                        if (o == null || o == this) continue;
                        if (o is Texture2D || o is Sprite)
                            AssetDatabase.RemoveObjectFromAsset(o);
                    }

                    AssetDatabase.AddObjectToAsset(tex, this);
                    AssetDatabase.AddObjectToAsset(sprite, this);
                    generatedSprite = sprite;
                    EditorUtility.SetDirty(this);
                    return;
                }
            }

            // Import / updating: solo caché en memoria (sin AddObjectToAsset).
            tex.hideFlags = HideFlags.HideAndDontSave;
            runtimeTex = tex;
            runtimeSprite = sprite;
            generatedSprite = sprite;
            if (mayPersist)
                EditorUtility.SetDirty(this);
#else
            // Player: solo cache en memoria (ResolvedMaskSprite usa EnsureGeneratedSprite).
            if (runtimeTex != null)
                Destroy(runtimeTex);
            if (runtimeSprite != null)
                Destroy(runtimeSprite);
            runtimeTex = tex;
            runtimeSprite = sprite;
            generatedSprite = sprite;
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Nunca AddObjectToAsset aquí: OnValidate corre durante import (Worker2).
            // Diferir a delayCall / después de que termine el refresh.
            if (SourceKind != MaskSourceKind.GeneratedRoundedRect)
                return;
            if (!NeedsGeneratedRebuild())
                return;
            // Import worker: no persistir ni encolar (el editor principal revalida al terminar).
            if (AssetDatabase.IsAssetImportWorkerProcess())
                return;
            ScheduleDeferredGeneratedRebuild();
        }

        private bool NeedsGeneratedRebuild()
        {
            return generatedSprite == null
                || generatedSprite.rect.width != Mathf.RoundToInt(GenWidth)
                || generatedSprite.rect.height != Mathf.RoundToInt(GenHeight);
        }

        private void ScheduleDeferredGeneratedRebuild()
        {
            EntityId id = GetEntityId();
            if (!PendingDeferredRebuildIds.Add(id))
                return;

            EditorApplication.delayCall += DeferredGeneratedRebuildCallback;
        }

        private void DeferredGeneratedRebuildCallback()
        {
            EntityId id = GetEntityId();
            PendingDeferredRebuildIds.Remove(id);

            if (this == null)
                return;

            // Todavía importando/compiling: re-encolar; no persistir aún.
            if (AssetDatabase.IsAssetImportWorkerProcess()
                || EditorApplication.isUpdating
                || EditorApplication.isCompiling)
            {
                ScheduleDeferredGeneratedRebuild();
                return;
            }

            if (SourceKind != MaskSourceKind.GeneratedRoundedRect)
                return;
            if (!NeedsGeneratedRebuild())
                return;

            RebuildGeneratedSprite(persistAsSubAsset: true);
        }
#endif

        private Sprite EnsureGeneratedSprite()
        {
            if (SourceKind != MaskSourceKind.GeneratedRoundedRect)
                return AlphaMaskSprite;
            if (runtimeSprite != null)
                return runtimeSprite;

            int w = Mathf.Max(8, Mathf.RoundToInt(GenWidth));
            int h = Mathf.Max(8, Mathf.RoundToInt(GenHeight));
            float r = Mathf.Clamp(GenCornerRadius, 0f, Mathf.Min(w, h) * 0.5f);
            runtimeTex = BuildTexture(w, h, r);
            runtimeSprite = Sprite.Create(
                runtimeTex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                Mathf.Max(0.01f, 100f * GenPixelsPerUnit));
            runtimeSprite.name = name + "_RuntimeSprite";
            return runtimeSprite;
        }

        private void ClearRuntimeCache()
        {
            runtimeSprite = null;
            runtimeTex = null;
        }

        private Texture2D BuildTexture(int w, int h, float radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name + "_GenMask";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSaveInEditor;

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 solid = new Color32(255, 255, 255, 255);
            var pixels = new Color32[w * h];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (InsideRoundedRect(x + 0.5f, y + 0.5f, w, h, radius))
                        pixels[y * w + x] = solid;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static bool InsideRoundedRect(float x, float y, float w, float h, float radius)
        {
            if (radius <= 0.01f)
                return x >= 0 && y >= 0 && x <= w && y <= h;

            float cx = Mathf.Clamp(x, radius, w - radius);
            float cy = Mathf.Clamp(y, radius, h - radius);
            if (x >= radius && x <= w - radius && y >= 0 && y <= h) return true;
            if (y >= radius && y <= h - radius && x >= 0 && x <= w) return true;
            float dx = x - cx;
            float dy = y - cy;
            return (dx * dx + dy * dy) <= radius * radius;
        }
    }
}
