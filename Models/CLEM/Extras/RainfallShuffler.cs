using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using System.IO;
using APSIM.Core;
using Models.CLEM.DataReaders;

namespace Models.CLEM.Extras
{
    ///<summary>
    /// Provides a randomised sequence of years for a pasture data reader.
    ///</summary>
    [Serializable]
    [ViewName("UserInterface.Views.GridView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(FileSQLitePasture))]
    [Description("Shuffle rainfall years for reading pasture data as proxy for randomised rainfall")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/DataReaders/RainfallShuffler.htm")]

    public class RainfallShuffler: CLEMModel, IValidatableObject
    {
        /// <summary>Represents the <c>clock</c> value.</summary>
        [Link]
        private readonly IClock clock = null;

        /// <summary>
        /// Gets or sets a value specifying the month for the start of rainfall/growth season.
        /// </summary>
        [Summary]
        [Description("Month for the start of rainfall season")]
        [Required, Month]
        public MonthsOfYear StartSeasonMonth { get; set; } = MonthsOfYear.January;

        /// <summary>
        /// Gets or sets the CLEMZone iteration number that will not perform any shuffle.
        /// </summary>
        /// <remarks>
        /// Allows the base (natural) rainfall sequence to be included in experiments.
        /// </remarks>
        [Summary]
        [Description("Iteration number where shuffle is ignored (-1 all simulations")]
        public int DoNotShuffleIteration { get; set; } = -1;

        /// <summary>
        /// Gets or sets the list of shuffled years as list of years.
        /// </summary>
        [JsonIgnore]
        public List<ShuffleYear> ShuffledYears { get; set; }

        /// <summary>
        /// Gets or sets the list of shuffled years as an array of DateTime.
        /// </summary>
        [JsonIgnore]
        public DateTime[] ShuffledYearsArray { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            // shuffle years for proxy stochastic rainfall simulation

            // create year month list
            List<(int year, int month, int rndyear, int mthoffset)> storeYears = [];
            DateTime currentDate = new(clock.StartDate.Year, clock.StartDate.Month, 1);
            int startYear = (currentDate.Month >= (int)StartSeasonMonth)? clock.StartDate.Year - 1: clock.StartDate.Year;
            int currentYear = 0;
            List<int> yearOffset = [0];
            List<int> monthOffset = [];
            while (currentDate <= clock.EndDate)
            {
                if (currentDate.Month == (int)StartSeasonMonth)
                {
                    currentYear++;
                    yearOffset.Add(currentYear);
                }
                storeYears.Add( (currentDate.Year, currentDate.Month, currentYear, currentDate.Year - (startYear + currentYear)));
                currentDate = currentDate.AddMonths(1);
            }

            // shuffle years
            yearOffset = [.. yearOffset.OrderBy(a => RandomNumberGenerator.Generator.NextDouble())];
            // create shuffled month/date
            ShuffledYears = [.. storeYears.Select(a => new ShuffleYear() { Year = a.year, Month = a.month, RandomYear = startYear + yearOffset[a.rndyear] + a.mthoffset })];
            ShuffledYearsArray = [.. ShuffledYears.Select(a => new DateTime(a.RandomYear, a.Month, 1))];
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Structure.Find<RandomNumberGenerator>() is null)
            {
                yield return new ValidationResult($"The [RainfallShuffler] component [{NameWithParent}] requires access to a [RandomNumberGenerator] component in the simulation tree", ["Missing random number generator"]);
            }
        }
        #endregion
    }

    /// <summary>
    /// Represents a shuffled year structure.
    /// </summary>
    [Serializable]
    public class ShuffleYear
    {
        /// <summary>
        /// Actual year.
        /// </summary>
        public int Year;
        /// <summary>
        /// Month.
        /// </summary>
        public int Month;
        /// <summary>
        /// Shuffled year.
        /// </summary>
        public int RandomYear;
    }
}


