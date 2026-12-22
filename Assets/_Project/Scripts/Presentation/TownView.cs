using System.Collections.Generic;
using EmberCovenant.Combat.Content;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// Lanternfall as a small diorama of primitives: buildings around a plaza with the Hearth in the
    /// middle, and each crafter standing outside their workshop. Placeholder art; it only shows places
    /// and marks what can be clicked (<see cref="TownBuilding"/>).
    /// </summary>
    public sealed class TownView : MonoBehaviour
    {
        private static readonly Color Stone = Palette.Hex("#8d8a84");
        private static readonly Color Path = Palette.Hex("#a08c6a");
        private static readonly Color Plaster = Palette.Hex("#c9b896");
        private static readonly Color Timber = Palette.Hex("#6b4f38");
        private static readonly Color Lantern = Palette.Hex("#ffcf7a");

        private readonly List<TownBuilding> _buildings = new List<TownBuilding>();

        public IReadOnlyList<TownBuilding> Buildings => _buildings;
        public Vector3 Center => transform.position + new Vector3(0.6f, 1.2f, 0.6f);

        public static TownView Create(Transform parent)
        {
            var go = new GameObject("Lanternfall");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<TownView>();
            view.Build();
            return view;
        }

        private void Build()
        {
            var t = transform;
            Deco(PrimitiveType.Cube, t, new Vector3(0, -0.3f, 0), new Vector3(17, 0.6f, 17), Palette.Ground);
            Deco(PrimitiveType.Cylinder, t, new Vector3(0, 0.02f, 0), new Vector3(5.6f, 0.03f, 5.6f), Path);

            // The Hearth: the fire the town is built around.
            Deco(PrimitiveType.Cylinder, t, new Vector3(0, 0.2f, 0), new Vector3(1.6f, 0.2f, 1.6f), Stone);
            var fire = Deco(PrimitiveType.Sphere, t, new Vector3(0, 0.65f, 0), new Vector3(0.8f, 0.9f, 0.8f), Palette.Ember);
            Primitives.SetEmission(fire.GetComponent<Renderer>(), Palette.VentGlow * 1.5f);

            // The camera starts in the south-west (-x, -z) looking north-east, so tall buildings stand in the back.
            Workshop(PrototypeCrafting.Blacksmith, new Vector3(5.4f, 0, -0.4f), -90, Stone, Palette.Hex("#4a4f5a"), Palette.Hex("#b5643c"));
            Workshop(PrototypeCrafting.Leatherworker, new Vector3(-5, 0, 3.4f), 180, Timber, Palette.Hex("#8a5a34"), Palette.Hex("#a8743f"));
            Workshop(PrototypeCrafting.Alchemist, new Vector3(3.6f, 0, -5.4f), -90, Plaster, Palette.Hex("#4c7a6a"), Palette.Hex("#7fb8a0"));

            var barracks = Building(TownPlace.Barracks, null, "Barracks", "Heroes, gear and talents", new Vector3(-0.4f, 0, 5.4f), 180, 3f);
            House(barracks.transform, new Vector3(3.6f, 1.5f, 2.2f), Plaster, Palette.Hex("#7a3b34"));

            var tower = Building(TownPlace.Watchtower, null, "Watchtower", "Choose a battlefield", new Vector3(5f, 0, 5f), 225, 3.9f);
            Part(PrimitiveType.Cylinder, tower.transform, new Vector3(0, 1.25f, 0), new Vector3(1.6f, 1.25f, 1.6f), Stone);
            Part(PrimitiveType.Cylinder, tower.transform, new Vector3(0, 2.6f, 0), new Vector3(2.1f, 0.15f, 2.1f), Timber);
            var beacon = Part(PrimitiveType.Sphere, tower.transform, new Vector3(0, 3.1f, 0), new Vector3(0.7f, 0.7f, 0.7f), Lantern);
            Primitives.SetEmission(beacon.GetComponent<Renderer>(), Lantern * 1.6f);

            foreach (var p in new[] { new Vector3(2.4f, 0, 2.4f), new Vector3(-2.4f, 0, 2.4f), new Vector3(2.4f, 0, -2.4f), new Vector3(-2.4f, 0, -2.4f) })
                LanternPost(p);
            foreach (var p in new[] { new Vector3(-7.4f, 0, 7), new Vector3(-7.2f, 0, -1.5f), new Vector3(-3.4f, 0, 7.4f), new Vector3(7.4f, 0, -7.2f), new Vector3(7.5f, 0, 2.6f), new Vector3(-0.8f, 0, -7.2f) })
                Tree(p);
            // A low palisade on the two far edges. The near edges stay open so they don't hide the town.
            for (int i = 0; i < 17; i++)
            {
                Deco(PrimitiveType.Cube, t, new Vector3(-8 + i, 0.5f, 8.3f), new Vector3(0.8f, 1f + 0.12f * (i % 3), 0.2f), Timber);
                Deco(PrimitiveType.Cube, t, new Vector3(8.3f, 0.5f, -8 + i), new Vector3(0.2f, 1f + 0.12f * (i % 3), 0.8f), Timber);
            }
        }

        /// <summary>A crafter's house with the crafter standing by the door.</summary>
        private void Workshop(string crafterId, Vector3 pos, float yaw, Color walls, Color roof, Color clothes)
        {
            var c = PrototypeCrafting.Crafters[crafterId];
            var b = Building(TownPlace.Workshop, crafterId, c.Building, $"{c.Name}, {c.Craft}", pos, yaw, 2.8f);
            House(b.transform, new Vector3(2.6f, 1.4f, 2.2f), walls, roof);
            // Built facing +z (the door side).
            Part(PrimitiveType.Capsule, b.transform, new Vector3(1.0f, 0.5f, 1.7f), new Vector3(0.48f, 0.5f, 0.48f), clothes);
            Part(PrimitiveType.Sphere, b.transform, new Vector3(1.0f, 1.08f, 1.7f), new Vector3(0.32f, 0.32f, 0.32f), Palette.Hex("#d9b48f"));
            Part(PrimitiveType.Cube, b.transform, new Vector3(-0.8f, 0.3f, 1.6f), new Vector3(0.8f, 0.6f, 0.5f), Timber); // workbench
            if (crafterId == PrototypeCrafting.Alchemist) return;
            Part(PrimitiveType.Cube, b.transform, new Vector3(-0.8f, 1.9f, -0.5f), new Vector3(0.4f, 1.4f, 0.4f), Stone); // chimney
        }

        private TownBuilding Building(TownPlace place, string crafterId, string title, string subtitle, Vector3 pos, float yaw, float labelHeight)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var b = go.AddComponent<TownBuilding>();
            b.Place = place;
            b.CrafterId = crafterId;
            b.Title = title;
            b.Subtitle = subtitle;
            b.LabelHeight = labelHeight;
            _buildings.Add(b);
            return b;
        }

        private static void House(Transform t, Vector3 size, Color walls, Color roof)
        {
            Part(PrimitiveType.Cube, t, new Vector3(0, size.y / 2, 0), size, walls);
            // A gable roof: a square prism turned 45 degrees, half sunk into the walls.
            float side = size.z * 0.74f;
            var r = Part(PrimitiveType.Cube, t, new Vector3(0, size.y, 0), new Vector3(size.x + 0.3f, side, side), roof);
            r.transform.localRotation = Quaternion.Euler(45, 0, 0);
            Part(PrimitiveType.Cube, t, new Vector3(0, 0.45f, size.z / 2), new Vector3(0.6f, 0.9f, 0.1f), Timber); // door
        }

        private void LanternPost(Vector3 p)
        {
            Deco(PrimitiveType.Cube, transform, p + new Vector3(0, 0.7f, 0), new Vector3(0.1f, 1.4f, 0.1f), Timber);
            var l = Deco(PrimitiveType.Sphere, transform, p + new Vector3(0, 1.5f, 0), new Vector3(0.3f, 0.36f, 0.3f), Lantern);
            Primitives.SetEmission(l.GetComponent<Renderer>(), Lantern * 1.4f);
        }

        private void Tree(Vector3 p)
        {
            Deco(PrimitiveType.Cylinder, transform, p + new Vector3(0, 0.45f, 0), new Vector3(0.2f, 0.45f, 0.2f), Palette.Trunk);
            Deco(PrimitiveType.Sphere, transform, p + new Vector3(0, 1.3f, 0), new Vector3(1.1f, 1.1f, 1.1f), Palette.Canopy);
        }

        /// <summary>Building parts keep their colliders, so clicking any of them picks the building.</summary>
        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color) =>
            Primitives.Create(type, type.ToString(), parent, pos, scale, color);

        /// <summary>Scenery that can't be clicked.</summary>
        private static GameObject Deco(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            var go = Primitives.Create(type, type.ToString(), parent, pos, scale, color);
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
