// FractalPlatformMode.cs
// Switches the world between PC mode (raymarched volumes) and Quest / Android
// mode (pre-built meshes, low quality). It runs by itself when you switch the
// build target, and from the menu:
//   Tools > Fractal Traversal > Platform Mode: PC
//   Tools > Fractal Traversal > Platform Mode: Quest / Android
// It sets every object named "PC_Only" or "Quest_Only" active or inactive,
// and the default level of the quality orb.

using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FractalTraversal.EditorTools
{
    public class FractalPlatformMode : IActiveBuildTargetChanged
    {
        public int callbackOrder => 0;

        public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget)
        {
            Apply(newTarget == BuildTarget.Android || newTarget == BuildTarget.iOS);
        }

        [MenuItem("Tools/Fractal Traversal/Platform Mode: PC", false, 20)]
        public static void MenuPC() { Apply(false); }

        [MenuItem("Tools/Fractal Traversal/Platform Mode: Quest - Android", false, 21)]
        public static void MenuQuest() { Apply(true); }

        public static void ApplyForActiveTarget()
        {
            BuildTarget t = EditorUserBuildSettings.activeBuildTarget;
            Apply(t == BuildTarget.Android || t == BuildTarget.iOS);
        }

        public static void Apply(bool mobile)
        {
            int count = 0;
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (EditorUtility.IsPersistent(t) || t.hideFlags != HideFlags.None) continue;
                if (t.name == "PC_Only") { t.gameObject.SetActive(!mobile); count++; }
                else if (t.name == "Quest_Only") { t.gameObject.SetActive(mobile); count++; }
            }
            foreach (FractalQualityControl q in Object.FindObjectsOfType<FractalQualityControl>(true))
            {
                q.level = mobile ? 0 : 2;
                FractalEditorUtil.SyncProxy(q);
            }
            if (!EditorApplication.isPlaying && count > 0) EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("[FractalTraversal] Platform mode: " + (mobile ? "Quest / Android (meshes, low quality)" : "PC (raymarched volumes)") + ". Objects switched: " + count);
        }
    }
}
