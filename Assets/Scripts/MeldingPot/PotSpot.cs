using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// Marks the rectangle in the Preparing UI where the small pot sits.
    /// PotView finds it by itself, so moving or resizing this rectangle moves the pot.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PotSpot : MonoBehaviour
    {
    }
}
