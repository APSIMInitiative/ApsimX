using System;
using System.Collections.Generic;
using Models.Core;
using Models.Interfaces;
using Models.Soils.Arbitrator;
using Moq;
using NUnit.Framework;

namespace UnitTests.Soils
{
    [TestFixture]
    public class SoilArbitratorTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void IntermediateSoilStateIncludesAllCropsRegardlessOfOrder(bool reverseCrops)
        {
            var field1 = new Zone { Name = "Field1" };
            var field2 = new Zone { Name = "Field2" };
            var initial = new SoilState(Array.Empty<Zone>(), null);
            initial.Zones.Add(CreateZone(field1, [100, 8], [40, 5], [20, 1]));
            initial.Zones.Add(CreateZone(field2, [80, 60], [30, 20], [10, 8]));
            var modified = new SoilState(initial);

            var firstCrop = CreateCrop(
                CreateZone(field1, [20, 20], [4, 8], [2, 3]),
                CreateZone(field2, [0, 0], [0, 0], [0, 0]));
            var secondCrop = CreateCrop(
                CreateZone(field1, [5, -10], [2, -4], [1, -2]),
                CreateZone(field2, [10, 20], [6, 8], [2, 4]));
            var crops = reverseCrops ? new[] { secondCrop, firstCrop } : new[] { firstCrop, secondCrop };
            var estimate = new Estimate(null, Estimate.CalcType.Nitrogen, initial, crops);

            Utilities.CallMethod(new SoilArbitrator(), "ModifySoilState", [initial, modified, estimate, 0.5]);

            Assert.That(modified.Zones[0].Water, Is.EqualTo(new[] { 87.5, 3.0 }).Within(1e-10));
            Assert.That(modified.Zones[0].NO3N, Is.EqualTo(new[] { 37.0, 3.0 }).Within(1e-10));
            Assert.That(modified.Zones[0].NH4N, Is.EqualTo(new[] { 18.5, 0.5 }).Within(1e-10));
            Assert.That(modified.Zones[1].Water, Is.EqualTo(new[] { 75.0, 50.0 }).Within(1e-10));
            Assert.That(modified.Zones[1].NO3N, Is.EqualTo(new[] { 27.0, 16.0 }).Within(1e-10));
            Assert.That(modified.Zones[1].NH4N, Is.EqualTo(new[] { 9.0, 6.0 }).Within(1e-10));
        }

        [Test]
        public void IntermediateSoilStateIsResetForEachEstimate()
        {
            var field = new Zone { Name = "Field" };
            var initial = new SoilState(Array.Empty<Zone>(), null);
            initial.Zones.Add(CreateZone(field, [10], [4], [2]));
            var modified = new SoilState(initial);
            var crop = CreateCrop(CreateZone(field, [30], [10], [6]));
            var estimate = new Estimate(null, Estimate.CalcType.Nitrogen, initial, [crop]);
            var emptyEstimate = new Estimate(null, Estimate.CalcType.Nitrogen, initial, Array.Empty<IUptake>());
            var arbitrator = new SoilArbitrator();

            Utilities.CallMethod(arbitrator, "ModifySoilState", [initial, modified, estimate, 1.0]);
            Assert.That(modified.Zones[0].Water, Is.EqualTo(new[] { 0.0 }));
            Assert.That(modified.Zones[0].NO3N, Is.EqualTo(new[] { 0.0 }));
            Assert.That(modified.Zones[0].NH4N, Is.EqualTo(new[] { 0.0 }));

            Utilities.CallMethod(arbitrator, "ModifySoilState", [initial, modified, emptyEstimate, 0.5]);
            Assert.That(modified.Zones[0].Water, Is.EqualTo(new[] { 10.0 }));
            Assert.That(modified.Zones[0].NO3N, Is.EqualTo(new[] { 4.0 }));
            Assert.That(modified.Zones[0].NH4N, Is.EqualTo(new[] { 2.0 }));
        }

        private static ZoneWaterAndN CreateZone(Zone zone, double[] water, double[] no3, double[] nh4)
        {
            return new ZoneWaterAndN(zone) { Water = water, NO3N = no3, NH4N = nh4 };
        }

        private static IUptake CreateCrop(params ZoneWaterAndN[] zones)
        {
            var crop = new Mock<IUptake>();
            crop.Setup(c => c.GetNitrogenUptakeEstimates(It.IsAny<SoilState>()))
                .Returns(new List<ZoneWaterAndN>(zones));
            return crop.Object;
        }
    }
}
