using APSIM.Core;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Core.Run;
using Models.Soils;
using Models.Storage;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace UnitTests.Functions
{
    [TestFixture]
    public class SoilVarAggregateToDepthTests
    {
        [Test]
        public void TestSVAggFunction()
        {
            DataTable reportData = RunSVAggFunctionExample();

            // StartDate begins on 1-Jan-1901.
            double function1Value = GetValue(reportData, "Simulation", new DateTime(1900, 1, 3), "Soil.Function1");
            double function2Value = GetValue(reportData, "Simulation", new DateTime(1900, 1, 3), "Soil.Function2");
            double function3Value = GetValue(reportData, "Simulation", new DateTime(1900, 1, 3), "Soil.Function3");
            double SWSValue = GetValue(reportData, "Simulation", new DateTime(1900, 1, 3), "Soil.SoilWaterScale");
            
            Assert.That(function3Value, Is.GreaterThan(function1Value));
            Assert.That(function1Value, Is.GreaterThan(function2Value));

            Assert.That(SWSValue, Is.EqualTo(1));
        }


        private static DataTable RunSVAggFunctionExample()
        {
            string path = PathUtilities.GetAbsolutePath("%root%/Tests/UnitTests/Functions/SoilVarAggregateToDepth.apsimx", null);
            Simulations sims = FileFormat.ReadFromFile<Simulations>(path).Model as Simulations;
            foreach (Soil soil in sims.Node.FindChildren<Soil>(recurse: true))
                soil.Sanitise();

            DataStore storage = sims.Node.FindChild<DataStore>(recurse: true);
            storage.UseInMemoryDB = true;

            Runner runner = new Runner([sims]);
            List<Exception> errors = runner.Run();
            if (errors != null && errors.Count > 0)
                throw new AggregateException(errors);

            storage.Writer.Stop();
            storage.Refresh();
            return storage.Reader.GetData("Report");
        }

        private static double GetValue(DataTable table, string simulationName, DateTime date, string columnName)
        {
            DataRow row = table.AsEnumerable().FirstOrDefault(r =>
                string.Equals(r.Field<string>("SimulationName"), simulationName, StringComparison.Ordinal) &&
                r.Field<DateTime>("Clock.Today") == date);

            Assert.That(row, Is.Not.Null, $"Could not find row for simulation '{simulationName}' on {date:yyyy-MM-dd}.");
            return Convert.ToDouble(row[columnName]);
        }
    }
}
