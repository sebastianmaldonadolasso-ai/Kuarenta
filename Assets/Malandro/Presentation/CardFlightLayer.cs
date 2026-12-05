using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Capa UI de cartas en vuelo (mano→mesa, hold, captura→cartón).
    /// </summary>
    public sealed class CardFlightLayer
    {
        public sealed class Flight
        {
            public RectTransform Rect;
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
        }

        private readonly RectTransform root;
        private readonly List<Flight> flights = new List<Flight>();
        private readonly Vector2 shadowOffset;
        private readonly float cardSize;

        /// <param name="reuseParentAsRoot">
        /// Debe ser true con el <c>Card flights</c> del prefab. Ya no se crea el contenedor en Play.
        /// </param>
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

            // Migración: si el padre aún no es el contenedor, busca hijo serializado (no lo crea).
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

            GameObject shadowGo = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(rect, false);
            RectTransform shadowRect = shadowGo.GetComponent<RectTransform>();
            shadowRect.anchorMin = shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
            shadowRect.pivot = new Vector2(0.5f, 0.5f);
            shadowRect.sizeDelta = new Vector2(cardSize, cardSize);
            shadowRect.anchoredPosition = shadowOffset;
            Image shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = sprite;
            shadowImg.color = Color.black;
            shadowImg.preserveAspect = true;
            shadowImg.raycastTarget = false;

            GameObject faceGo = new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(rect, false);
            RectTransform faceRect = faceGo.GetComponent<RectTransform>();
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = Vector2.zero;
            faceRect.offsetMax = Vector2.zero;
            Image face = faceGo.GetComponent<Image>();
            face.sprite = sprite;
            face.preserveAspect = true;
            face.raycastTarget = false;

            return new Flight
            {
                Rect = rect,
                Face = face,
                Shadow = shadowImg,
                Pos = canvasPos,
                Angle = angle,
                Scale = s,
                TargetScale = 1f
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

                if (!f.Arrived)
                {
                    f.Pos = CardMotionMath.StepToward(f.Pos, f.Target, f.Lerp, deltaTime);
                    f.Angle = CardMotionMath.StepAngle(f.Angle, f.TargetAngle, CardMotionMath.AngleLerpPerFrame, deltaTime);
                    float scaleT = CardMotionMath.FrameLerp(CardMotionMath.AngleLerpPerFrame, deltaTime);
                    f.Scale = Mathf.Lerp(f.Scale, f.TargetScale, scaleT);
                    f.Rect.anchoredPosition = f.Pos;
                    f.Rect.localRotation = Quaternion.Euler(0, 0, f.Angle);
                    f.Rect.localScale = new Vector3(f.Scale, f.Scale, 1f);

                    if (!f.FollowLead && CardMotionMath.Arrived(f.Pos, f.Target, f.ArriveEps))
                    {
                        f.Pos = f.Target;
                        f.Angle = f.TargetAngle;
                        f.Scale = f.TargetScale;
                        f.Rect.anchoredPosition = f.Pos;
                        f.Rect.localRotation = Quaternion.Euler(0, 0, f.Angle);
                        f.Rect.localScale = new Vector3(f.Scale, f.Scale, 1f);
                        f.Arrived = true;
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
