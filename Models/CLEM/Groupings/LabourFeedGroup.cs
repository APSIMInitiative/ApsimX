using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.IO;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents defines the amount fed to individuals from <c href="Labour">Labour</c> based on a list of filters.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(LabourActivityFeed))]
    [Description("Defines the feed value for specific individuals from the labour pool")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Filters/Groups/LabourFeedGroup.htm")]
    public class LabourFeedGroup : LabourGroup
    {
        /// <summary>
        /// Gets or sets the value to supply for each month.
        /// </summary>
        [Description("Value to supply")]
        [GreaterThanValue(0)]
        public double Value { get; set; }

    }
}
