using Malandro.App;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Badge −N, callout HIT y shake/CA de pantalla. Solo usa nodos serializados en el prefab.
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

        [Header("Screen FX")]
        public RectTransform ScreenShakeTarget;
        public Image ChromaticOverlay;
        public Material ChromaticMaterial;
        public RectTransform ScoreUsShakeTarget;
        public RectTransform ScoreThemShakeTarget;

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

        private BadgeState badgeUs;
        private BadgeState badgeThem;
        private CalloutState calloutUs;
        private CalloutState calloutThem;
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
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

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

            TickBadge(ref badgeUs, BadgeUsRoot, BadgeUsImage, BadgeUsLabel, slowBadge, fadeBadge, dt);
            TickBadge(ref badgeThem, BadgeThemRoot, BadgeThemImage, BadgeThemLabel, slowBadge, fadeBadge, dt);
            TickCallout(ref calloutUs, HitUsRoot, HitUsNumber, HitUsLabel, HitUsSublabel, HitUsBreakdown, slowCallout, fadeCallout, lerpCallout, dt);
            TickCallout(ref calloutThem, HitThemRoot, HitThemNumber, HitThemLabel, HitThemSublabel, HitThemBreakdown, slowCallout, fadeCallout, lerpCallout, dt);
            TickScreenShake(dt);
            TickScoreShake(dt);
        }

        private void PlayBadge(bool targetUs, int amount, float duration, float speedY)
        {
            RectTransform root = targetUs ? BadgeUsRoot : BadgeThemRoot;
            Image img = targetUs ? BadgeUsImage : BadgeThemImage;
            Text label = targetUs ? BadgeUsLabel : BadgeThemLabel;
            if (root == null || label == null) return;

            BadgeState st = targetUs ? badgeUs : badgeThem;
            if (!st.Active)
            {
                st.BaseX = root.anchoredPosition.x;
                st.BaseY = root.anchoredPosition.y;
            }

            // Merge cercano: sumar cantidad en el mismo badge si aún está fresco.
            if (st.Active && st.Timer >= duration - DamageFeedbackMath.CalloutMergeWindowSec)
            {
                // Relee el número actual del label si es "-N".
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
            screenShakeIntensity = s != null ? s.ScreenShakeIntensityCanvas : ScreenDamageFxMath.DefaultShakeIntensityCanvas;
            screenShakeTimer = Mathf.Max(screenShakeTimer, screenShakeDuration);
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

        private void TickScreenShake(float dt)
        {
            if (ScreenShakeTarget == null) return;
            DamageFeedbackSettings s = Settings;
            float maxCa = s != null ? s.ChromaticMaxIntensity : ScreenDamageFxMath.DefaultMaxChromatic;

            if (screenShakeTimer > 0f)
            {
                screenShakeTimer -= dt;
                float force = ScreenDamageFxMath.ShakeForce(screenShakeIntensity, Mathf.Max(0f, screenShakeTimer), screenShakeDuration);
                float ox = ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f));
                float oy = ScreenDamageFxMath.AxisOffset(force, Random.Range(-1f, 1f));
                ScreenShakeTarget.anchoredPosition = screenBase + new Vector2(ox, oy);
                float ca = ScreenDamageFxMath.ChromaticIntensity(Mathf.Max(0f, screenShakeTimer), screenShakeDuration, maxCa);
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

        private void SetChromatic(float intensity)
        {
            if (ChromaticOverlay != null)
            {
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
