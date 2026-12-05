using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Asiento visual de mesa: FreeInBox (caja completa) y SlotWithJitter (GM ±8),
    /// con semilla inyectable y separación entre candidatos.
    /// </summary>
    public sealed class TableCardJitterTests
    {
        [Test]
        public void SlotJitter_Disabled_ReturnsZero()
        {
            TableCardJitterRng rng = new TableCardJitterRng(42);
            TableCardVisualPose j = rng.NextSlotJitter(8f, 10f, enabled: false, arrivalOrder: 1);
            Assert.That(j.LocalX, Is.EqualTo(0f));
            Assert.That(j.LocalY, Is.EqualTo(0f));
            Assert.That(j.AngleDeg, Is.EqualTo(0f));
            Assert.That(j.ArrivalOrder, Is.EqualTo(1));
        }

        [Test]
        public void SlotJitter_StaysWithinGmRanges()
        {
            TableCardJitterRng rng = new TableCardJitterRng(7);
            for (int i = 0; i < 200; i++)
            {
                TableCardVisualPose j = rng.NextSlotJitter(8f, 10f, enabled: true, arrivalOrder: i);
                Assert.That(j.LocalX, Is.InRange(-8f, 8f));
                Assert.That(j.LocalY, Is.InRange(-8f, 8f));
                Assert.That(j.AngleDeg, Is.InRange(-10f, 10f));
            }
        }

        [Test]
        public void SameSeed_IsDeterministic()
        {
            TableCardJitterRng a = new TableCardJitterRng(12345);
            TableCardJitterRng b = new TableCardJitterRng(12345);
            for (int i = 0; i < 20; i++)
            {
                TableCardVisualPose ja = a.NextSlotJitter(8f, 12.5f, true, i);
                TableCardVisualPose jb = b.NextSlotJitter(8f, 12.5f, true, i);
                Assert.That(ja.LocalX, Is.EqualTo(jb.LocalX));
                Assert.That(ja.LocalY, Is.EqualTo(jb.LocalY));
                Assert.That(ja.AngleDeg, Is.EqualTo(jb.AngleDeg));
            }
        }

        [Test]
        public void FreeInBox_StaysInsideUsableExtents()
        {
            float halfW;
            float halfH;
            TableCardJitterRng.UsableHalfExtents(725f, 725f, 225f, 12f, out halfW, out halfH);
            Assert.That(halfW, Is.GreaterThan(50f));
            Assert.That(halfH, Is.GreaterThan(50f));

            TableCardJitterRng rng = new TableCardJitterRng(3);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>();
            for (int i = 0; i < 40; i++)
            {
                TableCardVisualPose p = rng.ChooseFreeInBox(halfW, halfH, 12.5f, 10, occupied, i + 1, true);
                Assert.That(TableCardJitterRng.IsInsideBox(p.LocalX, p.LocalY, halfW, halfH), Is.True);
                Assert.That(p.AngleDeg, Is.InRange(-12.5f, 12.5f));
                occupied.Add(p);
            }
        }

        [Test]
        public void FreeInBox_DoesNotDependOnSlotIndex()
        {
            // La API Free no recibe grid index: varias cartas no caen en centros de celda 3×3.
            float spacing = 250f;
            float[] slotCentersX = { -spacing, 0f, spacing, -spacing, 0f, spacing, -spacing, 0f, spacing };
            float[] slotCentersY = { spacing, spacing, spacing, 0f, 0f, 0f, -spacing, -spacing, -spacing };

            TableCardJitterRng rng = new TableCardJitterRng(4242);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>();
            int onSlotCenter = 0;
            for (int i = 0; i < 9; i++)
            {
                TableCardVisualPose p = rng.ChooseFreeInBox(300f, 300f, 12.5f, 10, occupied, i + 1, true);
                occupied.Add(p);
                for (int s = 0; s < 9; s++)
                {
                    float dx = p.LocalX - slotCentersX[s];
                    float dy = p.LocalY - slotCentersY[s];
                    if (dx * dx + dy * dy < 1f) onSlotCenter++;
                }
            }
            Assert.That(onSlotCenter, Is.EqualTo(0), "Ninguna pose libre debe coincidir con el centro exacto de un slot 3×3");
        }

        [Test]
        public void FreeInBox_PrefersSeparationFromOccupied()
        {
            TableCardJitterRng rng = new TableCardJitterRng(2026);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>
            {
                new TableCardVisualPose { LocalX = 0f, LocalY = 0f, AngleDeg = 0f, ArrivalOrder = 1 }
            };

            // Un solo candidato cerca del origen vs varios intentos: con attempts>1
            // debe alejarse del (0,0) en promedio más que attempts=1 con mala suerte.
            TableCardVisualPose spread = rng.ChooseFreeInBox(180f, 180f, 12f, 24, occupied, 2, true);
            float distSq = spread.LocalX * spread.LocalX + spread.LocalY * spread.LocalY;
            Assert.That(distSq, Is.GreaterThan(1f), "Debe preferir candidatos lejos del ocupado en (0,0)");
            Assert.That(TableCardJitterRng.IsInsideBox(spread.LocalX, spread.LocalY, 180f, 180f));
        }

        [Test]
        public void Reseed_RestartsSequence()
        {
            TableCardJitterRng rng = new TableCardJitterRng(99);
            List<TableCardVisualPose> empty = new List<TableCardVisualPose>();
            TableCardVisualPose first = rng.ChooseFreeInBox(100f, 100f, 10f, 5, empty, 1, true);
            rng.ChooseFreeInBox(100f, 100f, 10f, 5, empty, 2, true);
            rng.Reseed(99);
            TableCardVisualPose again = rng.ChooseFreeInBox(100f, 100f, 10f, 5, empty, 1, true);
            Assert.That(again.LocalX, Is.EqualTo(first.LocalX));
            Assert.That(again.LocalY, Is.EqualTo(first.LocalY));
            Assert.That(again.AngleDeg, Is.EqualTo(first.AngleDeg));
        }

        [Test]
        public void DefaultMode_IsFreeInBox()
        {
            Assert.That((int)TableCardPlaceMode.FreeInBox, Is.EqualTo(0));
        }

        [Test]
        public void AxisAlignedOverlap_FullStack_IsOne()
        {
            float f = TableCardJitterRng.AxisAlignedOverlapFraction(0f, 0f, 0f, 0f, 100f);
            Assert.That(f, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void AxisAlignedOverlap_FarApart_IsZero()
        {
            float f = TableCardJitterRng.AxisAlignedOverlapFraction(0f, 0f, 500f, 0f, 100f);
            Assert.That(f, Is.EqualTo(0f));
        }

        [Test]
        public void FreeInBox_EightCards_RespectMaxOverlapWhenSpaceAllows()
        {
            // Caja grande: 8 cartas de 80px con límite 0.30 deben caber sin cubrir >30%.
            float cardSize = 80f;
            float halfW = 320f;
            float halfH = 320f;
            float maxOverlap = 0.30f;
            TableCardJitterRng rng = new TableCardJitterRng(20261205);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>();
            for (int i = 0; i < 8; i++)
            {
                TableCardVisualPose p = rng.ChooseFreeInBox(
                    halfW, halfH, 8f, 64, occupied, i + 1, true, cardSize, maxOverlap);
                Assert.That(TableCardJitterRng.IsInsideBox(p.LocalX, p.LocalY, halfW, halfH));
                occupied.Add(p);
            }

            Assert.That(
                TableCardJitterRng.AllCardsRespectOverlapLimit(occupied, cardSize, maxOverlap),
                Is.True,
                "Con espacio suficiente ninguna carta debe quedar cubierta >30%");
        }

        [Test]
        public void FreeInBox_WhenCrowded_PicksLeastOverlap()
        {
            // Caja minúscula: no hay espacio sin solapar; el algoritmo debe elegir el menor solape.
            float cardSize = 100f;
            TableCardJitterRng rng = new TableCardJitterRng(11);
            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>
            {
                new TableCardVisualPose { LocalX = 0f, LocalY = 0f, AngleDeg = 0f, ArrivalOrder = 1 }
            };
            TableCardVisualPose next = rng.ChooseFreeInBox(
                40f, 40f, 5f, 40, occupied, 2, true, cardSize, 0.30f);
            float covered = TableCardJitterRng.CoveredFractionByOccupied(
                next.LocalX, next.LocalY, cardSize, occupied);
            // En caja 80×80 con cartas 100px el solape es inevitable, pero no debe ser peor que apilar en (0,0).
            float stacked = TableCardJitterRng.AxisAlignedOverlapFraction(0f, 0f, 0f, 0f, cardSize);
            Assert.That(covered, Is.LessThanOrEqualTo(stacked + 0.001f));
            Assert.That(covered, Is.GreaterThan(0f));
        }
    }
}
