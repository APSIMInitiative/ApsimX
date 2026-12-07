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
    /// Represents specifes the days available for individuals in <c href="Labour">Labour</c> based on a list of filters.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(LabourAvailabilityList))]
    [Description("Set the labour availability of specified individuals with the same days available every month")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Labour/LabourAvailabilityItem.htm")]
    public class LabourAvailabilityGroup : FilterGroup<LabourType>, ILabourSpecificationItem
    {
        /// <summary>
        /// Gets or sets the monthly number of days of labour available.
        /// </summary>
        [System.ComponentModel.DefaultValue(20)]
        [Description("Availability")]
        [Required, GreaterThanValue(0)]
        public double Value { get; set; }

        /// <summary>
        /// Provides the labour availability for a specified month.
        /// </summary>
        /// <param name="month">Month to consider.</param>
        /// <returns>The days availabile.</returns>
        public double GetAvailability(int month)
        {
            return Value;
        }
    }
}
