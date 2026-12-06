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

        public void Spawn(Sprite sprite, Vector2 canvasPos, float angle, Vector2 target, float targetAngle,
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
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight f = flights[i];
                if (f.Rect == null)
                {
                    flights.RemoveAt(i);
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
                        // UniformScale en FlipRoot vía Apply tras fijar scale Y=1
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
                        if (cb != null) cb();
                    }
                }
            }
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
