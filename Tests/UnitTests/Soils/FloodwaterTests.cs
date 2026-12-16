using APSIM.Core;
using APSIM.Numerics;
using APSIM.Shared.Utilities;
using Models;
using Models.Core;
using Models.Functions;
using Models.Soils;
using Models.Soils.Nutrients;
using Models.Surface;
using Models.WaterModel;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitTests.Soils
{
    /// <summary>Tests for the floodwater (SoilWater MaxPond and the Nutrient Floodwater model) and its links to the fertiliser model.</summary>
    public class FloodwaterTests
    {
        private static readonly double[] thickness = { 100, 100, 200, 300, 300 };

        /// <summary>A zone with a nearly saturated soil, an impeding layer (low KS), a bund height (MaxPond) and, optionally, a Floodwater model.</summary>
        private static (Solute urea, WaterBalance water, Floodwater floodwater, Irrigation irrigation, Fertiliser fertiliser, Events events) CreateZone(bool withFloodwater, double maxPond)
        {
            var urea = new Solute { Name = "Urea", Thickness = thickness, InitialValues = new double[] { 0, 0, 0, 0, 0 }, InitialValuesUnits = Solute.UnitsEnum.kgha };
            var floodwater = withFloodwater ? new Floodwater() { Name = "Floodwater" } : null;
            var water = new WaterBalance()
            {
                Thickness = thickness,
                SummerCona = 3.5, WinterCona = 3.5, SummerU = 6, WinterU = 6,
                CN2Bare = 60, CNCov = 10, CNRed = 10, DiffusConst = 40, DiffusSlope = 16, Salb = 0.13,
                SWCON = new double[] { 0.3, 0.3, 0.3, 0.3, 0.3 },
                ResourceName = "WaterBalance",
                MaxPond = maxPond
            };
            var soilChildren = new List<IModel>()
            {
                new Physical()
                {
                    Thickness = thickness,
                    BD = new double[] { 1.3, 1.35, 1.4, 1.4, 1.4 },
                    AirDry = new double[] { 0.1, 0.15, 0.2, 0.2, 0.2 },
                    LL15 = new double[] { 0.2, 0.2, 0.2, 0.2, 0.2 },
                    DUL = new double[] { 0.4, 0.4, 0.38, 0.38, 0.38 },
                    SAT = new double[] { 0.5, 0.48, 0.45, 0.45, 0.45 },
                    KS = new double[] { 50, 50, 2, 50, 50 },
                },
                new Organic() { Thickness = thickness, Carbon = new double[] { 1.5, 1, 0.5, 0.3, 0.2 } },
                new Chemical() { Thickness = thickness, PH = new double[] { 6.5, 6.5, 6.5, 6.5, 6.5 } },
                new Solute { Name = "NO3", Thickness = thickness, InitialValues = new double[] { 10, 5, 2, 1, 1 }, InitialValuesUnits = Solute.UnitsEnum.kgha },
                new Solute { Name = "NH4", Thickness = thickness, InitialValues = new double[] { 5, 2, 1, 1, 1 }, InitialValuesUnits = Solute.UnitsEnum.kgha },
                urea,
                new Water() { Thickness = thickness, InitialValues = new double[] { 0.5, 0.48, 0.45, 0.45, 0.45 } },
                water,
                new Nutrient()
                {
                    Children = new List<IModel>()
                    {
                        new OrganicPool() { Name = "Inert" },
                        new OrganicPool() { Name = "Microbial" },
                        new OrganicPool() { Name = "Humic" },
                        new OrganicPool() { Name = "FOMCellulose" },
                        new OrganicPool() { Name = "FOMCarbohydrate" },
                        new OrganicPool() { Name = "FOMLignin" },
                        new OrganicPool() { Name = "SurfaceResidue" },
                        new NFlow() { Name = "Hydrolysis" },
                        new NFlow() { Name = "Denitrification" },
                        new NFlow() { Name = "Nitrification" },
                    }
                },
                new MockSoilTemperature(),
            };
            if (floodwater != null)
                soilChildren.OfType<Nutrient>().First().Children.Add(floodwater);

            var irrigation = new Irrigation();
            var fertiliser = new Fertiliser()
            {
                Children = new List<IModel>()
                {
                    new FertiliserType()
                    {
                        Name = "UreaN", Solute1Name = "Urea", Solute1Fraction = 1.0,
                        Children = new List<IModel>() { new Constant() { Name = "Release", FixedValue = 1 } }
                    }
                }
            };
            var zone = new Zone()
            {
                Area = 1,
                Children = new List<IModel>()
                {
                    irrigation,
                    fertiliser,
                    new Soil() { Children = soilChildren },
                    new MockClock() { Today = new DateTime(2019, 1, 1) },
                    new Weather.MockWeather() { Latitude = 10.2, MaxT = 30, MinT = 20, Radn = 20, Rain = 0, Wind = 2 },
                    new MockSummary(),
                    new SurfaceOrganicMatter() { ResourceName = "SurfaceOrganicMatter", InitialResidueName = "rice", InitialResidueType = "rice" }
                }
            };
            Simulations sims = new();
            sims.Children.Add(zone);
            Node.Create(sims);
            new Links().Resolve(zone, true);
            var events = new Events(zone);
            events.ConnectEvents();
            (zone.Children[2] as Soil).Sanitise();
            var args = new object[] { null, new EventArgs() };
            events.Publish("Commencing", args);
            events.Publish("StartOfSimulation", args);
            return (urea, water, floodwater, irrigation, fertiliser, events);
        }

        private static void RunWaterDay(Events events, Irrigation irrigation, double irrigationAmount)
        {
            var args = new object[] { null, new EventArgs() };
            events.Publish("DoDailyInitialisation", args);
            if (irrigationAmount > 0)
                irrigation.Apply(irrigationAmount);
            events.Publish("DoSoilWaterMovement", args);
            events.Publish("DoSolute", args);
        }

        /// <summary>Without a bund (MaxPond = 0, the default) no floodwater is stored: water that backs up runs off.</summary>
        [Test]
        public void NoFloodwaterWithoutBund()
        {
            var (_, water, _, irrigation, _, events) = CreateZone(withFloodwater: false, maxPond: 0);
            RunWaterDay(events, irrigation, 60);
            Assert.That(water.Pond, Is.EqualTo(0));
            Assert.That(water.Runoff, Is.GreaterThan(0));
        }

        /// <summary>With a bund the backed-up water is stored on the surface up to the bund height, and the water balance closes.</summary>
        [Test]
        public void FloodwaterIsStoredUpToBundHeight()
        {
            var (_, water, floodwater, irrigation, _, events) = CreateZone(withFloodwater: true, maxPond: 100);
            double swBefore = MathUtilities.Sum(water.SWmm);
            RunWaterDay(events, irrigation, 60);
            Assert.That(water.Pond, Is.GreaterThan(0));
            Assert.That(water.Pond, Is.LessThanOrEqualTo(100));
            Assert.That(floodwater.Active, Is.True);
            double balance = 60 - (MathUtilities.Sum(water.SWmm) - swBefore) - water.Pond - water.PondEvaporation - water.Es - water.Runoff - water.Drainage;
            Assert.That(balance, Is.EqualTo(0).Within(1e-6));

            // A low bund: floodwater above the bund runs off.
            var low = CreateZone(withFloodwater: true, maxPond: 10);
            RunWaterDay(low.events, low.irrigation, 60);
            Assert.That(low.water.Pond, Is.LessThanOrEqualTo(10));
            Assert.That(low.water.Runoff, Is.GreaterThan(0));
        }

        /// <summary>With MaxPond = 0 a Floodwater model gives exactly the same water balance as no Floodwater model.</summary>
        [Test]
        public void ZeroBundHeightIsTheSameAsNoFloodwater()
        {
            var a = CreateZone(withFloodwater: false, maxPond: 0);
            var b = CreateZone(withFloodwater: true, maxPond: 0);
            foreach (var amount in new double[] { 60, 0, 20, 0 })
            {
                RunWaterDay(a.events, a.irrigation, amount);
                RunWaterDay(b.events, b.irrigation, amount);
                Assert.That(b.water.SWmm, Is.EqualTo(a.water.SWmm));
                Assert.That(b.water.Runoff, Is.EqualTo(a.water.Runoff));
                Assert.That(b.water.Es, Is.EqualTo(a.water.Es));
                Assert.That(b.water.Pond, Is.EqualTo(0));
            }
        }

        /// <summary>Saturated layers are anaerobic while the field is flooded; nothing is anaerobic without floodwater.</summary>
        [Test]
        public void AnaerobicLayersOnlyWhenFlooded()
        {
            var (_, water, floodwater, irrigation, _, events) = CreateZone(withFloodwater: true, maxPond: 100);
            RunWaterDay(events, irrigation, 60);
            Assert.That(floodwater.IsAnaerobic(0), Is.True);
            Assert.That(floodwater.Anaerobic[0], Is.EqualTo(1));
            Assert.That(floodwater.Aerobic[0], Is.EqualTo(0));

            water.MaxPond = 0;   // drain the field
            RunWaterDay(events, irrigation, 0);
            Assert.That(water.Pond, Is.EqualTo(0));
            Assert.That(floodwater.Active, Is.False);
            Assert.That(Enumerable.Range(0, thickness.Length).Any(i => floodwater.IsAnaerobic(i)), Is.False);
            Assert.That(floodwater.Aerobic, Is.All.EqualTo(1));
        }

        /// <summary>Urea broadcast on a flooded field goes into the floodwater; urea placed below the surface goes into the soil.</summary>
        [Test]
        public void SurfaceFertiliserGoesIntoFloodwater()
        {
            var (urea, water, floodwater, irrigation, fertiliser, events) = CreateZone(withFloodwater: true, maxPond: 100);
            RunWaterDay(events, irrigation, 60);
            Assert.That(water.Pond, Is.GreaterThan(0));
            double soilUrea = urea.kgha.Sum();

            fertiliser.Apply(50, "UreaN");
            Assert.That(floodwater.Urea, Is.EqualTo(50).Within(1e-9));
            Assert.That(urea.kgha.Sum(), Is.EqualTo(soilUrea).Within(1e-9));

            fertiliser.Apply(30, "UreaN", depth: 50);
            Assert.That(floodwater.Urea, Is.EqualTo(50).Within(1e-9));
            Assert.That(urea.kgha.Sum(), Is.EqualTo(soilUrea + 30).Within(1e-9));
        }

        /// <summary>When the floodwater disappears its mineral N moves into the top soil layer.</summary>
        [Test]
        public void FloodwaterNMovesToSoilWhenDrained()
        {
            var (urea, water, floodwater, irrigation, fertiliser, events) = CreateZone(withFloodwater: true, maxPond: 100);
            RunWaterDay(events, irrigation, 60);
            fertiliser.Apply(40, "UreaN");
            double soilUrea = urea.kgha.Sum();

            water.MaxPond = 0;
            RunWaterDay(events, irrigation, 0);
            Assert.That(floodwater.Urea, Is.EqualTo(0));
            Assert.That(urea.kgha.Sum(), Is.EqualTo(soilUrea + 40).Within(1e-9));
        }
    }
}
