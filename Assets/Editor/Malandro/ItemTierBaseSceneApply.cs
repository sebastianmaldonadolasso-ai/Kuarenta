using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Hard path: MatchCanvas → Powerup 0/1 → Item Mask/Tier Base.
    /// No depender solo de FindObjectsByType.
    /// </summary>
    public static class ItemTierBaseSceneApply
    {
        public const string MatchCanvasPrefabPath =
            "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";

        private static readonly string[] PowerupNames = { "Powerup 0", "Powerup 1" };

        /// <summary>
        /// Aplica sprite de rareza a TierBaseImage de Powerup 0/1 (Scene + Prefab Mode).
        /// </summary>
        public static int ApplyTier(ItemTier tier)
        {
            ItemTier t = ItemMath.ClampTier(tier);
            Sprite sprite = ResolveSpriteWithLog(t);
            if (sprite == null)
            {
                Debug.LogError(
                    "[Malandro] Tier Base FAIL: no sprite for " + t
                    + ". Check Assets/Items/base/" + ItemMath.TierBaseFileName(t)
                    + ".png and Resources/Malandro/ItemTierBaseLibrary.");
                return 0;
            }

            var images = new List<Image>(4);
            CollectPowerupTierBaseImages(images);

            if (images.Count == 0)
            {
                Debug.LogError(
                    "[Malandro] Tier Base FAIL: no Powerup 0/1 Tier Base found.\n"
                    + "Expected path: MatchCanvas/**/Powerup 0|1/Item Mask/Tier Base\n"
                    + "Open MalandroMatch (Scene) or MatchCanvas (Prefab Mode).");
                return 0;
            }

            for (int i = 0; i < images.Count; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                Undo.RecordObject(img, "Item Tier Base sprite");
                img.sprite = sprite;
                img.enabled = true;
                img.color = Color.white;
                img.raycastTarget = false;
                img.preserveAspect = true;
                if (!img.gameObject.activeSelf)
                    img.gameObject.SetActive(true);
                EditorUtility.SetDirty(img);
                PrefabUtility.RecordPrefabInstancePropertyModifications(img);

                ItemSlotView slot = img.GetComponentInParent<ItemSlotView>();
                if (slot != null)
                {
                    slot.TierBaseImage = img;
                    EditorUtility.SetDirty(slot);
                }
            }

            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();

            Debug.Log(
                "[Malandro] Tier Base OK → " + t
                + " sprite=" + sprite.name
                + " path=" + ItemTierBaseResolve.EditorAssetPath(t)
                + " applied=" + images.Count
                + " (Powerup 0/1 by hierarchy path)");
            return images.Count;
        }

        public static Sprite ResolveSpriteWithLog(ItemTier tier)
        {
            ItemTier t = ItemMath.ClampTier(tier);
            string path = ItemTierBaseResolve.EditorAssetPath(t);
            var sb = new StringBuilder();
            sb.Append("[Malandro] Tier sprite resolve ").Append(t).Append(":\n");

            Sprite fromFolder = ItemTierBaseResolve.LoadFromEditorFolder(t);
            sb.Append("  Assets/Items/base → ")
                .Append(fromFolder != null ? fromFolder.name : "NULL")
                .Append(" (").Append(path).Append(")\n");

            ItemTierBaseLibrary lib = ItemTierBaseLibrary.Load();
            Sprite fromLib = lib != null ? lib.Get(t) : null;
            sb.Append("  ItemTierBaseLibrary → ")
                .Append(lib == null ? "LIBRARY NULL" : (fromLib != null ? fromLib.name : "NULL"))
                .Append('\n');

            Sprite resolved = ItemTierBaseResolve.Resolve(t);
            sb.Append("  Resolve() → ")
                .Append(resolved != null ? resolved.name : "NULL");
            Debug.Log(sb.ToString());

            // Prefer folder sprite in editor so Azul/Gris always match disk files.
            if (fromFolder != null) return fromFolder;
            if (fromLib != null) return fromLib;
            return resolved;
        }

        public static void CollectPowerupTierBaseImages(List<Image> into)
        {
            if (into == null) return;
            var seen = new HashSet<EntityId>();

            // Prefab Mode MatchCanvas
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
                CollectFromRoot(stage.prefabContentsRoot.transform, into, seen);

            // Loaded scenes: any MatchCanvas
            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] == null) continue;
                    Transform match = FindDeepChild(roots[r].transform, "MatchCanvas");
                    if (match != null)
                        CollectFromRoot(match, into, seen);
                    else
                        CollectFromRoot(roots[r].transform, into, seen);
                }
            }
        }

        private static void CollectFromRoot(Transform root, List<Image> into, HashSet<EntityId> seen)
        {
            if (root == null) return;
            for (int p = 0; p < PowerupNames.Length; p++)
            {
                Transform powerup = FindDeepChild(root, PowerupNames[p]);
                if (powerup == null) continue;

                ItemSlotView view = powerup.GetComponent<ItemSlotView>();
                if (view != null)
                {
                    view.EnsureWired();
                    view.EnsureMaskHierarchyEditor();
                    view.EnsureWired();
                    // Drops scene-added duplicate Tier Bases that cover the wired one.
                    Image primary = view.ResolveTierBaseImage();
                    AddImage(into, seen, primary);
                }

                Transform mask = powerup.Find("Item Mask");
                if (mask == null) continue;
                for (int c = 0; c < mask.childCount; c++)
                {
                    Transform child = mask.GetChild(c);
                    if (child == null || child.name != "Tier Base") continue;
                    AddImage(into, seen, child.GetComponent<Image>());
                }
            }
        }

        private static void AddImage(List<Image> into, HashSet<EntityId> seen, Image img)
        {
            if (img == null) return;
            // Unity 6000.6+: GetInstanceID obsolete (CS0619) → GetEntityId.
            EntityId id = img.GetEntityId();
            if (!seen.Add(id)) return;
            into.Add(img);
        }

        private static Transform FindDeepChild(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepChild(root.GetChild(i), name);
                if (found != null) return found;
            }

            return null;
        }
    }
}
