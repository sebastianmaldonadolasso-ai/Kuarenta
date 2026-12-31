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
            public bool PoisonLook;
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

        private sealed class DamageParticleRequest
        {
            public Vector2 SourceCanvas;
            public bool TargetUs;
            public RectTransform HealthTarget;
            public System.Action OnComplete;
            public float HoldAtSourceSec;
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
        private Color badgeUsImageBase = Color.white;
        private Color badgeThemImageBase = Color.white;
        private Color badgeUsTextBase = Color.white;
        private Color badgeThemTextBase = Color.white;
        private Vector2 badgeUsSizeBase;
        private Vector2 badgeThemSizeBase;
        private int badgeUsFontBase;
        private int badgeThemFontBase;
        private int badgeUsMaxBase;
        private int badgeThemMaxBase;
        private bool badgeUsLookCached;
        private bool badgeThemLookCached;
        private Sprite badgeUsSpriteBase;
        private Sprite badgeThemSpriteBase;
        private Material badgeUsMaterialBase;
        private Material badgeThemMaterialBase;
        private Material poisonBadgeMat;
        private float scoreUsTintTimer;
        private float scoreThemTintTimer;
        private float hitsparkUsFrame = -1f;
        private float hitsparkThemFrame = -1f;
        private System.Action hitsparkUsCompleted;
        private System.Action hitsparkThemCompleted;
        private Sprite[] damageParticleBodyFrames;
        private Sprite[] damageParticleHeadFrames;
        private RectTransform damageParticleCanvasRoot;
        private readonly Queue<DamageParticleRequest> damageParticleQueue = new Queue<DamageParticleRequest>();
        private readonly Image[] damageParticleBody = new Image[5];
        private Image damageParticleHead;
        private bool damageParticlePoolReconciled;
        private DamageParticleRequest activeDamageParticle;
        private Vector2 damageParticleSource;
        private Vector2 damageParticleTarget;
        private Vector2 damageParticleControl;
        private float damageParticleElapsed;
        private float damageParticleHoldSec;
        private float damageParticleDuration;
        private float damageParticlePathLength;
        private bool damageParticleHeadReachedTarget;
        private bool damageParticleHitsparkFinished;
        private const float DamageParticleSpawnDurationSec = 0.5f;
        private const float DamageParticleSpawnStartScale = 0.05f;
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

        public void PlayDamage(
            bool targetUs,
            int amount,
            string sublabelKind,
            string breakdown = null,
            RectTransform healthTarget = null,
            bool playHitspark = true)
        {
            if (amount <= 0) return;
            DamageFeedbackSettings s = Settings != null ? Settings : null;
            float deltaDur = s != null ? s.DeltaDurationSec : DamageFeedbackMath.DeltaDurationSec;
            float calloutDur = s != null ? s.CalloutDurationSec : DamageFeedbackMath.CalloutDurationSec;
            float mergeWin = s != null ? s.CalloutMergeWindowSec : DamageFeedbackMath.CalloutMergeWindowSec;
            float speedBadge = s != null ? s.DeltaSpeedYCanvas : DamageFeedbackMath.DeltaSpeedYGm;
            float speedCallout = s != null ? s.CalloutSpeedYCanvas : DamageFeedbackMath.CalloutSpeedYGm;
            float pop = s != null ? s.CalloutScalePop : DamageFeedbackMath.CalloutScalePop;

            bool poison = sublabelKind == HitCalloutRules.KindVeneno;
            PlayBadge(targetUs, amount, deltaDur, speedBadge, poison);
            if (!poison)
                PlayOrMergeCallout(targetUs, amount, sublabelKind, breakdown, calloutDur, mergeWin, speedCallout, pop);
            TriggerScreenShake();
            TriggerScoreShake(targetUs);
            TriggerPortraitShake(targetUs);
            if (targetUs) TriggerHandShake();
            if (!poison) TriggerScoreTint(targetUs);
            if (playHitspark && !poison) PlayHitspark(targetUs, healthTarget, null);
        }

        public void SetDamageParticleFrames(
            Sprite[] bodyFrames,
            Sprite[] headFrames,
            RectTransform canvasCoordinateRoot)
        {
            damageParticleBodyFrames = bodyFrames;
            damageParticleHeadFrames = headFrames;
            damageParticleCanvasRoot = canvasCoordinateRoot;
        }

        public bool PlayDamageTravel(
            Vector2 sourceCanvas,
            bool targetUs,
            RectTransform healthTarget,
            System.Action onComplete,
            float holdAtSourceSec = 0f)
        {
            if (healthTarget == null
                || damageParticleBodyFrames == null || damageParticleBodyFrames.Length == 0
                || damageParticleHeadFrames == null || damageParticleHeadFrames.Length == 0
                || !EnsureDamageParticlePool())
                return false;

            damageParticleQueue.Enqueue(new DamageParticleRequest
            {
                SourceCanvas = sourceCanvas,
                TargetUs = targetUs,
                HealthTarget = healthTarget,
                OnComplete = onComplete,
                HoldAtSourceSec = Mathf.Max(0f, holdAtSourceSec)
            });
            if (activeDamageParticle == null)
                StartNextDamageParticle();
            return true;
        }

        public void CancelDamageParticleSequences()
        {
            damageParticleQueue.Clear();
            activeDamageParticle = null;
            damageParticleElapsed = 0f;
            damageParticleHeadReachedTarget = false;
            damageParticleHitsparkFinished = false;
            HideDamageParticlePool();
            hitsparkUsFrame = -1f;
            hitsparkThemFrame = -1f;
            hitsparkUsCompleted = null;
            hitsparkThemCompleted = null;
            if (HitsparkUs != null) HitsparkUs.gameObject.SetActive(false);
            if (HitsparkThem != null) HitsparkThem.gameObject.SetActive(false);
        }

        public void PlayCartonDelta(bool usTeam, int cardsAdded)
        {
            if (cardsAdded <= 0) return;
            RectTransform root = usTeam ? CartonDeltaUsRoot : CartonDeltaThemRoot;
            Text label = usTeam ? CartonDeltaUsLabel : CartonDeltaThemLabel;
            if (root == null || label == null) return;

            DamageFeedbackSettings s = Settings;
            float dur = s != null ? s.CartonDeltaDurationSec : DamageFeedbackMath.CartonDeltaDurationSec;
            float speed = s != null ? s.CartonDeltaSpeedYCanvas : DamageFeedbackMath.CartonDeltaSpeedYGm;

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
            TickExtraSlots(extraSlots, s != null ? s.PortraitShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm,
                s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec, dt);
            TickExtraSlots(handSlots, s != null ? s.HandShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm,
                s != null ? s.ScoreShakeDurationSec : DamageFeedbackMath.ScoreShakeDurationSec, dt);
            TickScoreTint(dt);
            TickHitspark(dt);
            TickDamageParticles(dt);
        }

        private void PlayBadge(bool targetUs, int amount, float duration, float speedY, bool poison)
        {
            RectTransform root = targetUs ? BadgeUsRoot : BadgeThemRoot;
            Image img = targetUs ? BadgeUsImage : BadgeThemImage;
            Text label = targetUs ? BadgeUsLabel : BadgeThemLabel;
            if (root == null || label == null) return;

            CacheBadgeLook(targetUs, root, img, label);
            BadgeState st = targetUs ? badgeUs : badgeThem;
            if (!st.Active)
            {
                st.BaseX = root.anchoredPosition.x;
                st.BaseY = root.anchoredPosition.y;
            }

            float mergeWin = Settings != null ? Settings.CalloutMergeWindowSec : DamageFeedbackMath.CalloutMergeWindowSec;
            if (st.Active && st.PoisonLook == poison && st.Timer >= duration - mergeWin)
            {
                int prev = 0;
                string t = label.text;
                if (!string.IsNullOrEmpty(t) && t.Length > 1 && t[0] == '-')
                    int.TryParse(t.Substring(1), out prev);
                amount += prev;
            }

            st.Active = true;
            st.PoisonLook = poison;
            st.Timer = duration;
            st.Y = st.BaseY;
            st.SpeedY = speedY;
            root.gameObject.SetActive(true);
            label.text = DamageFeedbackMath.FormatDeltaText(amount, false);
            ApplyBadgeLook(targetUs, root, img, label, poison);
            SetGraphicAlpha(img, label, 1f);
            root.anchoredPosition = new Vector2(st.BaseX, st.Y);

            if (targetUs) badgeUs = st;
            else badgeThem = st;
        }

        private void CacheBadgeLook(bool targetUs, RectTransform root, Image img, Text label)
        {
            if (targetUs)
            {
                if (badgeUsLookCached) return;
                if (img != null)
                {
                    badgeUsImageBase = img.color;
                    badgeUsSpriteBase = img.sprite;
                    badgeUsMaterialBase = img.material;
                }
                if (label != null)
                {
                    badgeUsTextBase = label.color;
                    badgeUsFontBase = label.fontSize;
                    badgeUsMaxBase = label.resizeTextMaxSize;
                }
                badgeUsSizeBase = root.sizeDelta;
                badgeUsLookCached = true;
            }
            else
            {
                if (badgeThemLookCached) return;
                if (img != null)
                {
                    badgeThemImageBase = img.color;
                    badgeThemSpriteBase = img.sprite;
                    badgeThemMaterialBase = img.material;
                }
                if (label != null)
                {
                    badgeThemTextBase = label.color;
                    badgeThemFontBase = label.fontSize;
                    badgeThemMaxBase = label.resizeTextMaxSize;
                }
                badgeThemSizeBase = root.sizeDelta;
                badgeThemLookCached = true;
            }
        }

        private void ApplyBadgeLook(bool targetUs, RectTransform root, Image img, Text label, bool poison)
        {
            RestoreBadgeLook(targetUs, root, img, label);
            ApplyBadgeSizeIfNeeded(root);
            if (!poison) return;
            if (img != null)
            {
                Color poisonColor = Settings != null ? Settings.PoisonBadgeColor : new Color(0.18f, 0.62f, 0.22f, 1f);
                Material recolor = PoisonBadgeMaterial();
                if (recolor != null)
                {
                    recolor.SetColor("_Color", poisonColor);
                    img.material = recolor;
                    // Blanco: el shader pinta el sprite. El alfa del Image sigue el fade.
                    Color keep = img.color;
                    keep.r = 1f;
                    keep.g = 1f;
                    keep.b = 1f;
                    img.color = keep;
                }
                else
                    img.color = poisonColor;
            }
            if (label != null)
                label.color = Settings != null ? Settings.PoisonBadgeTextColor : Color.white;
        }

        private Material PoisonBadgeMaterial()
        {
            if (poisonBadgeMat != null) return poisonBadgeMat;
            Material src = Resources.Load<Material>("Malandro/UIPoisonBadgeRecolor");
            if (src == null)
            {
                Shader shader = Shader.Find("Malandro/UIPoisonBadgeRecolor");
                if (shader == null) return null;
                src = new Material(shader);
            }
            poisonBadgeMat = new Material(src);
            poisonBadgeMat.name = "UIPoisonBadgeRecolor (runtime)";
            return poisonBadgeMat;
        }

        private void RestoreBadgeLook(bool targetUs, RectTransform root, Image img, Text label)
        {
            if (targetUs ? !badgeUsLookCached : !badgeThemLookCached) return;
            if (root != null) root.sizeDelta = targetUs ? badgeUsSizeBase : badgeThemSizeBase;
            if (img != null)
            {
                img.color = targetUs ? badgeUsImageBase : badgeThemImageBase;
                img.sprite = targetUs ? badgeUsSpriteBase : badgeThemSpriteBase;
                img.material = targetUs ? badgeUsMaterialBase : badgeThemMaterialBase;
            }
            if (label != null)
            {
                label.color = targetUs ? badgeUsTextBase : badgeThemTextBase;
                label.fontSize = targetUs ? badgeUsFontBase : badgeThemFontBase;
                label.resizeTextMaxSize = targetUs ? badgeUsMaxBase : badgeThemMaxBase;
            }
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
                bool poison = st.PoisonLook;
                st.PoisonLook = false;
                root.gameObject.SetActive(false);
                root.anchoredPosition = new Vector2(st.BaseX, st.BaseY);
                if (poison) RestoreBadgeLook(root == BadgeUsRoot, root, img, label);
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

        private void PlayHitspark(bool targetUs, RectTransform healthTarget, System.Action onComplete)
        {
            DamageFeedbackSettings s = Settings;
            if (s != null && !s.HitsparkEnabled)
            {
                if (onComplete != null) onComplete();
                return;
            }
            Image img = targetUs ? HitsparkUs : HitsparkThem;
            if (img == null)
            {
                if (onComplete != null) onComplete();
                return;
            }
            Sprite[] frames = HitsparkFrames;
            if (frames == null || frames.Length == 0)
            {
                if (onComplete != null) onComplete();
                return;
            }
            if (healthTarget != null)
            {
                img.rectTransform.position = healthTarget.TransformPoint(healthTarget.rect.center);
                img.rectTransform.SetAsLastSibling();
                img.rectTransform.sizeDelta = healthTarget.rect.size;
            }
            img.gameObject.SetActive(true);
            img.enabled = true;
            img.sprite = frames[0];
            float scale = s != null ? s.HitsparkScale : 1.5f;
            img.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (targetUs)
            {
                hitsparkUsCompleted += onComplete;
                hitsparkUsFrame = 0f;
            }
            else
            {
                hitsparkThemCompleted += onComplete;
                hitsparkThemFrame = 0f;
            }
        }

        private bool EnsureDamageParticlePool()
        {
            RectTransform root = transform as RectTransform;
            if (root == null) return false;
            for (int i = 0; i < damageParticleBody.Length; i++)
            {
                if (damageParticleBody[i] == null)
                    damageParticleBody[i] = FindOrCreateDamageParticleImage(root, "DamageParticleBody_" + (i + 1));
                if (damageParticleBody[i] == null) return false;
            }
            if (damageParticleHead == null)
                damageParticleHead = FindOrCreateDamageParticleImage(root, "DamageParticleHead");
            if (damageParticleHead == null) return false;
            if (!damageParticlePoolReconciled)
            {
                for (int i = 0; i < damageParticleBody.Length; i++)
                    RemoveDuplicateDamageParticleImages(root, damageParticleBody[i]);
                RemoveDuplicateDamageParticleImages(root, damageParticleHead);
                damageParticlePoolReconciled = true;
            }
            return true;
        }

        private static void RemoveDuplicateDamageParticleImages(RectTransform parent, Image keep)
        {
            if (parent == null || keep == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name != keep.name || child.gameObject == keep.gameObject) continue;
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        private static Image FindOrCreateDamageParticleImage(RectTransform parent, string name)
        {
            Image found = null;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name) continue;
                Image candidate = child.GetComponent<Image>();
                if (found == null && candidate != null)
                    found = candidate;
            }

            if (found == null) found = CreateDamageParticleImage(parent, name);
            if (found != null)
            {
                RectTransform rect = found.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                found.preserveAspect = true;
                found.raycastTarget = false;
                found.enabled = false;
                found.gameObject.SetActive(false);
            }
            return found;
        }

        private static Image CreateDamageParticleImage(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
            Image image = go.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            go.SetActive(false);
            return image;
        }

        private void StartNextDamageParticle()
        {
            if (activeDamageParticle != null || damageParticleQueue.Count == 0) return;
            RectTransform root = transform as RectTransform;
            if (root == null) return;

            activeDamageParticle = damageParticleQueue.Dequeue();
            RectTransform coordinateRoot = damageParticleCanvasRoot != null
                ? damageParticleCanvasRoot
                : root;
            Vector3 sourceWorld = coordinateRoot.TransformPoint(activeDamageParticle.SourceCanvas);
            Vector3 targetWorld = activeDamageParticle.HealthTarget.TransformPoint(
                activeDamageParticle.HealthTarget.rect.center);
            damageParticleSource = (Vector2)root.InverseTransformPoint(sourceWorld);
            damageParticleTarget = (Vector2)root.InverseTransformPoint(targetWorld);

            Vector2 direction = damageParticleTarget - damageParticleSource;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x).normalized;
            if (perpendicular.y < 0f) perpendicular = -perpendicular;
            if (Mathf.Abs(perpendicular.y) < 0.15f) perpendicular = Vector2.up;
            float arc = Settings != null ? Settings.DamageParticleArcCanvas : 400f;
            damageParticleControl = (damageParticleSource + damageParticleTarget) * 0.5f
                + perpendicular * arc;
            damageParticleDuration = Mathf.Max(0.05f,
                Settings != null ? Settings.DamageParticleTravelSec : 0.65f);
            damageParticleHoldSec = activeDamageParticle.HoldAtSourceSec;
            damageParticleElapsed = 0f;
            damageParticleHeadReachedTarget = false;
            damageParticleHitsparkFinished = false;
            damageParticlePathLength = EstimateDamageParticlePathLength();
            ShowDamageParticlePool();
            UpdateDamageParticleSpawnScale();
            UpdateDamageParticlePool(0f);
        }

        private void TickDamageParticles(float dt)
        {
            if (activeDamageParticle == null) return;
            damageParticleElapsed += dt;
            UpdateDamageParticleSpawnScale();
            if (damageParticleElapsed < damageParticleHoldSec)
            {
                UpdateDamageParticlePool(0f);
                return;
            }
            float travelProgress = Mathf.Clamp01(
                (damageParticleElapsed - damageParticleHoldSec) / damageParticleDuration);
            float easedProgress = travelProgress * travelProgress * travelProgress;
            UpdateDamageParticlePool(easedProgress);
            if (travelProgress >= 1f && !damageParticleHeadReachedTarget)
            {
                damageParticleHeadReachedTarget = true;
                if (damageParticleHead != null)
                {
                    damageParticleHead.enabled = false;
                    damageParticleHead.gameObject.SetActive(false);
                }
                DamageParticleRequest arrived = activeDamageParticle;
                PlayHitspark(arrived.TargetUs, arrived.HealthTarget, () =>
                {
                    damageParticleHitsparkFinished = true;
                    TryCompleteDamageParticleSequence();
                });
            }
            TryCompleteDamageParticleSequence();
        }


        private void ShowDamageParticlePool()
        {
            DamageFeedbackSettings s = Settings;
            Vector2 bodySize = s != null ? s.DamageParticleBodySize : new Vector2(32f, 32f);
            Vector2 headSize = s != null ? s.DamageParticleHeadSize : new Vector2(128f, 128f);
            for (int i = 0; i < damageParticleBody.Length; i++)
            {
                Image image = damageParticleBody[i];
                image.rectTransform.sizeDelta = bodySize;
                image.enabled = false;
                image.gameObject.SetActive(false);
            }
            damageParticleHead.rectTransform.sizeDelta = headSize;
            damageParticleHead.gameObject.SetActive(true);
            damageParticleHead.enabled = true;
            damageParticleHead.transform.SetAsLastSibling();
        }

        private void UpdateDamageParticleSpawnScale()
        {
            float progress = Mathf.Clamp01(damageParticleElapsed / DamageParticleSpawnDurationSec);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            float scale = Mathf.Lerp(DamageParticleSpawnStartScale, 1f, easedProgress);
            if (damageParticleHead != null)
                damageParticleHead.rectTransform.localScale = Vector3.one * scale;
        }

        private void HideDamageParticlePool()
        {
            for (int i = 0; i < damageParticleBody.Length; i++)
            {
                if (damageParticleBody[i] != null)
                {
                    damageParticleBody[i].enabled = false;
                    damageParticleBody[i].gameObject.SetActive(false);
                }
            }
            if (damageParticleHead != null)
            {
                damageParticleHead.enabled = false;
                damageParticleHead.gameObject.SetActive(false);
            }
        }

        private void UpdateDamageParticlePool(float progress)
        {
            float frameSpeed = Settings != null ? Settings.DamageParticleFrameSpeed : 15f;
            if (damageParticleHead != null && !damageParticleHeadReachedTarget)
            {
                UpdateDamageParticleSprite(
                    damageParticleHead, damageParticleHeadFrames, frameSpeed, damageParticleElapsed);
                Vector2 headPosition = EvaluateDamageParticleCurve(progress);
                damageParticleHead.rectTransform.anchoredPosition = headPosition;
            }

            if (Settings == null || !Settings.DamageParticleBodyEnabled)
            {
                HideDamageParticleBody();
                return;
            }
            float spacing = Settings.DamageParticleSegmentSpacingCanvas;
            float rawTravelTime = Mathf.Max(0f,
                (damageParticleElapsed - damageParticleHoldSec) / damageParticleDuration);
            float extendedHeadProgress = rawTravelTime * rawTravelTime * rawTravelTime;
            for (int i = 0; i < damageParticleBody.Length; i++)
            {
                Image image = damageParticleBody[i];
                float segmentDistanceProgress = Mathf.Max(0f, spacing) * (i + 1)
                    / Mathf.Max(1f, damageParticlePathLength);
                float segmentDelay = Mathf.Pow(segmentDistanceProgress, 1f / 3f) * damageParticleDuration;
                float segmentElapsed = damageParticleElapsed - damageParticleHoldSec - segmentDelay;
                float segmentProgress = extendedHeadProgress - segmentDistanceProgress;
                if (segmentElapsed < 0f || segmentProgress < 0f || segmentProgress >= 1f)
                {
                    image.enabled = false;
                    image.gameObject.SetActive(false);
                    continue;
                }

                UpdateDamageParticleSprite(image, damageParticleBodyFrames, frameSpeed, segmentElapsed);
                image.rectTransform.anchoredPosition = EvaluateDamageParticleCurve(segmentProgress);
                image.rectTransform.localScale = Vector3.one * EvaluateDamageParticleSpawnScale(segmentElapsed);
                if (!image.gameObject.activeSelf) image.gameObject.SetActive(true);
                image.enabled = true;
            }
        }

        private void UpdateDamageParticleSprite(
            Image image, Sprite[] frames, float framesPerSecond, float animationElapsed)
        {
            if (image == null || frames == null || frames.Length == 0) return;
            int frame = Mathf.FloorToInt(animationElapsed * Mathf.Max(1f, framesPerSecond)) % frames.Length;
            if (frames[frame] != null) image.sprite = frames[frame];
        }

        private float EvaluateDamageParticleSpawnScale(float elapsed)
        {
            float progress = Mathf.Clamp01(elapsed / DamageParticleSpawnDurationSec);
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
            return Mathf.Lerp(DamageParticleSpawnStartScale, 1f, easedProgress);
        }

        private void HideDamageParticleBody()
        {
            for (int i = 0; i < damageParticleBody.Length; i++)
            {
                Image image = damageParticleBody[i];
                if (image == null) continue;
                image.enabled = false;
                image.gameObject.SetActive(false);
            }
        }

        private void TryCompleteDamageParticleSequence()
        {
            if (activeDamageParticle == null
                || !damageParticleHeadReachedTarget
                || !damageParticleHitsparkFinished
                || damageParticleElapsed < GetDamageParticleSequenceEndElapsed())
                return;

            DamageParticleRequest completed = activeDamageParticle;
            activeDamageParticle = null;
            HideDamageParticlePool();
            if (completed.OnComplete != null) completed.OnComplete();
            StartNextDamageParticle();
        }

        private float GetDamageParticleSequenceEndElapsed()
        {
            float endElapsed = damageParticleHoldSec + damageParticleDuration;
            if (Settings == null || !Settings.DamageParticleBodyEnabled || damageParticleBody.Length == 0)
                return endElapsed;

            float spacing = Mathf.Max(0f, Settings.DamageParticleSegmentSpacingCanvas);
            float lastSegmentDistanceProgress = spacing * damageParticleBody.Length
                / Mathf.Max(1f, damageParticlePathLength);
            return damageParticleHoldSec
                + Mathf.Pow(1f + lastSegmentDistanceProgress, 1f / 3f) * damageParticleDuration;
        }

        private Vector2 EvaluateDamageParticleCurve(float t)
        {
            float inverse = 1f - t;
            return inverse * inverse * damageParticleSource
                + 2f * inverse * t * damageParticleControl
                + t * t * damageParticleTarget;
        }

        private float EstimateDamageParticlePathLength()
        {
            Vector2 previous = damageParticleSource;
            float length = 0f;
            const int steps = 16;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 point = EvaluateDamageParticleCurve(i / (float)steps);
                length += Vector2.Distance(previous, point);
                previous = point;
            }
            return length;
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
            float intensity = s != null ? s.ScoreShakeIntensityCanvas : DamageFeedbackMath.ScoreShakeForceGm;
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
            // Valores menores o iguales a 1 conservan compatibilidad con ajustes antiguos normalizados a 60 fps.
            float framesPerSec = speed <= 1f ? speed * 60f : speed;
            TickHitsparkSide(ref hitsparkUsFrame, HitsparkUs, framesPerSec, dt, ref hitsparkUsCompleted);
            TickHitsparkSide(ref hitsparkThemFrame, HitsparkThem, framesPerSec, dt, ref hitsparkThemCompleted);
        }

        private void TickHitsparkSide(
            ref float frame, Image img, float framesPerSec, float dt, ref System.Action onComplete)
        {
            if (frame < 0f) return;
            if (img == null)
            {
                frame = -1f;
                System.Action completed = onComplete;
                onComplete = null;
                if (completed != null) completed();
                return;
            }
            Sprite[] frames = HitsparkFrames;
            if (frames == null || frames.Length == 0)
            {
                frame = -1f;
                img.gameObject.SetActive(false);
                System.Action completed = onComplete;
                onComplete = null;
                if (completed != null) completed();
                return;
            }
            frame += framesPerSec * dt;
            int idx = Mathf.FloorToInt(frame);
            if (idx >= frames.Length)
            {
                frame = -1f;
                img.gameObject.SetActive(false);
                System.Action completed = onComplete;
                onComplete = null;
                if (completed != null) completed();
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
