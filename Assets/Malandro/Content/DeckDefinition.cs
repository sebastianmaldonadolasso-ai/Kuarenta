using UnityEngine;
using Malandro.Presentation;

namespace Malandro.Content
{
    /// <summary>
    /// Datos visibles de un mazo. Nombre, descripción, historia, dificultad,
    /// miniatura y arte se editan en este asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Deck Definition", fileName = "Deck")]
    public sealed class DeckDefinition : ScriptableObject
    {
        [Tooltip("Id de reglas y arte: aurora, gallo, …")]
        public string DeckId;

        [Header("Nombre (4 idiomas)")]
        public LocalizedText4 Name = new LocalizedText4();

        [Header("Descripción (4 idiomas)")]
        [Tooltip("Descripción que se muestra en SeleccionDeck.")]
        public LocalizedText4 Description = new LocalizedText4();

        [Header("Historia (4 idiomas)")]
        public LocalizedText4 History = new LocalizedText4();

        [Header("Dificultad")]
        [Range(1, 5)]
        [Tooltip("Cantidad de estrellas en SeleccionDeck. De 1 a 5.")]
        public int Difficulty = 1;

        [Header("Miniatura")]
        [Tooltip("Miniatura cuando el mazo está desbloqueado.")]
        public Sprite Thumbnail;

        [Tooltip("Miniatura cuando el mazo está bloqueado. Vacío = usa la miniatura bloqueada de la pantalla.")]
        public Sprite LockedThumbnail;

        [Tooltip("Si está apagado, el mazo se ve bloqueado y Continuar no lo confirma.")]
        public bool Unlocked;

        [Header("Arte de cartas")]
        [Tooltip("Reverso de este mazo. Vacío = usa el reverso del catálogo.")]
        public Sprite CardBack;

        [Tooltip("Caras de este mazo. Vacío = usa CardArtLibrary global.")]
        public CardArtLibrary Faces;

        [Header("Caja del popup versus")]
        [Tooltip("Imagen de la caja en el popup de versus. Vacío = el popup no muestra caja.")]
        public Sprite BoxArt;

        public string ResolvedDisplayName
        {
            get
            {
                if (Name != null)
                {
                    string named = Name.ResolveSpanishOrAny();
                    if (!string.IsNullOrWhiteSpace(named)) return named;
                }

                return string.IsNullOrWhiteSpace(DeckId) ? name : DeckId;
            }
        }

        /// <summary>Texto de juego escrito en la ficha. Vacío si todavía no hay descripción.</summary>
        public string ResolvedGameplayText
        {
            get
            {
                if (Description == null) return string.Empty;
                string text = Description.ResolveSpanishOrAny();
                return string.IsNullOrWhiteSpace(text) ? string.Empty : text;
            }
        }
    }
}
