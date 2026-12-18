#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CinematicPond.EditorTools
{
    /// <summary>
    /// 打开工程时如果当前是空的 Untitled 场景，自动切到已经搭好的暮色山塘场景（Pond_Dusk.unity）。
    /// 这样用户打开工程 → 直接点 Play 就能看到画面，不必再执行菜单。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenScene
    {
        const string ScenePath = "Assets/CinematicPond/Scenes/Pond_Dusk.unity";
        static double _deadline;

        static AutoOpenScene()
        {
            _deadline = EditorApplication.timeSinceStartup + 180.0;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (Application.isBatchMode) { EditorApplication.update -= Tick; return; }
            if (EditorApplication.timeSinceStartup > _deadline) { EditorApplication.update -= Tick; return; }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Tick;
            if (!File.Exists(ScenePath)) return;
            Scene active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path)) return;          // 已打开某个真实场景，不打扰
            if (active.isDirty || active.rootCount > 0) return;      // 用户当前场景有内容，不打扰
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[CinematicPond] 已自动打开暮色山塘场景：" + ScenePath);
        }
    }
}
#endif
