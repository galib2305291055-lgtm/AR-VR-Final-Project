using UnityEditor;
using UnityEngine;

namespace ArchViz.EditorTools
{
    /// <summary>Menu ArchViz > 4. Run Interaction Self-Test: enters Play mode, runs the test, exits.</summary>
    [InitializeOnLoad]
    public static class ArchVizSelfTestRunner
    {
        const string Key = "ArchVizSelfTestPending";

        static ArchVizSelfTestRunner()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += OnUpdate;
        }

        [MenuItem("ArchViz/4. Run Interaction Self-Test", priority = 3)]
        static void Run()
        {
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false))
                new GameObject("ArchViz Self Test").AddComponent<ArchViz.ArchVizSelfTest>();
        }

        static void OnUpdate()
        {
            if (EditorApplication.isPlaying && SessionState.GetBool(Key, false) && ArchViz.ArchVizSelfTest.Done)
            {
                SessionState.SetBool(Key, false);
                EditorApplication.isPlaying = false;
            }
        }
    }
}
