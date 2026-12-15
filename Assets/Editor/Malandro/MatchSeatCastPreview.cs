using Malandro.Content;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Cuando cambian equipos / Test Seat / SeatA-B, refresca los Portrait Mask de MatchCanvas
    /// en Edit Mode (cast → Scene). PreviewCharacter del prefab no se pisa.
    /// </summary>
    [InitializeOnLoad]
    public static class MatchSeatCastPreview
    {
        private static bool pending;

        static MatchSeatCastPreview()
        {
            ObjectChangeEvents.changesPublished -= OnObjectChanges;
            ObjectChangeEvents.changesPublished += OnObjectChanges;
        }

        private static void OnObjectChanges(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                ObjectChangeKind kind = stream.GetEventType(i);
                if (kind != ObjectChangeKind.ChangeAssetObjectProperties
                    && kind != ObjectChangeKind.ChangeGameObjectOrComponentProperties)
                    continue;

                Object obj = null;
                if (kind == ObjectChangeKind.ChangeAssetObjectProperties)
                {
                    stream.GetChangeAssetObjectPropertiesEvent(i, out ChangeAssetObjectPropertiesEventArgs args);
                    obj = EditorUtility.InstanceIDToObject(args.instanceId);
                }
                else
                {
                    stream.GetChangeGameObjectOrComponentPropertiesEvent(
                        i, out ChangeGameObjectOrComponentPropertiesEventArgs args);
                    obj = EditorUtility.InstanceIDToObject(args.instanceId);
                }

                if (obj is MatchLayoutSettings || obj is TeamDefinition)
                {
                    QueueRefresh();
                    return;
                }
            }
        }

        private static void QueueRefresh()
        {
            if (pending) return;
            pending = true;
            EditorApplication.delayCall += () =>
            {
                pending = false;
                if (Application.isPlaying) return;
                RefreshSeats("asset-change");
            };
        }

        public static void RefreshSeats(string reason, bool log = false)
        {
            if (Application.isPlaying) return;
            CharacterPortraitMaskView.EditorRefreshAllSeatCastPreviews();
            SceneView.RepaintAll();
            if (log)
            {
                Debug.Log("[Malandro] Asientos Edit Mode refrescados desde equipos (" + reason + ").");
            }
        }
    }
}
