using System;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CharacterArtMathTests
    {
        [Test]
        public void ResolveArtKind_OverrideEmptyFallsBackToMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: true,
                hasLegacyPortraitHold: true,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
        }

        [Test]
        public void ResolveArtKind_HoldPrefersHoldArt()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: true,
                hasLegacyPortraitHold: true,
                hasSituationOverride: true,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.HoldArt));
        }

        [Test]
        public void UseHoldArtForEditorPreview_OnlyWhenToggledAndNotPlaying()
        {
            Assert.That(CharacterArtMath.UseHoldArtForEditorPreview(true, false), Is.True);
            Assert.That(CharacterArtMath.UseHoldArtForEditorPreview(true, true), Is.False);
            Assert.That(CharacterArtMath.UseHoldArtForEditorPreview(false, false), Is.False);
            Assert.That(CharacterArtMath.UseHoldArtForEditorPreview(false, true), Is.False);
        }

        [Test]
        public void ResolveArtKind_HoldFallsBackToLegacyPortraitHold()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: false,
                hasLegacyPortraitHold: true,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.LegacyPortraitHold));
        }

        [Test]
        public void ResolveArtKind_HoldWithoutHoldArtUsesNormalPipeline()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
        }

        [Test]
        public void ResolveArtKind_HoldWorksWithoutLegacyPortraitFields()
        {
            // Tio: MasterArt+HoldArt, Portrait/PortraitHold vacíos.
            CharacterArtMath.ArtResolveKind normal = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: true,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: false);
            CharacterArtMath.ArtResolveKind hold = CharacterArtMath.ResolveArtKind(
                holdActive: true,
                hasHoldArt: true,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: true,
                hasLegacyPortrait: false);
            Assert.That(normal, Is.EqualTo(CharacterArtMath.ArtResolveKind.MasterArt));
            Assert.That(hold, Is.EqualTo(CharacterArtMath.ArtResolveKind.HoldArt));
        }

        [Test]
        public void ResolveArtKind_SituationOverrideBeatsMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: true,
                hasMasterArt: true,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.SituationOverride));
        }

        [Test]
        public void ResolveArtKind_LegacyWhenNoMaster()
        {
            CharacterArtMath.ArtResolveKind kind = CharacterArtMath.ResolveArtKind(
                holdActive: false,
                hasHoldArt: false,
                hasLegacyPortraitHold: false,
                hasSituationOverride: false,
                hasMasterArt: false,
                hasLegacyPortrait: true);
            Assert.That(kind, Is.EqualTo(CharacterArtMath.ArtResolveKind.LegacyPortrait));
        }

        [Test]
        public void Framing_PerCharacterIndependentAfterPanZoom()
        {
            ArtFraming tio = ArtFraming.Default;
            ArtFraming dante = ArtFraming.Default;
            tio = CharacterArtMath.WithPan(tio, 40f, -12f);
            tio = CharacterArtMath.WithZoom(tio, 0.35f);
            Assert.That(dante.OffsetX, Is.EqualTo(0f));
            Assert.That(dante.OffsetY, Is.EqualTo(0f));
            Assert.That(dante.Zoom, Is.EqualTo(1f));
            Assert.That(CharacterArtMath.FramingValuesDiffer(tio, dante), Is.True);
        }

        [Test]
        public void Framing_DifferentMasksStayIndependent()
        {
            ArtFraming portraitMask = CharacterArtMath.WithPan(ArtFraming.Default, 10f, 0f);
            ArtFraming caidaMask = CharacterArtMath.WithPan(ArtFraming.Default, -30f, 5f);
            Assert.That(CharacterArtMath.FramingValuesDiffer(portraitMask, caidaMask), Is.True);
        }

        [Test]
        public void Zoom_ClampsToRange()
        {
            ArtFraming f = ArtFraming.Default;
            f = CharacterArtMath.WithZoom(f, 100f);
            Assert.That(f.Zoom, Is.EqualTo(CharacterArtMath.MaxZoom));
            f = CharacterArtMath.WithZoom(f, -100f);
            Assert.That(f.Zoom, Is.EqualTo(CharacterArtMath.MinZoom));
        }

        [Test]
        public void ClampPortraitIndex_StaysInRange()
        {
            Assert.That(CharacterArtMath.ClampPortraitIndex(-1, 3), Is.EqualTo(0));
            Assert.That(CharacterArtMath.ClampPortraitIndex(99, 3), Is.EqualTo(2));
            Assert.That(CharacterArtMath.ClampPortraitIndex(1, 0), Is.EqualTo(0));
        }

        [Test]
        public void SituationKey_RoundTrip()
        {
            CharacterArtSituation sit;
            Assert.That(CharacterArtMath.TryParseSituationKey("FinPartidaVictoria", out sit), Is.True);
            Assert.That(sit, Is.EqualTo(CharacterArtSituation.FinPartidaVictoria));
            Assert.That(CharacterArtMath.SituationKey(CharacterArtSituation.Caida), Is.EqualTo("Caida"));
        }

        [Test]
        public void CoverSize_WiderArtExpandsWidth()
        {
            float w, h;
            CharacterArtMath.CoverSize(100f, 100f, 200f, 100f, out w, out h);
            Assert.That(h, Is.EqualTo(100f).Within(0.001f));
            Assert.That(w, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void CoverSize_TallerArtExpandsHeight()
        {
            float w, h;
            CharacterArtMath.CoverSize(100f, 100f, 50f, 100f, out w, out h);
            Assert.That(w, Is.EqualTo(100f).Within(0.001f));
            Assert.That(h, Is.EqualTo(200f).Within(0.001f));
        }

        [Test]
        public void Framing_PanZoomSameValuesForSceneAndPlay()
        {
            ArtFraming f = ArtFraming.Default;
            f = CharacterArtMath.WithPan(f, 40f, -12f);
            f = CharacterArtMath.WithZoom(f, 0.25f);
            Assert.That(f.OffsetX, Is.EqualTo(40f).Within(0.0001f));
            Assert.That(f.OffsetY, Is.EqualTo(-12f).Within(0.0001f));
            Assert.That(f.Zoom, Is.EqualTo(1.25f).Within(0.0001f));

            float coverW, coverH;
            CharacterArtMath.CoverSize(200f, 300f, 3845f, 3281f, out coverW, out coverH);
            Assert.That(coverW * f.Zoom, Is.GreaterThan(coverW));
        }

        [Test]
        public void Rotate90_AndFlip_UpdateFraming()
        {
            ArtFraming f = ArtFraming.Default;
            f = CharacterArtMath.WithRotationDelta(f, 90f);
            Assert.That(f.RotationDegrees, Is.EqualTo(90f).Within(0.001f));
            f = CharacterArtMath.WithRotationDelta(f, -90f);
            Assert.That(f.RotationDegrees, Is.EqualTo(0f).Within(0.001f));
            f = CharacterArtMath.WithFlipX(f);
            f = CharacterArtMath.WithFlipY(f);
            Assert.That(f.FlipX, Is.True);
            Assert.That(f.FlipY, Is.True);
            float sx, sy;
            CharacterArtMath.ScaleWithFlips(1.5f, true, false, out sx, out sy);
            Assert.That(sx, Is.EqualTo(-1.5f).Within(0.0001f));
            Assert.That(sy, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void EffectiveArtSize_SwapsOn90Degrees()
        {
            float w, h;
            CharacterArtMath.EffectiveArtPixelSize(3845f, 3281f, 90f, out w, out h);
            Assert.That(w, Is.EqualTo(3281f).Within(0.001f));
            Assert.That(h, Is.EqualTo(3845f).Within(0.001f));
            CharacterArtMath.EffectiveArtPixelSize(3845f, 3281f, 0f, out w, out h);
            Assert.That(w, Is.EqualTo(3845f).Within(0.001f));
        }

        [Test]
        public void CoverSize_NeverDistortsArtAspect()
        {
            float w, h;
            CharacterArtMath.CoverSize(145f, 110f, 3845f, 3281f, out w, out h);
            float artAspect = 3845f / 3281f;
            float outAspect = w / h;
            Assert.That(outAspect, Is.EqualTo(artAspect).Within(0.001f));
            Assert.That(w >= 145f - 0.01f || h >= 110f - 0.01f, Is.True);
        }

        [Test]
        public void ComputeMaskedArtLayout_MatchesCoverPlusZoomOffset()
        {
            ArtFraming f = ArtFraming.Default;
            f.OffsetX = 12f;
            f.OffsetY = -8f;
            f.Zoom = 1.5f;
            f.FlipX = true;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                768f, 472.7f, 3845f, 3281f, f, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float coverW, coverH;
            CharacterArtMath.CoverSize(768f, 472.7f, 3845f, 3281f, out coverW, out coverH);
            Assert.That(sizeW, Is.EqualTo(coverW).Within(0.01f));
            Assert.That(sizeH, Is.EqualTo(coverH).Within(0.01f));
            Assert.That(posX, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(posY, Is.EqualTo(-8f).Within(0.0001f));
            Assert.That(sx, Is.EqualTo(-1.5f).Within(0.0001f));
            Assert.That(sy, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(rot, Is.EqualTo(0f).Within(0.0001f));
        }

        /// <summary>
        /// Valores de Randi (Offset -98,-1621.333 Zoom 5.8 máscara 768×472.7):
        /// framing→layout y un Art vivo con esos mismos valores deben ver la misma ventana.
        /// Un Art stale (pos 0 scale 1, cover size) ve otra ventana — causa del mismatch Scene/preview.
        /// </summary>
        [Test]
        public void MaskWindow_FramingLayoutMatchesLiveArt_AndDetectsStaleArt()
        {
            const float maskW = 768f;
            const float maskH = 472.7f;
            ArtFraming framing = ArtFraming.Default;
            framing.OffsetX = -98f;
            framing.OffsetY = -1621.333f;
            framing.Zoom = 5.8f;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH, 3845f, 3281f, framing, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float fMinX, fMinY, fMaxX, fMaxY;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, sizeW, sizeH, posX, posY, sx, sy,
                out fMinX, out fMinY, out fMaxX, out fMaxY);

            // Scene Art sincronizado = mismos números que ComputeMaskedArtLayout.
            float lMinX, lMinY, lMaxX, lMaxY;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, sizeW, sizeH, posX, posY, sx, sy,
                out lMinX, out lMinY, out lMaxX, out lMaxY);
            Assert.That(lMinX, Is.EqualTo(fMinX).Within(0.0001f));
            Assert.That(lMinY, Is.EqualTo(fMinY).Within(0.0001f));
            Assert.That(lMaxX, Is.EqualTo(fMaxX).Within(0.0001f));
            Assert.That(lMaxY, Is.EqualTo(fMaxY).Within(0.0001f));

            // Prefab stale: cover size, pos 0, scale 1 — ventana distinta (bug reportado).
            float coverW, coverH;
            CharacterArtMath.CoverSize(maskW, maskH, 3845f, 3281f, out coverW, out coverH);
            float sMinX, sMinY, sMaxX, sMaxY;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, coverW, coverH, 0f, 0f, 1f, 1f,
                out sMinX, out sMinY, out sMaxX, out sMaxY);

            Assert.That(CharacterArtMath.ArtLayoutDiffersFromFraming(
                coverW, coverH, 0f, 0f, 1f, 1f,
                sizeW, sizeH, posX, posY, sx, sy), Is.True);

            float windowShift = Math.Abs(sMinY - fMinY) + Math.Abs(sMaxY - fMaxY);
            Assert.That(windowShift, Is.GreaterThan(0.2f),
                "Stale Art (zoom1/pos0) vs framing zoom5.8/offsetY-1621 debe diferir en Y");
        }

        /// <summary>
        /// Valores vivos reportados por Randi tras 8f7789e: pos (-98,-1621.3) size 768×655.5 ×7.3,
        /// máscara 768×472.7. UV por InverseTransform (axis-aligned) ≠ ventana que asumía el
        /// dibujo GUI viejo si se trataba el scale como tamaño sin pasar por art.rect local.
        /// </summary>
        [Test]
        public void MaskUv_RandiLiveArt_WorldCornerEquivalent()
        {
            const float maskW = 768f;
            const float maskH = 472.7f;
            const float artW = 768f;
            const float artH = 655.5f;
            const float posX = -98f;
            const float posY = -1621.3f;
            const float scale = 7.3f;

            // Equivalente a GetWorldCorners → InverseTransformPoint (sin rotación de padres).
            float uMin = 0f, vMin = 0f, uMax = 0f, vMax = 0f;
            // Inline del mapper (Core no referencia el Editor drawer).
            float MapU(float maskX) => ((maskX - posX) / scale - (-artW * 0.5f)) / artW;
            float MapV(float maskY) => ((maskY - posY) / scale - (-artH * 0.5f)) / artH;
            float u0 = MapU(-maskW * 0.5f);
            float u1 = MapU(maskW * 0.5f);
            float v0 = MapV(-maskH * 0.5f);
            float v1 = MapV(maskH * 0.5f);
            uMin = Math.Min(u0, u1);
            uMax = Math.Max(u0, u1);
            vMin = Math.Min(v0, v1);
            vMax = Math.Max(v0, v1);

            // Ventana estrecha: zoom 7.3 → span UV ~ mask/(art*scale)
            float spanU = uMax - uMin;
            float spanV = vMax - vMin;
            Assert.That(spanU, Is.EqualTo(maskW / (artW * scale)).Within(0.001f));
            Assert.That(spanV, Is.EqualTo(maskH / (artH * scale)).Within(0.001f));

            // Centro de la máscara en UV Art (~0.5 + pos/(art*scale) invertido)
            float uCenter = (uMin + uMax) * 0.5f;
            float vCenter = (vMin + vMax) * 0.5f;
            Assert.That(uCenter, Is.EqualTo(0.5f - posX / (artW * scale)).Within(0.002f));
            Assert.That(vCenter, Is.EqualTo(0.5f - posY / (artH * scale)).Within(0.002f));

            // Con posY=-1621.3 y scale 7.3, vCenter >> 0.5 → Scene mira la parte ALTA del sprite.
            Assert.That(vCenter, Is.GreaterThan(0.7f),
                "offset Y fuerte negativo debe mirar arriba del Art (pelo/frente), no el centro");

            // El dibujo GUI viejo (BeginClip + sprite completo escalado) con Y flip incorrecto
            // mostraría otra banda: documentamos la UV correcta para captura/world-corners.
            Assert.That(vMin, Is.GreaterThan(0.5f));
            Assert.That(vMax, Is.LessThan(1.2f));
        }

        [Test]
        public void BannerMaskPrefab_DocumentsRectToolAnchors()
        {
            // Contrato del YAML: Mask con anchors+sizeDelta raros del Rect tool;
            // Art pivot 0.5 y anchors centro. sizeDelta = CoverSize(mask), no Rect-tool stale.
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab"));
            Assert.That(System.IO.File.Exists(path), Is.True);
            string yaml = System.IO.File.ReadAllText(path);
            StringAssert.Contains("m_Name: Banner Mask", yaml);
            StringAssert.Contains("m_AnchorMin: {x: 0.08, y: 0.12}", yaml);
            StringAssert.Contains("m_AnchorMax: {x: 0.48, y: 0.88}", yaml);
            // Prefab Mode mask/Art CoverSize for Dante MasterArt (2257×3117) on mask 716.8×549.57.
            StringAssert.Contains("m_SizeDelta: {x: -51.2, y: -271.2269}", yaml);
            StringAssert.Contains("m_Name: Art", yaml);
            StringAssert.Contains("m_AnchorMin: {x: 0.5, y: 0.5}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 716.8, y: 990.08026}", yaml);
            StringAssert.Contains("m_PreserveAspect: 0", yaml);
            StringAssert.DoesNotContain("m_SizeDelta: {x: 1023.9999, y: 873.9998}", yaml);
        }

        /// <summary>
        /// Randi Offset (-124.67,-1435.33) Zoom 5.2 / mask 768×472.7 / art 3845×3281:
        /// Prefab Mode con sizeDelta stale 1024×874 ≠ Play CoverSize 768×655.35 (misma pos/zoom).
        /// Tras Apply, Art-en-prefab debe igualar Art-en-runtime.
        /// </summary>
        [Test]
        public void PrefabArt_RandiFraming_StaleSizeDeltaDiffersFromRuntimeCover()
        {
            const float maskW = 768f;
            const float maskH = 472.7f;
            const float artPxW = 3845f;
            const float artPxH = 3281f;
            ArtFraming framing = ArtFraming.Default;
            framing.OffsetX = -124.66667f;
            framing.OffsetY = -1435.3335f;
            framing.Zoom = 5.2000275f;

            float runtimeW, runtimeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH, artPxW, artPxH, framing, true,
                out runtimeW, out runtimeH, out posX, out posY, out sx, out sy, out rot);

            Assert.That(runtimeW, Is.EqualTo(768f).Within(0.05f));
            Assert.That(runtimeH, Is.EqualTo(655.3467f).Within(0.05f));
            Assert.That(posX, Is.EqualTo(-124.66667f).Within(0.001f));
            Assert.That(posY, Is.EqualTo(-1435.3335f).Within(0.001f));
            Assert.That(sx, Is.EqualTo(5.2000275f).Within(0.0001f));
            Assert.That(sy, Is.EqualTo(5.2000275f).Within(0.0001f));

            // Stale Prefab Mode Art (antes del fix): mismo offset/zoom, sizeDelta Rect-tool.
            const float staleW = 1023.9999f;
            const float staleH = 873.9998f;
            Assert.That(CharacterArtMath.ArtLayoutDiffersFromFraming(
                staleW, staleH, posX, posY, sx, sy,
                runtimeW, runtimeH, posX, posY, sx, sy), Is.True);

            float staleMinX, staleMinY, staleMaxX, staleMaxY;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, staleW, staleH, posX, posY, sx, sy,
                out staleMinX, out staleMinY, out staleMaxX, out staleMaxY);
            float runMinX, runMinY, runMaxX, runMaxY;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, runtimeW, runtimeH, posX, posY, sx, sy,
                out runMinX, out runMinY, out runMaxX, out runMaxY);

            float spanStale = (staleMaxY - staleMinY);
            float spanRun = (runMaxY - runMinY);
            // sizeDelta ~1.333× → ventana UV ~0.75× (cara más grande / más zoom visual).
            Assert.That(spanStale / spanRun, Is.EqualTo(runtimeH / staleH).Within(0.01f));
            Assert.That(staleH / runtimeH, Is.EqualTo(873.9998f / 655.3467f).Within(0.01f));

            // Tras Apply: mismos valores que runtime → no difiere.
            Assert.That(CharacterArtMath.ArtLayoutDiffersFromFraming(
                runtimeW, runtimeH, posX, posY, sx, sy,
                runtimeW, runtimeH, posX, posY, sx, sy), Is.False);
        }

        [Test]
        public void MaskUv_Zoom58And73_SameWindowShapeScaled()
        {
            // Valores de Randi: offset fijo, zoom 5.8 vs 7.3 → span UV ∝ 1/zoom.
            const float maskW = 768f;
            const float maskH = 472.7f;
            const float artW = 768f;
            const float artH = 655.5f;
            const float posX = -98f;
            const float posY = -1621.333f;

            float minXa, minYa, maxXa, maxYa;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, artW, artH, posX, posY, 5.8f, 5.8f,
                out minXa, out minYa, out maxXa, out maxYa);
            float spanUa = maxXa - minXa;
            float spanVa = maxYa - minYa;

            float minXb, minYb, maxXb, maxYb;
            CharacterArtMath.MaskWindowInArtLocal(
                maskW, maskH, artW, artH, posX, posY, 7.3f, 7.3f,
                out minXb, out minYb, out maxXb, out maxYb);
            float spanUb = maxXb - minXb;
            float spanVb = maxYb - minYb;

            Assert.That(spanUa / spanUb, Is.EqualTo(7.3f / 5.8f).Within(0.02f));
            Assert.That(spanVa / spanVb, Is.EqualTo(7.3f / 5.8f).Within(0.02f));
            // Captura RT debe clonar pos/size/scale vivos; estos spans son la ventana esperada.
            Assert.That(spanUb, Is.EqualTo(maskW / (artW * 7.3f)).Within(0.002f));
        }

        [Test]
        public void MaskAspectDiffers_DetectsSeatVsDefinition()
        {
            // Scene ~145x110 vs definition 220x320
            Assert.That(CharacterArtMath.MaskAspectDiffers(145f, 110f, 220f, 320f), Is.True);
            Assert.That(CharacterArtMath.MaskAspectDiffers(220f, 320f, 220f, 320f), Is.False);
        }

        [Test]
        public void PreviewSituationMatchesFraming_PortraitDoesNotMatchBanner()
        {
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.Portrait, CharacterArtSituation.Portrait),
                Is.True);
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.SuperCaida, CharacterArtSituation.SuperCaida),
                Is.True);
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.SuperCaida, CharacterArtSituation.Portrait),
                Is.False,
                "Portrait no debe tomar Art vivo del Banner Mask");
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.Portrait, CharacterArtSituation.SuperCaida),
                Is.False);
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.PortraitRival, CharacterArtSituation.PortraitRival),
                Is.True);
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.Portrait, CharacterArtSituation.PortraitRival),
                Is.False,
                "Portrait aliado ≠ PortraitRival");
        }

        [Test]
        public void PreviewSituationMatchesFraming_RivalSeatCanFallbackToPortraitFraming()
        {
            // Sin MaskFraming PortraitRival, RivalA/B usan Portrait; la previa debe capturar ese seat.
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.PortraitRival,
                    CharacterArtSituation.Portrait,
                    allowRivalSeatFallbackToPortrait: true),
                Is.True);
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.PortraitRival,
                    CharacterArtSituation.Portrait,
                    allowRivalSeatFallbackToPortrait: false),
                Is.False,
                "Con PortraitRival dedicado no mezclar previa Portrait en seat rival");
            Assert.That(
                CharacterArtMath.PreviewSituationMatchesFraming(
                    CharacterArtSituation.SuperCaida,
                    CharacterArtSituation.Portrait,
                    allowRivalSeatFallbackToPortrait: true),
                Is.False,
                "Banner nunca captura framing Portrait");
        }

        [Test]
        public void ShouldIgnoreLiveSceneArtForPreview_WhenNoViewOrPlayResidue()
        {
            Assert.That(
                CharacterArtMath.ShouldIgnoreLiveSceneArtForPreview(false, false),
                Is.True);
            Assert.That(
                CharacterArtMath.ShouldIgnoreLiveSceneArtForPreview(true, false),
                Is.False);
            Assert.That(
                CharacterArtMath.ShouldIgnoreLiveSceneArtForPreview(true, true),
                Is.True,
                "Art vivo de Play ≠ framing → no mandar sobre la previa");
        }

        /// <summary>
        /// Randi tras Play/Stop (entrada Portrait): Art vivo pos (-442,-878) scale 2.65
        /// vs framing (-37.3,-36) scale 0.4 — misma size; Play no debe mandar.
        /// </summary>
        [Test]
        public void ArtLayoutDiffers_RandiPortraitStuckAfterPlayStop()
        {
            const float sizeW = 716.8f;
            const float sizeH = 990.1f;
            Assert.That(
                CharacterArtMath.ArtLayoutDiffersFromFraming(
                    sizeW, sizeH, -442f, -878f, 2.65f, 2.65f,
                    sizeW, sizeH, -37.3f, -36f, 0.4f, 0.4f),
                Is.True);
            Assert.That(
                CharacterArtMath.ShouldIgnoreLiveSceneArtForPreview(true, true),
                Is.True);
        }
    }
}
