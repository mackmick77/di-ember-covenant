using EmberCovenant.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// An orthographic, isometric-style camera that orbits the board in 90 degree steps (Q / E or
    /// the on-screen buttons) and zooms with the mouse wheel.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCamera : MonoBehaviour
    {
        public const float Pitch = 35f;
        public const float Distance = 40f;
        public const float MinZoom = 3.5f;
        public const float MaxZoom = 12f;

        private Vector3 _pivot;
        private float _yaw = 45f;
        private float _targetYaw = 45f;
        private float _zoom = 7.5f;

        public Camera Camera { get; private set; }

        /// <summary>0-3: which of the four views is showing.</summary>
        public int Step { get; private set; }

        private void Awake()
        {
            Camera = GetComponent<Camera>();
            Camera.orthographic = true;
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 200f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Palette.Background;
        }

        public void Focus(Vector3 pivot, float zoom)
        {
            _pivot = pivot;
            _zoom = zoom;
            Apply();
        }

        /// <summary>Turns the view a quarter turn. +1 turns the board clockwise on screen.</summary>
        public void Rotate(int direction)
        {
            Step = ((Step + direction) % 4 + 4) % 4;
            _targetYaw += direction * 90f;
        }

        public void Zoom(float delta) => _zoom = Mathf.Clamp(_zoom - delta, MinZoom, MaxZoom);

        private void LateUpdate()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) Rotate(-1);
                if (kb.eKey.wasPressedThisFrame) Rotate(1);
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) Zoom(Mathf.Sign(scroll) * 0.6f);
            }
            _yaw = Mathf.Lerp(_yaw, _targetYaw, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            Apply();
        }

        private void Apply()
        {
            // Portrait screens need a larger size to fit the board's width.
            float aspect = Camera.aspect > 0 ? Camera.aspect : 1.6f;
            Camera.orthographicSize = aspect < 1f ? _zoom / Mathf.Max(aspect, 0.45f) * 0.8f : _zoom;
            var rot = Quaternion.Euler(Pitch, _yaw, 0);
            transform.SetPositionAndRotation(_pivot - rot * Vector3.forward * Distance, rot);
        }

        /// <summary>
        /// The facing that points most nearly "up", "right", "down" or "left" on screen, so arrow
        /// keys pick facings relative to the current view.
        /// </summary>
        public Facing ScreenDirectionToFacing(Vector2 screenDir)
        {
            var fwd = transform.forward;
            fwd.y = 0;
            fwd.Normalize();
            var right = transform.right;
            right.y = 0;
            right.Normalize();
            var world = fwd * screenDir.y + right * screenDir.x;
            Facing best = Facing.North;
            float bestDot = float.MinValue;
            foreach (var f in FacingExtensions.All)
            {
                float d = Vector3.Dot(world, BoardView.FacingVector(f));
                if (d > bestDot)
                {
                    bestDot = d;
                    best = f;
                }
            }
            return best;
        }
    }
}
