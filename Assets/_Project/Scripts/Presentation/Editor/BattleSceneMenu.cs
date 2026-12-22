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

        [MenuItem("Ember Covenant/Open Battle Scene", priority = 0)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) Rebuild();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Ember Covenant/Play", priority = 1)]
        public static void Play()
        {
            Open();
            if (SceneManager.GetActiveScene().path == ScenePath) EditorApplication.EnterPlaymode();
        }

        [MenuItem("Ember Covenant/Delete Saved Progress", priority = 40)]
        public static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Delete saved progress?",
                    "All heroes go back to level 1 with no talents, and the town loses its gear and materials. This can't be undone.\n\n" + ProgressStore.FilePath,
                    "Delete", "Cancel"))
                return;
            ProgressStore.Delete();
            Debug.Log("Ember Covenant: saved progress deleted. Restart Play mode to begin at level 1.");
        }

        [MenuItem("Ember Covenant/Show Save File", priority = 41)]
        public static void ShowSave()
        {
            if (System.IO.File.Exists(ProgressStore.FilePath)) EditorUtility.RevealInFinder(ProgressStore.FilePath);
            else EditorUtility.RevealInFinder(Application.persistentDataPath);
            Debug.Log("Ember Covenant: save file is " + ProgressStore.FilePath);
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
            Debug.Log($"Ember Covenant: saved {ScenePath}. Press Play to start in Lanternfall.");
        }
    }
}
