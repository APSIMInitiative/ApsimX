using Models.Core;
using System;
using Newtonsoft.Json;
using Models.Core.Attributes;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the labour required for an activity where all details are provided by the parent activity.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Description("Defines the labour required for an Activity where details are provided by the Activity")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Labour/LabourRequirementSimple.htm")]
    public class LabourRequirementSimple: LabourRequirement
    {
        /// <summary>
        /// Gets or sets the size of unit for task.
        /// </summary>
        [JsonIgnore]
        public new double UnitSize { get; set; }

        /// <summary>
        /// Gets or sets the days labour required per unit or fixed (days).
        /// </summary>
        [JsonIgnore]
        public new double LabourPerUnit { get; set; }

    }
}
