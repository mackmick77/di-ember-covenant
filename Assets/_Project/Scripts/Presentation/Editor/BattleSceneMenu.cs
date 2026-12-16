using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmberCovenant.Presentation.Editor
{
    /// <summary>Menu items under "Ember Covenant" for opening or rebuilding the battle scene.</summary>
    public static class BattleSceneMenu
    {
        public const string ScenePath = "Assets/_Project/Scenes/SaltmarshFord.unity";

        [MenuItem("Ember Covenant/Open Saltmarsh Ford Battle", priority = 0)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) Rebuild();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Ember Covenant/Play Saltmarsh Ford Battle", priority = 1)]
        public static void Play()
        {
            Open();
            if (SceneManager.GetActiveScene().path == ScenePath) EditorApplication.EnterPlaymode();
        }

        /// <summary>Recreates the scene: one GameObject with <see cref="BattleBootstrap"/>, added to Build Profiles.</summary>
        [MenuItem("Ember Covenant/Rebuild Battle Scene", priority = 20)]
        public static void Rebuild()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Battle").AddComponent<BattleBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            Debug.Log($"Ember Covenant: saved {ScenePath}. Press Play to start the battle.");
        }
    }
}
