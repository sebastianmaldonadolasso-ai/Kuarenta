using System;
using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Capa UI de cartas en vuelo (mano→mesa, hold, captura→montón con giro 3D).
    /// </summary>
    public sealed class CardFlightLayer
    {
        public sealed class Flight
        {
            public RectTransform Rect;
            public TwoFaceCardVisual TwoFace;
            public Image Face;
            public Image Shadow;
            public Vector2 Pos;
            public Vector2 Target;
            public float Angle;
            public float TargetAngle;
            public float Scale = 1f;
            public float TargetScale = 1f;
            public float Lerp;
            public float ArriveEps;
            public Action OnArrive;
            public bool Arrived;
            public bool FollowLead;
            public Flight Lead;
            public Vector2 FollowOffset;
            public bool FlipActive;
            public float FlipT;
            public float FlipDurationSec = CardFlipMath.DefaultDurationSec;
            public float UniformScale = 1f;

            // Spin impacto (carta jugada / GM obj_cartaquecae).
            public bool ImpactSpinActive;
            public float ImpactSpinTimer;
            public float ImpactSpinDuration = CaptureImpactSpinMath.DurationSec();
            public float ImpactSpinBaseAngle;
            public Vector2 ImpactSpinBasePos;
            public float ImpactSpinGmScale = 1f;
            public Action OnImpactSpinDone;
        }

        private readonly RectTransform root;
        private readonly List<Flight> flights = new List<Flight>();
        private readonly Vector2 shadowOffset;
        private readonly float cardSize;
        private Sprite defaultBack;

        public CardFlightLayer(RectTransform parent, float cardSize, Vector2 shadowOffset, bool reuseParentAsRoot = false)
        {
            this.cardSize = cardSize;
            this.shadowOffset = shadowOffset;
            if (parent == null)
            {
                Debug.LogError("CardFlightLayer: falta RectTransform 'Card flights' en MatchCanvas.");
                root = null;
                return;
            }

            if (reuseParentAsRoot)
            {
                root = parent;
                return;
            }

            Transform existing = parent.Find("Card flights");
            if (existing != null)
            {
                root = existing as RectTransform;
                return;
            }

            Debug.LogError("CardFlightLayer: falta nodo 'Card flights' en prefab. No se instancia en Play.");
            root = parent;
        }

        public RectTransform Root { get { return root; } }
        public bool Busy { get { return flights.Count > 0; } }
        public int ActiveCount { get { return flights.Count; } }

        public void SetDefaultBack(Sprite back)
        {
            defaultBack = back;
        }

        public void Clear()
        {
            for (int i = 0; i < flights.Count; i++)
                if (flights[i].Rect != null) UnityEngine.Object.Destroy(flights[i].Rect.gameObject);
            flights.Clear();
        }

        public Flight Spawn(Sprite sprite, Vector2 canvasPos, float angle, Vector2 target, float targetAngle,
            Action onArrive, float lerp = -1f, float arriveEps = -1f, float startScale = 1f, float endScale = 1f)
        {
            Flight f = CreateFlight(sprite, canvasPos, angle, startScale);
            f.Target = target;
            f.TargetAngle = targetAngle;
            f.Scale = startScale;
            f.TargetScale = endScale;
            f.Lerp = lerp < 0f ? CardMotionMath.MoveLerpPerFrame : lerp;
            f.ArriveEps = arriveEps < 0f ? CardMotionMath.ArriveTablePx : arriveEps;
            f.OnArrive = onArrive;
            flights.Add(f);
            return f;
        }

        public Flight SpawnFollower(Sprite sprite, Vector2 canvasPos, float angle, Flight lead, Vector2 offset)
        {
            Flight f = CreateFlight(sprite, canvasPos, angle);
            f.FollowLead = true;
            f.Lead = lead;
            f.FollowOffset = offset;
            f.Lerp = CardMotionMath.MoveLerpPerFrame;
            f.ArriveEps = 18f;
            f.Target = lead != null ? lead.Pos + offset : canvasPos;
            f.TargetAngle = 0f;
            flights.Add(f);
            return f;
        }

        public void AttachFollower(Flight follower, Flight lead, Vector2 offset)
        {
            if (follower == null) return;
            follower.FollowLead = lead != null;
            follower.Lead = lead;
            follower.FollowOffset = offset;
            follower.Lerp = CardMotionMath.MoveLerpPerFrame;
            follower.ArriveEps = 18f;
            follower.Target = lead != null ? lead.Pos + offset : follower.Pos;
            follower.TargetAngle = 0f;
            follower.Arrived = false;
        }

        public Flight SpawnLead(Sprite sprite, Vector2 canvasPos, float angle, Vector2 target, Action onArrive,
            float startScale = 1f, float endScale = 1f)
        {
            Flight f = CreateFlight(sprite, canvasPos, angle, startScale);
            f.Target = target;
            f.TargetAngle = 0f;
            f.Scale = startScale;
            f.TargetScale = endScale;
            f.Lerp = CardMotionMath.MoveLerpPerFrame;
            f.ArriveEps = CardMotionMath.ArriveTablePx;
            f.OnArrive = onArrive;
            flights.Add(f);
            return f;
        }

        public void Retarget(Flight flight, Vector2 target, Action onArrive)
        {
            if (flight == null) return;
            flight.Target = target;
            flight.TargetAngle = 0f;
            flight.Arrived = false;
            flight.OnArrive = onArrive;
        }

        /// <summary>Inicia giro cara→dorso durante el vuelo (paridad GM capture_flip).</summary>
        public void BeginFlipToBack(Flight flight, float durationSec, Sprite backOverride = null)
        {
            if (flight == null) return;
            flight.FlipActive = true;
            flight.FlipT = 0f;
            flight.FlipDurationSec = durationSec > 0f ? durationSec : CardFlipMath.DefaultDurationSec;
            Sprite back = backOverride != null ? backOverride : defaultBack;
            if (flight.TwoFace != null)
            {
                Sprite front = flight.Face != null ? flight.Face.sprite : null;
                flight.TwoFace.SetSprites(front, back);
                flight.TwoFace.SetFlipT(0f);
            }
        }

        /// <summary>La carta lanzada viaja boca abajo. Duración 0 = dorso desde el primer cuadro.</summary>
        public void ThrowFaceDown(Flight flight, float durationSec, Sprite back)
        {
            if (flight == null || flight.TwoFace == null || back == null) return;
            BeginFlipToBack(flight, durationSec, back);
            if (durationSec > 0.0001f) return;
            flight.FlipT = 1f;
            flight.TwoFace.SetFlipT(1f);
        }

        /// <summary>Spin de impacto en la carta jugada (GM +20°/f × 20 f + rebote + squash).</summary>
        public void BeginImpactSpin(Flight flight, float durationSec, float gmScale, Action onDone = null)
        {
            if (flight == null || flight.Rect == null) return;
            flight.ImpactSpinActive = true;
            flight.ImpactSpinDuration = durationSec > 0.0001f ? durationSec : CaptureImpactSpinMath.DurationSec();
            flight.ImpactSpinTimer = flight.ImpactSpinDuration;
            flight.ImpactSpinBaseAngle = flight.Angle;
            flight.ImpactSpinBasePos = flight.Pos;
            flight.ImpactSpinGmScale = gmScale > 0f ? gmScale : 1f;
            flight.OnImpactSpinDone = onDone;
            // Congela retarget hasta fin de spin.
            flight.Arrived = true;
            flight.Target = flight.Pos;
        }

        private Flight CreateFlight(Sprite sprite, Vector2 canvasPos, float angle, float startScale = 1f)
        {
            GameObject go = new GameObject("Flight", typeof(RectTransform));
            go.transform.SetParent(root, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(cardSize, cardSize);
            rect.anchoredPosition = canvasPos;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            float s = startScale <= 0f ? 1f : startScale;
            rect.localScale = new Vector3(s, s, 1f);

            TwoFaceCardVisual twoFace = TwoFaceCardVisual.EnsureOn(rect, cardSize, shadowOffset);
            twoFace.SetSprites(sprite, defaultBack);
            twoFace.SetFlipT(0f);

            return new Flight
            {
                Rect = rect,
                TwoFace = twoFace,
                Face = twoFace.Front,
                Shadow = twoFace.Shadow,
                Pos = canvasPos,
                Angle = angle,
                Scale = s,
                TargetScale = 1f,
                UniformScale = s
            };
        }

        public void Tick(float deltaTime)
        {
            // OnArrive / OnImpactSpinDone suelen llamar DestroyAll/Clear; diferir evita
            // ArgumentOutOfRange al seguir el for tras vaciar la lista.
            List<Action> deferred = null;
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                if (i < 0 || i >= flights.Count) continue;
                Flight f = flights[i];
                if (f == null || f.Rect == null)
                {
                    flights.RemoveAt(i);
                    continue;
                }

                if (f.ImpactSpinActive)
                {
                    Action spinDone = TickImpactSpin(f, deltaTime);
                    if (spinDone != null)
                    {
                        if (deferred == null) deferred = new List<Action>(4);
                        deferred.Add(spinDone);
                    }
                    continue;
                }

                if (f.FollowLead && f.Lead != null)
                {
                    f.Target = f.Lead.Pos + f.FollowOffset;
                    f.Arrived = false;
                }

                if (f.FlipActive && f.FlipT < 1f)
                {
                    f.FlipT = CardFlipMath.Advance(f.FlipT, f.FlipDurationSec, deltaTime);
                    if (f.TwoFace != null)
                    {
                        f.TwoFace.MinSquash = CardFlipMath.DefaultMinSquash;
                        if (f.TwoFace.FlipRoot != null)
                            f.TwoFace.FlipRoot.localScale = Vector3.one;
                        f.TwoFace.SetFlipT(f.FlipT);
                    }
                }

                if (!f.Arrived)
                {
                    f.Pos = CardMotionMath.StepToward(f.Pos, f.Target, f.Lerp, deltaTime);
                    f.Angle = CardMotionMath.StepAngle(f.Angle, f.TargetAngle, CardMotionMath.AngleLerpPerFrame, deltaTime);
                    float scaleT = CardMotionMath.FrameLerp(CardMotionMath.AngleLerpPerFrame, deltaTime);
                    f.Scale = Mathf.Lerp(f.Scale, f.TargetScale, scaleT);
                    f.UniformScale = f.Scale;
                    f.Rect.anchoredPosition = f.Pos;
                    f.Rect.localRotation = Quaternion.Euler(0, 0, f.Angle);
                    f.Rect.localScale = new Vector3(f.Scale, f.Scale, 1f);

                    if (!f.FollowLead && CardMotionMath.Arrived(f.Pos, f.Target, f.ArriveEps))
                    {
                        f.Pos = f.Target;
                        f.Angle = f.TargetAngle;
                        f.Scale = f.TargetScale;
                        f.UniformScale = f.Scale;
                        f.Rect.anchoredPosition = f.Pos;
                        f.Rect.localRotation = Quaternion.Euler(0, 0, f.Angle);
                        f.Rect.localScale = new Vector3(f.Scale, f.Scale, 1f);
                        f.Arrived = true;
                        if (f.FlipActive && f.TwoFace != null)
                        {
                            f.FlipT = 1f;
                            f.TwoFace.SetFlipT(1f);
                        }
                        Action cb = f.OnArrive;
                        f.OnArrive = null;
                        if (cb != null)
                        {
                            if (deferred == null) deferred = new List<Action>(4);
                            deferred.Add(cb);
                        }
                    }
                }
            }

            if (deferred == null) return;
            for (int j = 0; j < deferred.Count; j++)
            {
                Action a = deferred[j];
                if (a != null) a();
            }
        }

        /// <summary>Avanza spin; si terminó, devuelve el callback (no lo invoca).</summary>
        private static Action TickImpactSpin(Flight f, float deltaTime)
        {
            f.ImpactSpinTimer -= deltaTime;
            float t01 = CaptureImpactSpinMath.ProgressFromTimer(f.ImpactSpinTimer, f.ImpactSpinDuration);
            float angle = f.ImpactSpinBaseAngle + CaptureImpactSpinMath.AngleDeltaDegreesFromProgress(t01);
            float yOff = CaptureImpactSpinMath.HeightOffsetCanvas(t01, f.ImpactSpinGmScale);
            float sx, sy;
            CaptureImpactSpinMath.Scales(t01, out sx, out sy);

            f.Angle = angle;
            f.Pos = f.ImpactSpinBasePos + new Vector2(0f, yOff);
            f.Scale = (sx + sy) * 0.5f;
            f.UniformScale = f.Scale;
            f.Rect.anchoredPosition = f.Pos;
            f.Rect.localRotation = Quaternion.Euler(0, 0, angle);
            f.Rect.localScale = new Vector3(sx, sy, 1f);

            if (f.ImpactSpinTimer > 0f) return null;

            f.ImpactSpinActive = false;
            f.ImpactSpinTimer = 0f;
            f.Angle = f.ImpactSpinBaseAngle + CaptureImpactSpinMath.AngleDeltaDegrees(CaptureImpactSpinMath.DurationFrames);
            f.Pos = f.ImpactSpinBasePos;
            f.Scale = CaptureImpactSpinMath.BaseScale;
            f.TargetScale = CaptureImpactSpinMath.BaseScale;
            f.UniformScale = f.Scale;
            f.Rect.anchoredPosition = f.Pos;
            f.Rect.localRotation = Quaternion.Euler(0, 0, f.Angle);
            f.Rect.localScale = new Vector3(f.Scale, f.Scale, 1f);
            Action done = f.OnImpactSpinDone;
            f.OnImpactSpinDone = null;
            return done;
        }

        public void DestroyFlight(Flight flight)
        {
            if (flight == null) return;
            flights.Remove(flight);
            if (flight.Rect != null) UnityEngine.Object.Destroy(flight.Rect.gameObject);
        }

        public void DestroyAll()
        {
            Clear();
        }
    }
}
