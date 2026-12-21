using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Tooltip de amuleto. Objeto de escena editable: se mueve y redimensiona en el Inspector.
    /// En Play se muestra junto al slot equipado al pasar el cursor.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AmuletTooltipView : MonoBehaviour
    {
        public RectTransform Root;
        public Image BackgroundImage;
        public Text Label;
        [Tooltip("Desplazamiento desde el borde derecho del slot hover. Editable en Inspector.")]
        public Vector2 BesideOffset = new Vector2(24f, 0f);

        private bool showing;

        private void OnEnable()
        {
            EnsureWired();
            if (Application.isPlaying)
            {
                if (!showing)
                    Hide();
            }
            else
                ShowEditorPreview();
        }

        public void Show(ItemDefinition item, RectTransform beside)
        {
            if (item == null)
            {
                Hide();
                return;
            }

            EnsureWired();
            showing = true;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (Label != null)
            {
                string text = item.ResolvedCodexDescription;
                if (string.IsNullOrWhiteSpace(text))
                    text = item.ResolvedDisplayName;
                Label.text = text ?? string.Empty;
                Label.raycastTarget = false;
            }

            if (BackgroundImage != null)
                BackgroundImage.raycastTarget = false;

            if (beside != null)
                PlaceBeside(beside);

            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            showing = false;
            if (!Application.isPlaying) return;
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        public void ShowEditorPreview()
        {
            if (Application.isPlaying) return;
            EnsureWired();
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            ItemDefinition item = FindFirstEquippedLocalAmulet();
            if (Label == null) return;
            if (item == null)
            {
                Label.text = string.Empty;
                return;
            }

            string text = item.ResolvedCodexDescription;
            if (string.IsNullOrWhiteSpace(text))
                text = item.ResolvedDisplayName;
            Label.text = text ?? string.Empty;
        }

        public void EnsureWired()
        {
            if (Root == null)
                Root = transform as RectTransform;
            if (BackgroundImage == null)
                BackgroundImage = GetComponent<Image>();
            if (Label == null)
            {
                Transform label = transform.Find("Label");
                if (label != null) Label = label.GetComponent<Text>();
            }
        }

        private void PlaceBeside(RectTransform slot)
        {
            RectTransform tip = Root != null ? Root : transform as RectTransform;
            RectTransform parent = tip != null ? tip.parent as RectTransform : null;
            if (tip == null || parent == null || slot == null) return;

            Vector3[] corners = new Vector3[4];
            slot.GetWorldCorners(corners);
            Vector3 rightCenter = (corners[2] + corners[3]) * 0.5f;
            Vector3 local = parent.InverseTransformPoint(rightCenter);
            local.x += BesideOffset.x + tip.rect.width * tip.pivot.x;
            local.y += BesideOffset.y + tip.rect.height * (tip.pivot.y - 0.5f);

            float tipRight = local.x + tip.rect.width * (1f - tip.pivot.x);
            if (tipRight > parent.rect.xMax)
            {
                Vector3 leftCenter = (corners[0] + corners[1]) * 0.5f;
                local = parent.InverseTransformPoint(leftCenter);
                local.x -= BesideOffset.x + tip.rect.width * (1f - tip.pivot.x);
                local.y += BesideOffset.y + tip.rect.height * (tip.pivot.y - 0.5f);
            }

            tip.localPosition = new Vector3(local.x, local.y, tip.localPosition.z);
        }

        private static ItemDefinition FindFirstEquippedLocalAmulet()
        {
            AmuletSlotView[] views = FindObjectsByType<AmuletSlotView>(
                FindObjectsInactive.Include);
            ItemDefinition best = null;
            int bestIndex = int.MaxValue;
            for (int i = 0; i < views.Length; i++)
            {
                AmuletSlotView view = views[i];
                if (view == null || view.RivalSide) continue;
                ItemDefinition item = view.EquippedItem();
                if (item == null) continue;
                if (view.SlotIndex < bestIndex)
                {
                    bestIndex = view.SlotIndex;
                    best = item;
                }
            }

            return best;
        }
    }
}
