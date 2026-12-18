using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// Put this on one empty GameObject in a scene and press Play. It builds everything the battle
    /// needs at runtime (camera, light, board, units, UI), so the scene file stays tiny and nothing
    /// depends on hand-wired prefabs. The SaltmarshFord scene is just this component; the battlefield is picked on the intro panel.
    /// </summary>
    public sealed class BattleBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            // Lighting: one sun with soft shadows plus flat ambient, so primitives read clearly.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.52f);
            RenderSettings.fog = false;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            // Remove the scene's main camera if it has one, so ours is the one that renders.
            var existing = Camera.main;
            if (existing != null) Destroy(existing.gameObject);
            var camGo = new GameObject("Battle Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            var cam = camGo.AddComponent<BattleCamera>();

            var hud = gameObject.AddComponent<BattleHud>();
            var controller = gameObject.AddComponent<BattleController>();
            hud.Init(controller);
            controller.Init(cam, hud);
        }
    }
}
