using EmberCovenant.Combat;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>Marks a collider as part of a map tile, so a raycast can find the tile.</summary>
    public sealed class TileView : MonoBehaviour
    {
        public GridPos Position { get; set; }
    }
}
