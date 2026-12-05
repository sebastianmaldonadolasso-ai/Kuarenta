using System.Collections.Generic;
using System.Text;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Verifica que FreeInBox no reproduzca la rejilla 3×3 ordenada.
    /// Batch: -executeMethod Malandro.Editor.TablePlaceVerify.RunBatch
    /// </summary>
    public static class TablePlaceVerify
    {
        [MenuItem("Malandro/Verify Free Table Placement")]
        public static void RunMenu()
        {
            string msg;
            bool ok = Run(out msg);
            EditorUtility.DisplayDialog(ok ? "Malandro OK" : "Malandro FAIL", msg, "OK");
            if (!ok) Debug.LogError(msg);
            else Debug.Log(msg);
        }

        public static void RunBatch()
        {
            string msg;
            bool ok = Run(out msg);
            if (!ok)
            {
                Debug.LogError(msg);
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log(msg);
            EditorApplication.Exit(0);
        }

        private static bool Run(out string message)
        {
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null)
            {
                message = "Falta MatchLayoutSettings en Resources.";
                return false;
            }

            if (layout.TablePlaceMode != TableCardPlaceMode.FreeInBox)
            {
                message = "TablePlaceMode no es FreeInBox (actual=" + layout.TablePlaceMode + ").";
                return false;
            }

            float card = layout.CardSize;
            float spacing = layout.MesaSpacing;
            float box = spacing * 2f + card;
            float halfW;
            float halfH;
            TableCardJitterRng.UsableHalfExtents(box, box, card, layout.TablePlaceMarginGm * layout.GmScale, out halfW, out halfH);

            TableCardJitterRng rng = new TableCardJitterRng(layout.TableJitterSeed != 0 ? layout.TableJitterSeed : 777);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>();
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            int nearSlot = 0;
            float[] cx = { -spacing, 0f, spacing, -spacing, 0f, spacing, -spacing, 0f, spacing };
            float[] cy = { spacing, spacing, spacing, 0f, 0f, 0f, -spacing, -spacing, -spacing };

            for (int i = 0; i < 12; i++)
            {
                TableCardVisualPose p = rng.ChooseFreeInBox(
                    halfW, halfH, layout.TablePlaceAngleDeg, layout.TablePlaceAttempts, occupied, i + 1, layout.TableJitterEnabled);
                if (!TableCardJitterRng.IsInsideBox(p.LocalX, p.LocalY, halfW, halfH))
                {
                    message = "Pose fuera de la caja usable: (" + p.LocalX + "," + p.LocalY + ")";
                    return false;
                }
                occupied.Add(p);
                if (p.LocalX < minX) minX = p.LocalX;
                if (p.LocalX > maxX) maxX = p.LocalX;
                if (p.LocalY < minY) minY = p.LocalY;
                if (p.LocalY > maxY) maxY = p.LocalY;
                for (int s = 0; s < 9; s++)
                {
                    float dx = p.LocalX - cx[s];
                    float dy = p.LocalY - cy[s];
                    if (dx * dx + dy * dy < 25f) nearSlot++;
                }
            }

            float spanX = maxX - minX;
            float spanY = maxY - minY;
            StringBuilder sb = new StringBuilder();
            sb.Append("FreeInBox OK. box=").Append(box.ToString("0"))
                .Append(" usable±").Append(halfW.ToString("0"))
                .Append(" span=(").Append(spanX.ToString("0.0")).Append(",").Append(spanY.ToString("0.0")).Append(")")
                .Append(" nearSlotCenters=").Append(nearSlot);

            // Si casi todas cayeran en centros de slot, span sería ~2*spacing y nearSlot alto.
            if (nearSlot >= 8)
            {
                message = "Parece orden por slots: " + sb;
                return false;
            }
            if (spanX < halfW * 0.4f && spanY < halfH * 0.4f)
            {
                message = "Dispersion demasiado baja (¿sigue ordenado?): " + sb;
                return false;
            }

            message = sb.ToString();
            return true;
        }
    }
}
