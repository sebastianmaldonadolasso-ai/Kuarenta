using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Unity -batchmode -executeMethod Malandro.Editor.MatchPresentationBatchBuild.Run
    /// </summary>
    public static class MatchPresentationBatchBuild
    {
        public static void Run()
        {
            AssetDatabase.Refresh();
            MatchPresentationLibraryBuilder.Build();
            CardArtLibraryBuilder.Build();
            Debug.Log("MatchPresentationBatchBuild complete.");
            EditorApplication.Exit(0);
        }
    }
}
