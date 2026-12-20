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

                // Unity 6000.6+: InstanceID → EntityId (CS0619 on instanceId / InstanceIDToObject).
                Object obj = null;
                if (kind == ObjectChangeKind.ChangeAssetObjectProperties)
                {
                    stream.GetChangeAssetObjectPropertiesEvent(i, out ChangeAssetObjectPropertiesEventArgs args);
                    obj = EditorUtility.EntityIdToObject(args.entityId);
                }
                else
                {
                    stream.GetChangeGameObjectOrComponentPropertiesEvent(
                        i, out ChangeGameObjectOrComponentPropertiesEventArgs args);
                    obj = EditorUtility.EntityIdToObject(args.entityId);
                }

                if (obj is MatchLayoutSettings || obj is TeamDefinition || obj is ItemDefinition)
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
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                AmuletSlotView.EditorRefreshAll();
            };
        }

        public static void RefreshSeats(string reason, bool log = false)
        {
            if (Application.isPlaying) return;
            CharacterPortraitMaskView.EditorRefreshAllSeatCastPreviews();
            ItemSlotView.EditorRefreshAllSlotsFromTeam();
            AmuletSlotView.EditorRefreshAll();
            SceneView.RepaintAll();
            if (log)
            {
                Debug.Log("[Malandro] Asientos Edit Mode refrescados desde equipos (" + reason + ").");
            }
        }
    }
}
