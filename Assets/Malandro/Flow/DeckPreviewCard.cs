using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Carta de vista previa en SeleccionDeck. Frente y reverso son Images de escena.
    /// Un clic muestra el reverso; otro clic vuelve al frente.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class DeckPreviewCard : MonoBehaviour
    {
        [Tooltip("Image del frente. Si queda vacía, se busca Front en los hijos.")]
        public Image Front;

        [Tooltip("Image del reverso. Si queda vacía, se busca Back en los hijos.")]
        public Image Back;

        [Tooltip("Button de este objeto. Si queda vacío, se usa el Button del mismo GameObject.")]
        public Button Button;

        [Tooltip("True muestra el reverso.")]
        public bool ShowingBack;

        private void OnEnable()
        {
            Bind();
            ApplyFace();
        }

        private void OnDisable()
        {
            if (Button != null)
                Button.onClick.RemoveListener(Toggle);
        }

        private void OnValidate()
        {
            ApplyFace();
        }

        public void ShowSprites(Sprite front, Sprite back)
        {
            EnsureImages();
            if (Front != null)
            {
                Front.sprite = front;
                Front.enabled = true;
                Front.preserveAspect = true;
            }

            if (Back != null)
            {
                Back.sprite = back;
                Back.enabled = true;
                Back.preserveAspect = true;
            }

            ApplyFace();
        }

        public void Toggle()
        {
            ShowingBack = !ShowingBack;
            ApplyFace();
        }

        public void ApplyFace()
        {
            EnsureImages();
            if (Front != null && Front.gameObject.activeSelf == ShowingBack)
                Front.gameObject.SetActive(!ShowingBack);
            if (Back != null && Back.gameObject.activeSelf != ShowingBack)
                Back.gameObject.SetActive(ShowingBack);
        }

        private void Bind()
        {
            if (Button == null)
                Button = GetComponent<Button>();
            if (Button == null) return;
            Button.onClick.RemoveListener(Toggle);
            Button.onClick.AddListener(Toggle);
        }

        private void EnsureImages()
        {
            if (Front == null)
            {
                Transform child = transform.Find("Front");
                if (child != null) Front = child.GetComponent<Image>();
            }

            if (Back == null)
            {
                Transform child = transform.Find("Back");
                if (child != null) Back = child.GetComponent<Image>();
            }
        }
    }
}
