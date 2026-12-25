using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tempest.Editor
{
    public static class Preview
    {
        [MenuItem(GameTitle.Name+"/Play in the factory")]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(QuestBuild.ScenePath);
            Debug.Log(GameTitle.Name+" • "+GameTitle.Subtitle);
            EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
        }
    }
}
