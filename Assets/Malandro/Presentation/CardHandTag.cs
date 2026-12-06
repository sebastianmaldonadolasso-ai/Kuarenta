using System;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>Marca una carta de mano interactiva con su Id de simulación.</summary>
    public sealed class CardHandTag : MonoBehaviour
    {
        [NonSerialized] public Guid CardId;
    }
}
