using EmberCovenant.Combat;
using UnityEngine;
using Terrain = EmberCovenant.Combat.Terrain;

namespace EmberCovenant.Presentation
{
    /// <summary>Placeholder colors, matched to the browser prototype where it had one.</summary>
    public static class Palette
    {
        public static readonly Color Background = Hex("#1b2230");

        public static readonly Color Ground = Hex("#7d8c5a");
        public static readonly Color Water = Hex("#3d79a8");
        public static readonly Color TallGrass = Hex("#4f7d3a");
        public static readonly Color Rock = Hex("#7a7672");
        public static readonly Color Vent = Hex("#5a3a30");
        public static readonly Color VentGlow = Hex("#ff8a3d");
        public static readonly Color Cliff = Hex("#5b5146");
        public static readonly Color DeepWater = Hex("#24557d");
        public static readonly Color Foam = Hex("#dff1ff");
        public static readonly Color Floor = Hex("#8a6a48");
        public static readonly Color Wall = Hex("#6e5a44");
        public static readonly Color Fence = Hex("#8b7355");
        public static readonly Color Bridge = Hex("#9a7a52");
        public static readonly Color Trunk = Hex("#5a4632");
        public static readonly Color Canopy = Hex("#3f6b3a");

        public static readonly Color MoveHighlight = Hex("#4aa3ff");
        public static readonly Color TargetHighlight = Hex("#ff9a3d");
        public static readonly Color RangeHighlight = Hex("#a8dcff");
        public static readonly Color BlockedHighlight = Hex("#3a2448");
        public static readonly Color AreaHighlight = Hex("#ff4f3a");
        public static readonly Color FacingHighlight = Hex("#ffd25a");
        public static readonly Color ActiveHighlight = Hex("#ffd25a");

        public static readonly Color HeroRing = Hex("#4aa3ff");
        public static readonly Color EnemyRing = Hex("#ff5a4a");
        public static readonly Color Nose = Hex("#ffd25a");
        public static readonly Color Ember = Hex("#ffb36b");
        public static readonly Color Shield = Hex("#c9d6e8");

        public static readonly Color Damage = Hex("#ff6b5a");
        public static readonly Color Heal = Hex("#6be08a");
        public static readonly Color Miss = Hex("#d8d8d8");
        public static readonly Color Gold = Hex("#ffd25a");
        public static readonly Color AllyText = Hex("#8fd0ff");
        public static readonly Color FoeText = Hex("#ff9a8a");

        public static Color ForTerrain(Terrain t)
        {
            switch (t)
            {
                case Terrain.Water: return Water;
                case Terrain.TallGrass: return TallGrass;
                case Terrain.Rock: return Rock;
                case Terrain.EmberVent: return Vent;
                case Terrain.DeepWater: return DeepWater;
                case Terrain.Floor: return Floor;
                case Terrain.Wall: return Wall;
                case Terrain.Bridge: return Bridge;
                default: return Ground; // ground, fence and tree tiles show grass under the prop
            }
        }

        /// <summary>Body color per class id. Unknown ids get a neutral grey.</summary>
        public static Color ForClass(string classId)
        {
            switch (classId)
            {
                case "warrior": return Hex("#8fb0d6");
                case "priest": return Hex("#efe4c4");
                case "mage": return Hex("#8c7ff0");
                case "rogue": return Hex("#55b39a");
                case "brute": return Hex("#5a4a44");
                case "husk": return Hex("#6a605c");
                case "hound": return Hex("#3e3532");
                case "archer": return Hex("#4d4643");
                case "wisp": return Hex("#ff9a4a");
                default: return Color.grey;
            }
        }

        public static string ToHtml(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
