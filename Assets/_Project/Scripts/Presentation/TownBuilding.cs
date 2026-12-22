using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>What opens when the player visits a building.</summary>
    public enum TownPlace
    {
        /// <summary>A crafter's workshop (see <see cref="TownBuilding.CrafterId"/>).</summary>
        Workshop,
        /// <summary>Heroes, their gear and talents.</summary>
        Barracks,
        /// <summary>Pick a battlefield and march out.</summary>
        Watchtower,
    }

    /// <summary>Marks a clickable building in <see cref="TownView"/>.</summary>
    public sealed class TownBuilding : MonoBehaviour
    {
        public TownPlace Place;
        /// <summary>The crafter who works here, or null.</summary>
        public string CrafterId;
        public string Title;
        public string Subtitle;
        /// <summary>Label height above the ground.</summary>
        public float LabelHeight;

        public Vector3 LabelPoint => transform.position + Vector3.up * LabelHeight;
    }
}
