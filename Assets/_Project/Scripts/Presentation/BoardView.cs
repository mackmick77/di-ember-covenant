using System.Collections.Generic;
using EmberCovenant.Combat;
using UnityEngine;
using Terrain = EmberCovenant.Combat.Terrain;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// Builds the 3D tile grid from a <see cref="BattleMap"/> out of primitives and tints tile tops
    /// for highlights. Grid x runs along world +X (east) and grid y along world -Z (y grows south),
    /// so north is +Z.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        /// <summary>World units per height level.</summary>
        public const float HeightStep = 0.5f;
        /// <summary>How far the base of every column sits below height 0.</summary>
        public const float BaseDepth = 0.6f;

        private BattleMap _map;
        private Renderer[,] _tops;
        private Color[,] _baseColors;
        private readonly Dictionary<GridPos, Color> _highlights = new Dictionary<GridPos, Color>();

        public BattleMap Map => _map;

        public void Build(BattleMap map)
        {
            _map = map;
            _tops = new Renderer[map.Width, map.Height];
            _baseColors = new Color[map.Width, map.Height];

            for (int x = 0; x < map.Width; x++)
            {
                for (int y = 0; y < map.Height; y++)
                {
                    var p = new GridPos(x, y);
                    var terrain = map.TerrainAt(p);
                    float top = SurfaceHeight(p);
                    var tile = new GameObject($"Tile {x},{y}");
                    tile.transform.SetParent(transform, false);
                    tile.transform.localPosition = new Vector3(x, 0, -y);

                    // The column: from below the board up to the tile's surface.
                    float columnHeight = top + BaseDepth;
                    var column = Primitives.Create(PrimitiveType.Cube, "Column", tile.transform,
                        new Vector3(0, top - columnHeight / 2f - 0.03f, 0), new Vector3(1f, columnHeight, 1f),
                        Color.Lerp(Palette.Cliff, Palette.ForTerrain(terrain), 0.25f));
                    column.AddComponent<TileView>().Position = p;

                    // The top: a thin slab whose color changes for highlights.
                    var color = Palette.ForTerrain(terrain);
                    if ((x + y) % 2 == 0) color = Color.Lerp(color, Color.black, 0.06f); // faint checker so tiles read
                    var slab = Primitives.Create(PrimitiveType.Cube, "Top", tile.transform,
                        new Vector3(0, top - 0.03f, 0), new Vector3(0.96f, 0.06f, 0.96f), color);
                    slab.AddComponent<TileView>().Position = p;
                    _tops[x, y] = slab.GetComponent<Renderer>();
                    _baseColors[x, y] = color;

                    AddDecoration(tile.transform, terrain, top, x, y);
                }
            }
        }

        private static void AddDecoration(Transform tile, Terrain terrain, float top, int x, int y)
        {
            switch (terrain)
            {
                case Terrain.Rock:
                    var rock = Primitives.Create(PrimitiveType.Cube, "Boulder", tile,
                        new Vector3(0, top + 0.3f, 0), new Vector3(0.7f, 0.6f, 0.7f), Palette.Rock);
                    rock.transform.localRotation = Quaternion.Euler(8, 25 + 40 * ((x * 7 + y) % 3), 6);
                    rock.AddComponent<TileView>().Position = new GridPos(x, y);
                    break;
                case Terrain.TallGrass:
                    for (int i = 0; i < 3; i++)
                    {
                        var blade = Primitives.Create(PrimitiveType.Cube, "Grass", tile,
                            new Vector3(-0.25f + 0.25f * i, top + 0.15f, (i % 2 == 0 ? 0.2f : -0.15f)),
                            new Vector3(0.08f, 0.3f, 0.08f), Color.Lerp(Palette.TallGrass, Color.white, 0.15f));
                        Object.Destroy(blade.GetComponent<Collider>());
                    }
                    break;
                case Terrain.EmberVent:
                    var glow = Primitives.Create(PrimitiveType.Sphere, "Vent", tile,
                        new Vector3(0, top, 0), new Vector3(0.45f, 0.12f, 0.45f), Palette.VentGlow);
                    Object.Destroy(glow.GetComponent<Collider>());
                    Primitives.SetEmission(glow.GetComponent<Renderer>(), Palette.VentGlow * 1.5f);
                    break;
            }
        }

        /// <summary>The y of a tile's walkable surface in world space (water sits a little lower).</summary>
        public float SurfaceHeight(GridPos p)
        {
            float h = _map.HeightAt(p) * HeightStep;
            return _map.TerrainAt(p) == Terrain.Water ? h - 0.08f : h;
        }

        /// <summary>Where a unit standing on <paramref name="p"/> has its feet.</summary>
        public Vector3 TileTop(GridPos p) =>
            transform.TransformPoint(new Vector3(p.X, SurfaceHeight(p), -p.Y));

        public Vector3 Center =>
            transform.TransformPoint(new Vector3((_map.Width - 1) / 2f, 0.5f, -(_map.Height - 1) / 2f));

        /// <summary>The world direction a facing points to.</summary>
        public static Vector3 FacingVector(Facing f)
        {
            var (dx, dy) = f.ToOffset();
            return new Vector3(dx, 0, -dy);
        }

        public static float FacingYaw(Facing f) => (int)f * 90f;

        // ---------- highlights ----------

        public void ClearHighlights()
        {
            foreach (var p in _highlights.Keys) Tint(p, _baseColors[p.X, p.Y]);
            _highlights.Clear();
        }

        /// <summary>Tints a tile top toward <paramref name="color"/>. Later calls on the same tile win.</summary>
        public void Highlight(GridPos p, Color color, float strength = 0.6f)
        {
            if (!_map.InBounds(p)) return;
            var c = Color.Lerp(_baseColors[p.X, p.Y], color, strength);
            _highlights[p] = c;
            Tint(p, c);
        }

        private void Tint(GridPos p, Color c) => _tops[p.X, p.Y].material.color = c;
    }

    /// <summary>Small helpers to build placeholder geometry from Unity primitives.</summary>
    public static class Primitives
    {
        private static readonly Dictionary<Color, Material> Shared = new Dictionary<Color, Material>();
        private static Material _template;

        /// <summary>
        /// The render pipeline's default lit material, taken from a throwaway primitive, so the
        /// game works in URP without looking up shaders by name.
        /// </summary>
        public static Material Template
        {
            get
            {
                if (_template != null) return _template;
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _template = probe.GetComponent<Renderer>().sharedMaterial;
                Object.Destroy(probe);
                return _template;
            }
        }

        public static GameObject Create(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            return go;
        }

        /// <summary>One shared material per color, so untinted objects batch.</summary>
        public static Material MaterialFor(Color color)
        {
            if (Shared.TryGetValue(color, out var m) && m != null) return m;
            m = new Material(Template) { color = color };
            Shared[color] = m;
            return m;
        }

        /// <summary>Makes a renderer glow. Uses its own material instance.</summary>
        public static void SetEmission(Renderer r, Color emission)
        {
            var m = r.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }

        /// <summary>Forgets cached materials (call when a battle is torn down).</summary>
        public static void ClearCache()
        {
            foreach (var m in Shared.Values) if (m != null) Object.Destroy(m);
            Shared.Clear();
        }
    }
}
