using Malandro.Content;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(TeamDefinition))]
    public sealed class TeamDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "SeatA → Player (Us) o RivalA (Them).\n"
                + "SeatB → Partner (Us) o RivalB (Them).\n"
                + "ItemSlot0 / ItemSlot1 → slots de ítem del equipo (HUD Powerup 0/1).\n"
                + "AmuletSlotCount (5) y AmuletSlot0-4 → amuletos pasivos. El HUD muestra solo los del equipo local.\n"
                + "En Edit Mode, Powerup 0/1 de Scene muestran esos ítems (arte y framing) sin Play.\n"
                + "Si este equipo es Player Team o Rival Team en MatchLayoutSettings, "
                + "los paneles de MatchCanvas en Edit Mode se actualizan al cambiar SeatA/SeatB.",
                MessageType.Info);

            if (GUILayout.Button(
                    new GUIContent(
                        "Refrescar asientos MatchCanvas",
                        "Si este equipo está asignado en MatchLayoutSettings, reaplica el cast a Scene."),
                    GUILayout.Height(22f)))
            {
                MatchSeatCastPreview.RefreshSeats("team-inspector-button", log: true);
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                AmuletSlotView.EditorRefreshAll();
            }

            if (changed)
            {
                MatchSeatCastPreview.RefreshSeats("team-inspector");
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                AmuletSlotView.EditorRefreshAll();
            }
        }
    }
}
