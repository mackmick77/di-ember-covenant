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
                    // A bridge column is the river under it.
                    var columnColor = terrain == Terrain.Bridge
                        ? Color.Lerp(Palette.Cliff, Palette.Water, 0.6f)
                        : Color.Lerp(Palette.Cliff, Palette.ForTerrain(terrain), 0.25f);
                    var column = Primitives.Create(PrimitiveType.Cube, "Column", tile.transform,
                        new Vector3(0, top - columnHeight / 2f - 0.03f, 0), new Vector3(1f, columnHeight, 1f), columnColor);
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
                    AddFallingWater(tile.transform, p, top);
                }
            }
        }

        private void AddDecoration(Transform tile, Terrain terrain, float top, int x, int y)
        {
            var p = new GridPos(x, y);
            switch (terrain)
            {
                case Terrain.Wall:
                {
                    // Ruined walls: heights vary a little so the house reads as broken down.
                    float wallHeight = 0.8f + 0.15f * ((x * 5 + y * 3) % 3);
                    var wall = Primitives.Create(PrimitiveType.Cube, "Wall", tile,
                        new Vector3(0, top + wallHeight / 2f, 0), new Vector3(0.98f, wallHeight, 0.98f), Palette.Wall);
                    wall.AddComponent<TileView>().Position = p;
                    var cap = Primitives.Create(PrimitiveType.Cube, "Wall cap", tile,
                        new Vector3(0, top + wallHeight + 0.03f, 0), new Vector3(1.02f, 0.06f, 1.02f),
                        Color.Lerp(Palette.Wall, Color.black, 0.3f));
                    Object.Destroy(cap.GetComponent<Collider>());
                    break;
                }
                case Terrain.Fence:
                {
                    var post = Primitives.Create(PrimitiveType.Cube, "Fence post", tile,
                        new Vector3(0, top + 0.3f, 0), new Vector3(0.12f, 0.6f, 0.12f), Palette.Fence);
                    post.AddComponent<TileView>().Position = p;
                    bool any = false;
                    foreach (var f in FacingExtensions.All)
                    {
                        var n = p.Step(f);
                        if (!_map.InBounds(n) || _map.TerrainAt(n) != Terrain.Fence) continue;
                        AddRails(tile, top, FacingVector(f), Palette.Fence, 0.25f, 0.5f);
                        any = true;
                    }
                    if (!any)
                    {
                        AddRails(tile, top, Vector3.right, Palette.Fence, 0.25f, 0.5f);
                        AddRails(tile, top, Vector3.left, Palette.Fence, 0.25f, 0.5f);
                    }
                    break;
                }
                case Terrain.Tree:
                {
                    var trunk = Primitives.Create(PrimitiveType.Cylinder, "Trunk", tile,
                        new Vector3(0, top + 0.45f, 0), new Vector3(0.2f, 0.45f, 0.2f), Palette.Trunk);
                    trunk.AddComponent<TileView>().Position = p;
                    float size = 0.8f + 0.12f * ((x * 3 + y) % 3);
                    var canopy = Primitives.Create(PrimitiveType.Sphere, "Canopy", tile,
                        new Vector3(0, top + 0.9f + size * 0.35f, 0), new Vector3(size, size * 0.9f, size),
                        Color.Lerp(Palette.Canopy, Color.black, 0.08f * ((x + y) % 3)));
                    Object.Destroy(canopy.GetComponent<Collider>());
                    break;
                }
                case Terrain.Bridge:
                {
                    // Rails run along the bridge: along x if the next deck tile is east or west.
                    bool alongX = IsTerrain(p.Step(Facing.East), Terrain.Bridge) || IsTerrain(p.Step(Facing.West), Terrain.Bridge);
                    var side = alongX ? new Vector3(0, 0, 0.45f) : new Vector3(0.45f, 0, 0);
                    var length = alongX ? new Vector3(1f, 0.06f, 0.06f) : new Vector3(0.06f, 0.06f, 1f);
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        var rail = Primitives.Create(PrimitiveType.Cube, "Bridge rail", tile,
                            side * sign + new Vector3(0, top + 0.3f, 0), length, Palette.Fence);
                        Object.Destroy(rail.GetComponent<Collider>());
                        var post = Primitives.Create(PrimitiveType.Cube, "Bridge post", tile,
                            side * sign + new Vector3(0, top + 0.15f, 0), new Vector3(0.08f, 0.3f, 0.08f), Palette.Trunk);
                        Object.Destroy(post.GetComponent<Collider>());
                    }
                    break;
                }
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

        /// <summary>Two rails from the tile center toward <paramref name="dir"/>, for fences.</summary>
        private static void AddRails(Transform tile, float top, Vector3 dir, Color color, float low, float high)
        {
            foreach (float y in new[] { low, high })
            {
                var rail = Primitives.Create(PrimitiveType.Cube, "Fence rail", tile,
                    dir * 0.25f + new Vector3(0, top + y, 0),
                    new Vector3(Mathf.Abs(dir.x) > 0 ? 0.5f : 0.05f, 0.06f, Mathf.Abs(dir.z) > 0 ? 0.5f : 0.05f), color);
                Object.Destroy(rail.GetComponent<Collider>());
            }
        }

        private bool IsTerrain(GridPos p, Terrain t) => _map.InBounds(p) && _map.TerrainAt(p) == t;

        private static bool IsWet(Terrain t) => t == Terrain.Water || t == Terrain.DeepWater;

        /// <summary>
        /// Waterfalls: where a water tile sits 2+ levels below a neighboring water tile, hang a pale
        /// sheet of falling water on that edge, with foam where it lands.
        /// </summary>
        private void AddFallingWater(Transform tile, GridPos p, float top)
        {
            if (!IsWet(_map.TerrainAt(p))) return;
            foreach (var f in FacingExtensions.All)
            {
                var n = p.Step(f);
                if (!_map.InBounds(n) || !IsWet(_map.TerrainAt(n))) continue;
                float upper = SurfaceHeight(n);
                if (_map.HeightAt(n) - _map.HeightAt(p) < 2) continue;
                var dir = FacingVector(f);
                float h = upper - top;
                var sheet = Primitives.Create(PrimitiveType.Cube, "Falling water", tile,
                    dir * 0.42f + new Vector3(0, top + h / 2f, 0),
                    new Vector3(Mathf.Abs(dir.x) > 0 ? 0.14f : 0.98f, h, Mathf.Abs(dir.z) > 0 ? 0.14f : 0.98f),
                    Color.Lerp(Palette.Water, Palette.Foam, 0.55f));
                Object.Destroy(sheet.GetComponent<Collider>());
                Primitives.SetEmission(sheet.GetComponent<Renderer>(), Palette.Foam * 0.15f);
                var foam = Primitives.Create(PrimitiveType.Sphere, "Foam", tile,
                    dir * 0.25f + new Vector3(0, top + 0.02f, 0), new Vector3(0.9f, 0.12f, 0.6f), Palette.Foam);
                Object.Destroy(foam.GetComponent<Collider>());
            }
        }

        /// <summary>The y of a tile's walkable surface in world space (water sits a little lower).</summary>
        public float SurfaceHeight(GridPos p)
        {
            float h = _map.HeightAt(p) * HeightStep;
            switch (_map.TerrainAt(p))
            {
                case Terrain.Water: return h - 0.08f;
                case Terrain.DeepWater: return h - 0.15f;
                default: return h;
            }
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
