using System.Collections;
using System.Collections.Generic;
using EmberCovenant.Combat;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// A placeholder 3D body for one <see cref="BattleUnit"/>, built from primitives. It only shows
    /// state; the combat core owns it. Call <see cref="Sync"/> after the model changes.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        private BoardView _board;
        private Transform _body;      // rotates to face; holds the figure
        private GameObject _figure;   // hidden while an ember
        private GameObject _ember;
        private GameObject _shield;
        private float _hover;         // flying units float a bit

        public BattleUnit Unit { get; private set; }
        /// <summary>True while a move or attack animation owns the transform.</summary>
        public bool IsAnimating { get; private set; }

        /// <summary>World point above the unit's head, for labels and floating numbers.</summary>
        public Vector3 HeadPoint => transform.position + Vector3.up * (_figure.activeSelf ? 1.35f + _hover : 0.6f);

        public static UnitView Create(BattleUnit unit, BoardView board, Transform parent)
        {
            var go = new GameObject(unit.Name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<UnitView>();
            view.Build(unit, board);
            return view;
        }

        private void Build(BattleUnit unit, BoardView board)
        {
            Unit = unit;
            _board = board;
            var t = transform;
            var color = Palette.ForClass(unit.Class.Id);
            bool hero = unit.Team == Team.Heroes;
            _hover = unit.Class.Flies ? 0.35f : 0f;

            // Team ring on the ground.
            var ring = Primitives.Create(PrimitiveType.Cylinder, "Team ring", t, new Vector3(0, 0.02f, 0),
                new Vector3(0.8f, 0.02f, 0.8f), hero ? Palette.HeroRing : Palette.EnemyRing);
            Object.Destroy(ring.GetComponent<Collider>());

            _body = new GameObject("Body").transform;
            _body.SetParent(t, false);
            _figure = new GameObject("Figure");
            _figure.transform.SetParent(_body, false);
            var f = _figure.transform;

            // A rough silhouette per class, so units read at a glance.
            switch (unit.Class.Id)
            {
                case "hound":
                    Part(PrimitiveType.Cube, f, new Vector3(0, 0.3f, 0), new Vector3(0.38f, 0.32f, 0.72f), color);
                    Part(PrimitiveType.Cube, f, new Vector3(0, 0.5f, 0.36f), new Vector3(0.28f, 0.26f, 0.3f), color);
                    break;
                case "wisp":
                    Part(PrimitiveType.Sphere, f, new Vector3(0, 0.55f + _hover, 0), new Vector3(0.55f, 0.55f, 0.55f), color);
                    Primitives.SetEmission(f.GetChild(0).GetComponent<Renderer>(), color * 0.8f);
                    break;
                case "brute":
                    Part(PrimitiveType.Capsule, f, new Vector3(0, 0.6f, 0), new Vector3(0.68f, 0.6f, 0.6f), color);
                    break;
                default:
                    Part(PrimitiveType.Capsule, f, new Vector3(0, 0.5f, 0), new Vector3(0.48f, 0.5f, 0.48f), color);
                    Part(PrimitiveType.Sphere, f, new Vector3(0, 1.08f, 0), new Vector3(0.32f, 0.32f, 0.32f),
                        hero ? Color.Lerp(color, Color.white, 0.35f) : Color.Lerp(color, Color.black, 0.2f));
                    break;
            }
            // The "nose" shows facing.
            Part(PrimitiveType.Cube, f, new Vector3(0, 0.7f + _hover, 0.3f), new Vector3(0.14f, 0.14f, 0.22f), Palette.Nose);

            _shield = Part(PrimitiveType.Cube, _body, new Vector3(0, 0.55f, 0.36f), new Vector3(0.55f, 0.6f, 0.06f), Palette.Shield);
            _shield.SetActive(false);

            _ember = Part(PrimitiveType.Sphere, t, new Vector3(0, 0.22f, 0), new Vector3(0.32f, 0.32f, 0.32f), Palette.Ember);
            Primitives.SetEmission(_ember.GetComponent<Renderer>(), Palette.Ember * 2f);
            _ember.SetActive(false);

            Sync();
        }

        /// <summary>Unit parts keep their colliders so clicking a unit picks the tile it stands on.</summary>
        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color) =>
            Primitives.Create(type, type.ToString(), parent, pos, scale, color);

        /// <summary>Snaps position, facing and state to the model.</summary>
        public void Sync()
        {
            if (Unit.IsFaded)
            {
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);
            if (!IsAnimating)
            {
                transform.position = _board.TileTop(Unit.Position);
                _body.localRotation = Quaternion.Euler(0, BoardView.FacingYaw(Unit.Facing), 0);
            }
            _figure.SetActive(!Unit.IsDown);
            _ember.SetActive(Unit.IsEmber);
            _shield.SetActive(Unit.IsGuarding && Unit.IsAlive);
        }

        /// <summary>Snaps to the unit's tile after an animation was cut off (e.g. by Auto win).</summary>
        public void StopAnimating()
        {
            IsAnimating = false;
            Sync();
        }

        // ---------- animation ----------

        /// <summary>Walks the path one tile at a time, hopping on height changes.</summary>
        public IEnumerator AnimateMove(IReadOnlyList<GridPos> path, float stepSeconds)
        {
            IsAnimating = true;
            for (int i = 1; i < path.Count; i++)
            {
                var from = _board.TileTop(path[i - 1]);
                var to = _board.TileTop(path[i]);
                _body.localRotation = Quaternion.Euler(0, BoardView.FacingYaw(FacingExtensions.Toward(path[i - 1], path[i], Unit.Facing)), 0);
                float hop = Mathf.Abs(to.y - from.y) > 0.01f ? 0.45f : 0.08f;
                for (float t = 0; t < 1f; t += Time.deltaTime / stepSeconds)
                {
                    transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * hop;
                    yield return null;
                }
                transform.position = to;
            }
            IsAnimating = false;
            Sync();
        }

        /// <summary>A quick lunge toward a tile, for attacks.</summary>
        public IEnumerator AnimateLunge(Vector3 targetWorld, float seconds)
        {
            IsAnimating = true;
            var home = transform.position;
            var dir = targetWorld - home;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.001f)
            {
                _body.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                var peak = home + dir.normalized * 0.3f;
                for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
                {
                    transform.position = Vector3.Lerp(home, peak, Mathf.Sin(t * Mathf.PI));
                    yield return null;
                }
            }
            transform.position = home;
            IsAnimating = false;
            Sync();
        }

        /// <summary>A short shake when hit.</summary>
        public IEnumerator AnimateHit(float seconds)
        {
            if (IsAnimating) yield break;
            IsAnimating = true;
            var home = transform.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / seconds)
            {
                transform.position = home + new Vector3(Mathf.Sin(t * 50f) * 0.06f * (1 - t), 0, 0);
                yield return null;
            }
            transform.position = home;
            IsAnimating = false;
            Sync();
        }
    }
}
