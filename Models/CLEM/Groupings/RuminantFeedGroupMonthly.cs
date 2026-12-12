using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents defines the amount fed to individuals from <c href="Ruminant">Ruminants</c> each month based on a list of filters.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityFeed))]
    [Description("Set monthly feeding values for specified individual ruminants")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Filters/Groups/RuminantFeedGroupMonthly.htm")]
    public class RuminantFeedGroupMonthly : RuminantFeedGroup, IValidatableObject
    {
        /// <summary>Represents the <c>clock</c> value.</summary>
        [Link]
        private readonly IClock clock = null;

        /// <summary>
        /// Gets or sets the amount to feed each month based on parent activity feeding style.
        /// </summary>
        [Description("Daily value to supply for each month")]
        [Required, ArrayItemCount(12)]
        public double[] MonthlyValues { get; set; }

        /// <inheritdoc/>
        public override double CurrentValue
        {
            get { return MonthlyValues[clock.Today.Month - 1]; }
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantFeedGroupMonthly"/> class with the specified parameters.
        /// </summary>
        public RuminantFeedGroupMonthly()
        {
            MonthlyValues = new double[12];
        }

        #region validation

        /// <inheritdoc/>>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MonthlyValues.Length > 0)
            {
                if (MonthlyValues.Max() == 0)
                {
                    Summary.WriteMessage(this, $"No feed values were defined for any month in [{this.Name}]. No feeding will be performed for [a={this.Parent.Name}]", MessageType.Warning);
                }
            }
            return null;
        }

        #endregion
    }
}
