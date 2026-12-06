using System.Collections.Generic;
using Malandro.App;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Badge −N, callout HIT, delta montón +N, shake score/retratos/mano, tint rosa y hitspark.
    /// Solo nodos serializados; no mueve anclas de diseño (solo sizeDelta del badge si settings lo pide).
    /// </summary>
    public sealed class DamageFeedbackView : MonoBehaviour
    {
        [Header("Settings")]
        public DamageFeedbackSettings Settings;

        [Header("Badge Us")]
        public RectTransform BadgeUsRoot;
        public Image BadgeUsImage;
        public Text BadgeUsLabel;

        [Header("Badge Them")]
        public RectTransform BadgeThemRoot;
        public Image BadgeThemImage;
        public Text BadgeThemLabel;

        [Header("Hit callout Us")]
        public RectTransform HitUsRoot;
        public Text HitUsNumber;
        public Text HitUsLabel;
        public Text HitUsSublabel;
        public Text HitUsBreakdown;

        [Header("Hit callout Them")]
        public RectTransform HitThemRoot;
        public Text HitThemNumber;
        public Text HitThemLabel;
        public Text HitThemSublabel;
        public Text HitThemBreakdown;

        [Header("Cartón +N")]
        public RectTransform CartonDeltaUsRoot;
        public Text CartonDeltaUsLabel;
        public RectTransform CartonDeltaThemRoot;
        public Text CartonDeltaThemLabel;

        [Header("Screen FX")]
        public RectTransform ScreenShakeTarget;
        public Image ChromaticOverlay;
        public Material ChromaticMaterial;
        public RectTransform ScoreUsShakeTarget;
        public RectTransform ScoreThemShakeTarget;
        public Graphic ScoreUsTintTarget;
        public Graphic ScoreThemTintTarget;
        public Image HitsparkUs;
        public Image HitsparkThem;
        public Sprite[] HitsparkFrames;

        [Header("Extra shake (retratos / paneles equipo)")]
        public RectTransform[] UsPortraitShakeTargets;
        public RectTransform[] ThemPortraitShakeTargets;

        private struct BadgeState
        {
            public bool Active;
            public float Timer;
            public float Y;
            public float SpeedY;
            public float BaseY;
            public float BaseX;
        }

        private struct CalloutState
        {
            public bool Active;
            public float Timer;
            public float Y;
            public float SpeedY;
            public float BaseY;
            public float ScaleBoost;
            public int Amount;
            public string Kind;
            public string Breakdown;
        }

        private struct CartonDeltaState
        {
            public bool Active;
            public float Timer;
            public float Y;
            public float SpeedY;
            public float BaseY;
        }

        private struct ShakeSlot
        {
            public RectTransform Target;
            public Vector2 Base;
            public bool BaseCached;
            public float Timer;
        }

        private BadgeState badgeUs;
        private BadgeState badgeThem;
        private CalloutState calloutUs;
        private CalloutState calloutThem;
        private CartonDeltaState cartonUs;
        private CartonDeltaState cartonThem;
        private float screenShakeTimer;
        private float screenShakeDuration;
        private float screenShakeIntensity;
        private Vector2 screenBase;
        private bool screenBaseCached;
        private float scoreUsShakeTimer;
        private float scoreThemShakeTimer;
        private Vector2 scoreUsBase;
        private Vector2 scoreThemBase;
        private bool scoreUsBaseCached;
        private bool scoreThemBaseCached;
        private Color scoreUsTintBase = Color.white;
        private Color scoreThemTintBase = Color.white;
        private bool scoreUsTintCached;
        private bool scoreThemTintCached;
        private float scoreUsTintTimer;
        private float scoreThemTintTimer;
        private float hitsparkUsFrame = -1f;
        private float hitsparkThemFrame = -1f;
        private readonly List<ShakeSlot> extraSlots = new List<ShakeSlot>(16);
        private readonly List<ShakeSlot> handSlots = new List<ShakeSlot>(8);
        private RectTransform[] handShakeTargets;
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int SplitId = Shader.PropertyToID("_SplitAmount");
        private static readonly int WobbleAmpId = Shader.PropertyToID("_WobbleAmp");
        private static readonly int WobbleSpeedId = Shader.PropertyToID("_WobbleSpeed");

        /// <summary>Cartas de mano actuales (Us). Se reasignan en cada daño; no serializar.</summary>
        public void SetHandShakeTargets(RectTransform[] targets)
        {
            handShakeTargets = targets;
        }

        public void PlayDamage(bool targetUs, int amount, string sublabelKind, string breakdown = null)
        {
            if (amount <= 0) return;
            DamageFeedbackSettings s = Settings != null ? Settings : null;
            float deltaDur = s != null ? s.DeltaDurationSec : DamageFeedbackMath.DeltaDurationSec;
            float calloutDur = s != null ? s.CalloutDurationSec : DamageFeedbackMath.CalloutDurationSec;
            float mergeWin = s != null ? s.CalloutMergeWindowSec : DamageFeedbackMath.CalloutMergeWindowSec;
            float speedBadge = s != null ? s.DeltaSpeedYCanvas : DamageFeedbackMath.DeltaSpeedYGm * 0.5f;
            float speedCallout = s != null ? s.CalloutSpeedYCanvas : DamageFeedbackMath.CalloutSpeedYGm * 0.5f;
            float pop = s != null ? s.CalloutScalePop : DamageFeedbackMath.CalloutScalePop;

            PlayBadge(targetUs, amount, deltaDur, speedBadge);
            PlayOrMergeCallout(targetUs, amount, sublabelKind, breakdown, calloutDur, mergeWin, speedCallout, pop);
            TriggerScreenShake();
            TriggerScoreShake(targetUs);
            TriggerPortraitShake(targetUs);
            if (targetUs) TriggerHandShake();
            TriggerScoreTint(targetUs);
            PlayHitspark(targetUs);
        }

        public void PlayCartonDelta(bool usTeam, int cardsAdded)
        {
            if (cardsAdded <= 0) return;
            RectTransform root = usTeam ? CartonDeltaUsRoot : CartonDeltaThemRoot;
            Text label = usTeam ? CartonDeltaUsLabel : CartonDeltaThemLabel;
            if (root == null || label == null) return;

            DamageFeedbackSettings s = Settings;
            float dur = s != null ? s.CartonDeltaDurationSec : DamageFeedbackMath.CartonDeltaDurationSec;
            float speed = s != null ? s.CartonDeltaSpeedYCanvas : DamageFeedbackMath.CartonDeltaSpeedYGm * 0.5f;

            CartonDeltaState st = usTeam ? cartonUs : cartonThem;
            if (!st.Active)
                st.BaseY = root.anchoredPosition.y;

            st.Active = true;
            st.Timer = dur;
            st.Y = st.BaseY;
            st.SpeedY = speed;
            root.gameObject.SetActive(true);
            label.text = DamageFeedbackMath.FormatDeltaText(cardsAdded, true);
            SetTextAlpha(label, 1f);
            root.anchoredPosition = new Vector2(root.anchoredPosition.x, st.Y);

            if (usTeam) cartonUs = st;
            else cartonThem = st;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            DamageFeedbackSettings s = Settings;
            float slowBadge = s != null ? s.DeltaSlowdown : DamageFeedbackMath.DeltaSlowdown;
            float fadeBadge = s != null ? s.DeltaFadeSec : DamageFeedbackMath.DeltaFadeSec;
            float slowCallout = s != null ? s.CalloutSlowdown : DamageFeedbackMath.CalloutSlowdown;
            float fadeCallout = s != null ? s.CalloutFadeSec : DamageFeedbackMath.CalloutFadeSec;
            float lerpCallout = s != null ? s.CalloutScaleLerp : DamageFeedbackMath.CalloutScaleLerp;
            float slowCarton = s != null ? s.CartonDeltaSlowdown : DamageFeedbackMath.CartonDeltaSlowdown;
            float fadeCarton = s != null ? s.CartonDeltaFadeSec : DamageFeedbackMath.CartonDeltaFadeSec;

            TickBadge(ref badgeUs, BadgeUsRoot, BadgeUsImage, BadgeUsLabel, slowBadge, fadeBadge, dt);
            TickBadge(ref badgeThem, BadgeThemRoot, BadgeThemImage, BadgeThemLabel, slowBadge, fadeBadge, dt);
            TickCallout(ref calloutUs, HitUsRoot, HitUsNumber, HitUsLabel, HitUsSublabel, HitUsBreakdown, slowCallout, fadeCallout, lerpCallout, dt);
            TickCallout(ref calloutThem, HitThemRoot, HitThemNumber, HitThemLabel, HitThemSublabel, HitThemBreakdown, slowCallout, fadeCallout, lerpCallout, dt);
            TickCartonDelta(ref cartonUs, CartonDeltaUsRoot, CartonDeltaUsLabel, slowCarton, fadeCarton, dt);
            TickCartonDelta(ref cartonThem, CartonDeltaThemRoot, CartonDeltaThemLabel, slowCarton, fadeCarton, dt);
            TickScreenShake(dt);
            TickScoreShake(dt);
            TickExtraSlots(extraSlots, s != null ? s.PortraitShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm * 0.5f,
                s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec, dt);
            TickExtraSlots(handSlots, s != null ? s.HandShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm * 0.5f,
                s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec, dt);
            TickScoreTint(dt);
            TickHitspark(dt);
        }

        private void PlayBadge(bool targetUs, int amount, float duration, float speedY)
        {
            RectTransform root = targetUs ? BadgeUsRoot : BadgeThemRoot;
            Image img = targetUs ? BadgeUsImage : BadgeThemImage;
            Text label = targetUs ? BadgeUsLabel : BadgeThemLabel;
            if (root == null || label == null) return;

            ApplyBadgeSizeIfNeeded(root);

            BadgeState st = targetUs ? badgeUs : badgeThem;
            if (!st.Active)
            {
                st.BaseX = root.anchoredPosition.x;
                st.BaseY = root.anchoredPosition.y;
            }

            float mergeWin = Settings != null ? Settings.CalloutMergeWindowSec : DamageFeedbackMath.CalloutMergeWindowSec;
            if (st.Active && st.Timer >= duration - mergeWin)
            {
                int prev = 0;
                string t = label.text;
                if (!string.IsNullOrEmpty(t) && t.Length > 1 && t[0] == '-')
                    int.TryParse(t.Substring(1), out prev);
                amount += prev;
            }

            st.Active = true;
            st.Timer = duration;
            st.Y = st.BaseY;
            st.SpeedY = speedY;
            root.gameObject.SetActive(true);
            label.text = DamageFeedbackMath.FormatDeltaText(amount, false);
            SetGraphicAlpha(img, label, 1f);
            root.anchoredPosition = new Vector2(st.BaseX, st.Y);

            if (targetUs) badgeUs = st;
            else badgeThem = st;
        }

        private void ApplyBadgeSizeIfNeeded(RectTransform root)
        {
            if (root == null || Settings == null || !Settings.ApplyBadgeSizeOnPlay) return;
            Vector2 size = Settings.BadgeSize;
            if (size.x <= 0f || size.y <= 0f) return;
            // Solo sizeDelta: no tocar anchoredPosition (ancla de Randi).
            if (root.sizeDelta != size)
                root.sizeDelta = size;
        }

        private void PlayOrMergeCallout(
            bool targetUs,
            int amount,
            string kind,
            string breakdown,
            float duration,
            float mergeWindow,
            float speedY,
            float pop)
        {
            RectTransform root = targetUs ? HitUsRoot : HitThemRoot;
            Text number = targetUs ? HitUsNumber : HitThemNumber;
            Text hitLabel = targetUs ? HitUsLabel : HitThemLabel;
            Text sub = targetUs ? HitUsSublabel : HitThemSublabel;
            Text bd = targetUs ? HitUsBreakdown : HitThemBreakdown;
            if (root == null || number == null) return;

            CalloutState st = targetUs ? calloutUs : calloutThem;
            if (!st.Active)
                st.BaseY = root.anchoredPosition.y;

            if (st.Active && HitCalloutRules.CanMerge(st.Timer, duration, mergeWindow))
            {
                st.Amount += amount;
                st.Kind = HitCalloutRules.MergeSublabelKind(st.Kind, kind);
                if (string.IsNullOrEmpty(breakdown))
                    st.Breakdown = string.Empty;
                else
                    st.Breakdown = breakdown;
            }
            else
            {
                st.Amount = amount;
                st.Kind = kind;
                st.Breakdown = breakdown ?? string.Empty;
            }

            st.Active = true;
            st.Timer = duration;
            st.Y = st.BaseY;
            st.SpeedY = speedY;
            st.ScaleBoost = pop;
            root.gameObject.SetActive(true);

            ApplyCalloutTexts(st, number, hitLabel, sub, bd);
            ApplyCalloutVisual(root, number, hitLabel, sub, bd, st, 1f);

            if (targetUs) calloutUs = st;
            else calloutThem = st;
        }

        private static void ApplyCalloutTexts(CalloutState st, Text number, Text hitLabel, Text sub, Text bd)
        {
            if (number != null) number.text = st.Amount.ToString();
            if (hitLabel != null)
            {
                string hit = I18nStub.T(HitCalloutRules.LabelKey);
                if (hit == HitCalloutRules.LabelKey) hit = HitCalloutRules.DefaultHitLabelEs();
                hitLabel.text = hit;
            }
            if (sub != null)
            {
                string key = HitCalloutRules.SublabelKey(st.Kind);
                string text = I18nStub.T(key);
                if (text == key) text = HitCalloutRules.DefaultSublabelEs(st.Kind);
                sub.text = text;
            }
            if (bd != null)
            {
                bd.text = st.Breakdown ?? string.Empty;
                bd.gameObject.SetActive(!string.IsNullOrEmpty(st.Breakdown));
            }
        }

        private void TickBadge(
            ref BadgeState st,
            RectTransform root,
            Image img,
            Text label,
            float slowdown,
            float fadeSec,
            float dt)
        {
            if (!st.Active || root == null) return;
            st.Timer -= dt;
            DamageFeedbackMath.StepFloatMotion(ref st.Y, ref st.SpeedY, slowdown, dt);
            float alpha = DamageFeedbackMath.AlphaForTimer(st.Timer, fadeSec);
            root.anchoredPosition = new Vector2(st.BaseX, st.Y);
            SetGraphicAlpha(img, label, alpha);
            if (st.Timer <= 0f)
            {
                st.Active = false;
                root.gameObject.SetActive(false);
                root.anchoredPosition = new Vector2(st.BaseX, st.BaseY);
            }
        }

        private void TickCallout(
            ref CalloutState st,
            RectTransform root,
            Text number,
            Text hitLabel,
            Text sub,
            Text bd,
            float slowdown,
            float fadeSec,
            float lerp,
            float dt)
        {
            if (!st.Active || root == null) return;
            st.Timer -= dt;
            DamageFeedbackMath.StepFloatMotion(ref st.Y, ref st.SpeedY, slowdown, dt);
            st.ScaleBoost = DamageFeedbackMath.ScaleBoostStep(st.ScaleBoost, lerp);
            float alpha = DamageFeedbackMath.AlphaForTimer(st.Timer, fadeSec);
            root.anchoredPosition = new Vector2(root.anchoredPosition.x, st.Y);
            ApplyCalloutVisual(root, number, hitLabel, sub, bd, st, alpha);
            if (st.Timer <= 0f)
            {
                st.Active = false;
                root.gameObject.SetActive(false);
                root.anchoredPosition = new Vector2(root.anchoredPosition.x, st.BaseY);
                root.localScale = Vector3.one;
            }
        }

        private void TickCartonDelta(
            ref CartonDeltaState st,
            RectTransform root,
            Text label,
            float slowdown,
            float fadeSec,
            float dt)
        {
            if (!st.Active || root == null) return;
            st.Timer -= dt;
            DamageFeedbackMath.StepFloatMotion(ref st.Y, ref st.SpeedY, slowdown, dt);
            float alpha = DamageFeedbackMath.AlphaForTimer(st.Timer, fadeSec);
            root.anchoredPosition = new Vector2(root.anchoredPosition.x, st.Y);
            SetTextAlpha(label, alpha);
            if (st.Timer <= 0f)
            {
                st.Active = false;
                root.gameObject.SetActive(false);
                root.anchoredPosition = new Vector2(root.anchoredPosition.x, st.BaseY);
            }
        }

        private static void ApplyCalloutVisual(
            RectTransform root,
            Text number,
            Text hitLabel,
            Text sub,
            Text bd,
            CalloutState st,
            float alpha)
        {
            float scale = 1f + st.ScaleBoost;
            root.localScale = new Vector3(scale, scale, 1f);
            SetTextAlpha(number, alpha);
            SetTextAlpha(hitLabel, alpha);
            SetTextAlpha(sub, alpha);
            SetTextAlpha(bd, alpha);
        }

        private void TriggerScreenShake()
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.ScreenShakeEnabled) return;
            if (ScreenShakeTarget == null) return;
            if (!screenBaseCached)
            {
                screenBase = ScreenShakeTarget.anchoredPosition;
                screenBaseCached = true;
            }
            screenShakeDuration = s != null ? s.ScreenShakeDurationSec : ScreenDamageFxMath.DefaultShakeDurationSec;
            if (s != null && s.ChromaticDurationSec > screenShakeDuration)
                screenShakeDuration = s.ChromaticDurationSec;
            screenShakeIntensity = s != null ? s.ScreenShakeIntensityCanvas : ScreenDamageFxMath.DefaultShakeIntensityCanvas;
            screenShakeTimer = Mathf.Max(screenShakeTimer, screenShakeDuration);
            ApplyChromaticShaderParams();
        }

        private void TriggerScoreShake(bool targetUs)
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.ScorePanelShakeEnabled) return;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;
            if (targetUs)
            {
                if (ScoreUsShakeTarget == null) return;
                if (!scoreUsBaseCached)
                {
                    scoreUsBase = ScoreUsShakeTarget.anchoredPosition;
                    scoreUsBaseCached = true;
                }
                scoreUsShakeTimer = Mathf.Max(scoreUsShakeTimer, dur);
            }
            else
            {
                if (ScoreThemShakeTarget == null) return;
                if (!scoreThemBaseCached)
                {
                    scoreThemBase = ScoreThemShakeTarget.anchoredPosition;
                    scoreThemBaseCached = true;
                }
                scoreThemShakeTimer = Mathf.Max(scoreThemShakeTimer, dur);
            }
        }

        private void TriggerPortraitShake(bool targetUs)
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.PortraitShakeEnabled) return;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;
            RectTransform[] arr = targetUs ? UsPortraitShakeTargets : ThemPortraitShakeTargets;
            ArmExtraSlots(extraSlots, arr, dur);
        }

        private void TriggerHandShake()
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.HandShakeOnDamageUs) return;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;
            ArmExtraSlots(handSlots, handShakeTargets, dur);
        }

        private static void ArmExtraSlots(List<ShakeSlot> slots, RectTransform[] targets, float duration)
        {
            if (targets == null || targets.Length == 0) return;
            for (int i = 0; i < targets.Length; i++)
            {
                RectTransform rt = targets[i];
                if (rt == null) continue;
                int found = -1;
                for (int s = 0; s < slots.Count; s++)
                {
                    if (slots[s].Target == rt) { found = s; break; }
                }
                ShakeSlot slot;
                if (found >= 0) slot = slots[found];
                else
                {
                    slot = new ShakeSlot { Target = rt };
                    found = -1;
                }
                if (!slot.BaseCached)
                {
                    slot.Base = rt.anchoredPosition;
                    slot.BaseCached = true;
                }
                slot.Timer = Mathf.Max(slot.Timer, duration);
                if (found >= 0) slots[found] = slot;
                else slots.Add(slot);
            }
        }

        private void TriggerScoreTint(bool targetUs)
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.ScoreHitTintEnabled) return;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;
            Graphic g = targetUs ? ScoreUsTintTarget : ScoreThemTintTarget;
            if (g == null)
            {
                RectTransform score = targetUs ? ScoreUsShakeTarget : ScoreThemShakeTarget;
                if (score != null) g = score.GetComponent<Graphic>();
            }
            if (g == null) return;
            if (targetUs)
            {
                if (!scoreUsTintCached)
                {
                    scoreUsTintBase = g.color;
                    scoreUsTintCached = true;
                }
                ScoreUsTintTarget = g;
                scoreUsTintTimer = Mathf.Max(scoreUsTintTimer, dur);
            }
            else
            {
                if (!scoreThemTintCached)
                {
                    scoreThemTintBase = g.color;
                    scoreThemTintCached = true;
                }
                ScoreThemTintTarget = g;
                scoreThemTintTimer = Mathf.Max(scoreThemTintTimer, dur);
            }
        }

        private void PlayHitspark(bool targetUs)
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.HitsparkEnabled) return;
            Image img = targetUs ? HitsparkUs : HitsparkThem;
            if (img == null) return;
            Sprite[] frames = HitsparkFrames;
            if (frames == null || frames.Length == 0) return;
            img.gameObject.SetActive(true);
            img.enabled = true;
            img.sprite = frames[0];
            float scale = s != null ? s.HitsparkScale : 0.5f;
            img.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (targetUs) hitsparkUsFrame = 0f;
            else hitsparkThemFrame = 0f;
        }

        private void TickScreenShake(float dt)
        {
            if (ScreenShakeTarget == null)
            {
                if (screenShakeTimer > 0f)
                {
                    screenShakeTimer -= dt;
                    float maxCa = Settings != null ? Settings.ChromaticMaxIntensity : ScreenDamageFxMath.DefaultMaxChromatic;
                    float ca = ScreenDamageFxMath.ChromaticIntensity(Mathf.Max(0f, screenShakeTimer), screenShakeDuration, maxCa);
                    SetChromatic(ca);
                }
                return;
            }
            DamageFeedbackSettings s = Settings;
            float maxChromatic = s != null ? s.ChromaticMaxIntensity : ScreenDamageFxMath.DefaultMaxChromatic;

            if (screenShakeTimer > 0f)
            {
                screenShakeTimer -= dt;
                float force = ScreenDamageFxMath.ShakeForce(screenShakeIntensity, Mathf.Max(0f, screenShakeTimer), screenShakeDuration);
                float ox = ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f));
                float oy = ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f));
                ScreenShakeTarget.anchoredPosition = screenBase + new Vector2(ox, oy);
                float ca = ScreenDamageFxMath.ChromaticIntensity(Mathf.Max(0f, screenShakeTimer), screenShakeDuration, maxChromatic);
                SetChromatic(ca);
            }
            else if (screenBaseCached)
            {
                ScreenShakeTarget.anchoredPosition = screenBase;
                SetChromatic(0f);
            }
        }

        private void TickScoreShake(float dt)
        {
            DamageFeedbackSettings s = Settings;
            float intensity = s != null ? s.ScoreShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm * 0.5f;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;

            if (ScoreUsShakeTarget != null && scoreUsShakeTimer > 0f)
            {
                scoreUsShakeTimer -= dt;
                float force = ScreenDamageFxMath.ShakeForce(intensity, Mathf.Max(0f, scoreUsShakeTimer), dur);
                ScoreUsShakeTarget.anchoredPosition = scoreUsBase + new Vector2(
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)),
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)));
                if (scoreUsShakeTimer <= 0f) ScoreUsShakeTarget.anchoredPosition = scoreUsBase;
            }

            if (ScoreThemShakeTarget != null && scoreThemShakeTimer > 0f)
            {
                scoreThemShakeTimer -= dt;
                float force = ScreenDamageFxMath.ShakeForce(intensity, Mathf.Max(0f, scoreThemShakeTimer), dur);
                ScoreThemShakeTarget.anchoredPosition = scoreThemBase + new Vector2(
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)),
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)));
                if (scoreThemShakeTimer <= 0f) ScoreThemShakeTarget.anchoredPosition = scoreThemBase;
            }
        }

        private static void TickExtraSlots(List<ShakeSlot> slots, float intensity, float duration, float dt)
        {
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                ShakeSlot slot = slots[i];
                if (slot.Target == null || slot.Timer <= 0f)
                {
                    if (slot.Target != null && slot.BaseCached)
                        slot.Target.anchoredPosition = slot.Base;
                    slots.RemoveAt(i);
                    continue;
                }
                slot.Timer -= dt;
                float force = ScreenDamageFxMath.ShakeForce(intensity, Mathf.Max(0f, slot.Timer), duration);
                slot.Target.anchoredPosition = slot.Base + new Vector2(
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)),
                    ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f)));
                if (slot.Timer <= 0f)
                {
                    slot.Target.anchoredPosition = slot.Base;
                    slots.RemoveAt(i);
                }
                else slots[i] = slot;
            }
        }

        private void TickScoreTint(float dt)
        {
            DamageFeedbackSettings s = Settings;
            float mixMax = s != null ? s.ScoreHitTintMix : DamageFeedbackMath.ScoreHitTintMix;
            float dur = s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec;

            if (scoreUsTintTimer > 0f) scoreUsTintTimer -= dt;
            if (scoreThemTintTimer > 0f) scoreThemTintTimer -= dt;

            if (ScoreUsTintTarget != null && scoreUsTintTimer > 0f)
            {
                float r, g, b;
                DamageFeedbackMath.ScoreHitTintRgb(scoreUsTintTimer, dur, mixMax, out r, out g, out b);
                Color baseC = scoreUsTintCached ? scoreUsTintBase : Color.white;
                ScoreUsTintTarget.color = new Color(baseC.r * r, baseC.g * g, baseC.b * b, baseC.a);
            }
            else if (ScoreUsTintTarget != null && scoreUsTintCached)
                ScoreUsTintTarget.color = scoreUsTintBase;

            if (ScoreThemTintTarget != null && scoreThemTintTimer > 0f)
            {
                float r, g, b;
                DamageFeedbackMath.ScoreHitTintRgb(scoreThemTintTimer, dur, mixMax, out r, out g, out b);
                Color baseC = scoreThemTintCached ? scoreThemTintBase : Color.white;
                ScoreThemTintTarget.color = new Color(baseC.r * r, baseC.g * g, baseC.b * b, baseC.a);
            }
            else if (ScoreThemTintTarget != null && scoreThemTintCached)
                ScoreThemTintTarget.color = scoreThemTintBase;
        }

        private void TickHitspark(float dt)
        {
            DamageFeedbackSettings s = Settings;
            float speed = s != null ? s.HitsparkFrameSpeed : DamageFeedbackMath.HitsparkFrameSpeedPerSec;
            // GM suma speed por step @60 → por segundo = speed * 60 si speed era 15/60.
            // Settings.HitsparkFrameSpeed ya es 15/60 (avance de índice por frame a 60fps) → *60 = índices/seg.
            float framesPerSec = speed <= 1f ? speed * 60f : speed;
            TickHitsparkSide(ref hitsparkUsFrame, HitsparkUs, framesPerSec, dt);
            TickHitsparkSide(ref hitsparkThemFrame, HitsparkThem, framesPerSec, dt);
        }

        private void TickHitsparkSide(ref float frame, Image img, float framesPerSec, float dt)
        {
            if (frame < 0f || img == null) return;
            Sprite[] frames = HitsparkFrames;
            if (frames == null || frames.Length == 0)
            {
                frame = -1f;
                img.gameObject.SetActive(false);
                return;
            }
            frame += framesPerSec * dt;
            int idx = Mathf.FloorToInt(frame);
            if (idx >= frames.Length)
            {
                frame = -1f;
                img.gameObject.SetActive(false);
                return;
            }
            if (frames[idx] != null) img.sprite = frames[idx];
        }

        private void ApplyChromaticShaderParams()
        {
            Material mat = ChromaticMaterial;
            if (mat == null && ChromaticOverlay != null) mat = ChromaticOverlay.material;
            if (mat == null) return;
            DamageFeedbackSettings s = Settings;
            if (s == null) return;
            if (mat.HasProperty(SplitId)) mat.SetFloat(SplitId, s.ChromaticSplitAmount);
            if (mat.HasProperty(WobbleAmpId)) mat.SetFloat(WobbleAmpId, s.ChromaticWobbleAmp);
            if (mat.HasProperty(WobbleSpeedId)) mat.SetFloat(WobbleSpeedId, s.ChromaticWobbleSpeed);
        }

        private void SetChromatic(float intensity)
        {
            if (ChromaticOverlay != null)
            {
                bool suppressWhite = Settings == null || Settings.ChromaticSuppressWhiteFlash;
                if (suppressWhite)
                {
                    Color c = ChromaticOverlay.color;
                    c.r = 1f;
                    c.g = 1f;
                    c.b = 1f;
                    c.a = 0f;
                    ChromaticOverlay.color = c;
                }

                bool on = intensity > 0.001f;
                if (ChromaticOverlay.gameObject.activeSelf != on)
                    ChromaticOverlay.gameObject.SetActive(on);
            }

            Material mat = ChromaticMaterial;
            if (mat == null && ChromaticOverlay != null) mat = ChromaticOverlay.material;
            if (mat != null) mat.SetFloat(IntensityId, intensity);
        }

        private static void SetGraphicAlpha(Image img, Text label, float alpha)
        {
            if (img != null)
            {
                Color c = img.color;
                c.a = alpha;
                img.color = c;
            }
            SetTextAlpha(label, alpha);
        }

        private static void SetTextAlpha(Text t, float alpha)
        {
            if (t == null) return;
            Color c = t.color;
            c.a = alpha;
            t.color = c;
        }
    }
}
