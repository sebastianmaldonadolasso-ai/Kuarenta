using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Tooltip de amuleto. Objeto de escena editable: se mueve y redimensiona en el Inspector.
    /// En Play se muestra junto al slot equipado al pasar el cursor. También sirve a los ítems.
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
        [Tooltip("Ítems: distancia mínima entre el tooltip y los bordes superior e inferior de la pantalla.")]
        [Min(0f)] public float ItemScreenMargin = 24f;
        [Tooltip("Ítems: agranda el alto del tooltip cuando el texto no cabe. Si cabe, conserva el tamaño del Inspector.")]
        public bool ItemGrowToFitText = true;

        private bool showing;
        private Object owner;
        private float extraHeight;
        private bool labelGrew;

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
            ShowFor(item, beside, null);
        }

        /// <summary>Mismo tooltip para un ítem: queda dentro de la pantalla y crece si el texto no cabe.</summary>
        public void ShowForItem(ItemDefinition item, RectTransform beside, Object slot)
        {
            ShowFor(item, beside, slot);
        }

        /// <summary>Oculta solo si el tooltip sigue siendo de ese slot.</summary>
        public void HideFor(Object slot)
        {
            if (showing && owner == slot)
                Hide();
        }

        private void ShowFor(ItemDefinition item, RectTransform beside, Object slot)
        {
            if (item == null)
            {
                Hide();
                return;
            }

            EnsureWired();
            showing = true;
            owner = slot;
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

            FitHeight(slot != null && ItemGrowToFitText);

            if (beside != null)
            {
                PlaceBeside(beside);
                if (slot != null)
                    KeepInsideVertically();
            }

            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            showing = false;
            owner = null;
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

        private void FitHeight(bool grow)
        {
            RectTransform tip = Root != null ? Root : transform as RectTransform;
            if (tip == null || Label == null) return;
            RectTransform label = Label.rectTransform;

            if (extraHeight > 0f)
            {
                tip.sizeDelta -= new Vector2(0f, extraHeight);
                if (labelGrew) label.sizeDelta -= new Vector2(0f, extraHeight);
                extraHeight = 0f;
                labelGrew = false;
            }

            if (!grow || Label.resizeTextForBestFit) return;
            extraHeight = ItemHoverMath.ExtraHeight(Mathf.Ceil(Label.preferredHeight), label.rect.height);
            if (extraHeight <= 0f) return;

            tip.sizeDelta += new Vector2(0f, extraHeight);
            labelGrew = label != tip && Mathf.Approximately(label.anchorMin.y, label.anchorMax.y);
            if (labelGrew) label.sizeDelta += new Vector2(0f, extraHeight);
        }

        private void KeepInsideVertically()
        {
            RectTransform tip = Root != null ? Root : transform as RectTransform;
            RectTransform parent = tip != null ? tip.parent as RectTransform : null;
            if (parent == null) return;

            float scale = Mathf.Abs(tip.localScale.y);
            Vector3 local = tip.localPosition;
            local.y += ItemHoverMath.KeepInside(
                local.y + tip.rect.yMin * scale,
                tip.rect.height * scale,
                parent.rect.yMin + ItemScreenMargin,
                parent.rect.yMax - ItemScreenMargin);
            tip.localPosition = local;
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
