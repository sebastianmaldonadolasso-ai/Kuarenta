using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Constantes y helpers de movimiento de cartas alineados a GM
    /// (obj_carta / obj_cartamesa / obj_animacion_captura: lerp 0.2 por frame @60).
    /// </summary>
    public static class CardMotionMath
    {
        public static float MoveLerpPerFrame = 0.2f;
        public static float DealMoveLerpPerFrame = 0.14f;
        public static float AngleLerpPerFrame = 0.1f;
        public static float ArriveTablePx = 5f;
        public static float ArriveHandPx = 13f;
        public static float CaptureStopDelaySec = 8f / 60f;
        public static float CaptureImpactDelaySec = 20f / 60f;
        public static float CaptureArriveOxGm = -14f;
        public static float CaptureArriveOyGm = -12f;

        public static float FrameLerp(float perFrame, float deltaTime)
        {
            return 1f - Mathf.Pow(1f - Mathf.Clamp01(perFrame), Mathf.Max(0f, deltaTime) * 60f);
        }

        public static Vector2 StepToward(Vector2 current, Vector2 target, float perFrame, float deltaTime)
        {
            float t = FrameLerp(perFrame, deltaTime);
            return Vector2.Lerp(current, target, t);
        }

        public static float StepAngle(float current, float target, float perFrame, float deltaTime)
        {
            float t = FrameLerp(perFrame, deltaTime);
            return Mathf.LerpAngle(current, target, t);
        }

        public static bool Arrived(Vector2 current, Vector2 target, float epsilon)
        {
            return (current - target).sqrMagnitude <= epsilon * epsilon;
        }

        /// <summary>GM hold slot: x = (((n-1)*0.5)+offsetExtra)*spacing; y = lift (Unity ↑) cuando n&gt;0.</summary>
        public static Vector2 HoldSlotLocal(int normalCount, float spacing, float lift, float offsetExtra = 1.35f)
        {
            if (normalCount <= 0) return Vector2.zero;
            float x = (((normalCount - 1) * 0.5f) + offsetExtra) * spacing;
            return new Vector2(x, lift);
        }
    }
}
