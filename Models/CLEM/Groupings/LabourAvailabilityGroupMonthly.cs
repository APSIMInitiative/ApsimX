using Models.CLEM.Extras;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents specifes the days available each month for individuals in <c href="Labour">Labour</c> based on a list of filters.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(LabourAvailabilityList))]
    [Description("Set the labour availability of specified individuals with monthly days available")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Labour/LabourAvailabilityItemMonthly.htm")]
    public class LabourAvailabilityGroupMonthly : FilterGroup<LabourType>, ILabourSpecificationItem
    {
        /// <summary>
        /// Gets or sets the monthly days available.
        /// </summary>
        [System.ComponentModel.DefaultValue(new double[] { 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20 })]
        [Description("Availability each month of the year")]
        [Required, ArrayItemCount(12)]
        public double[] MonthlyValues { get; set; }

        /// <summary>
        /// Provides the labour availability for a specified month in days.
        /// </summary>
        /// <param name="month">Month for labour.</param>
        /// <returns>The days available for the specified month.</returns>
        public double GetAvailability(int month)
        {
            if (month <= 12 && month > 0 && month <= MonthlyValues.Length)
            {
                return MonthlyValues[month - 1];
            }
            else
            {
                return 0;
            }
        }
    }
}
