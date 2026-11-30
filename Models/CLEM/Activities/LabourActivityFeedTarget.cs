using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using Models.CLEM.Extras;
using System.IO;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides a target to be achieved when trying to feed people to set targets.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(LabourActivityFeedToTargets))]
    [Description("Defines a target to be achieved when trying to feed people to set targets")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Labour/LabourActivityFeedTarget.htm")]
    public class LabourActivityFeedTarget: CLEMModel
    {
        /// <summary>
        /// Gets or sets the name of metric for this target.
        /// </summary>
        [Description("Metric name")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Metric name required")]
        public string Metric { get; set; }

        /// <summary>
        /// Gets or sets the target level.
        /// </summary>
        [Description("Target level")]
        [Units("units per AE per day")]
        [GreaterThanValue(0)]
        public double TargetValue { get; set; }

        /// <summary>
        /// Gets or sets the target maximum level.
        /// </summary>
        [Description("Target maximum level")]
        [Units("units per AE per day")]
        [GreaterThan("TargetValue")]
        public double TargetMaximumValue { get; set; }

        /// <summary>
        /// Gets or sets the amount from other sources.
        /// </summary>
        [Description("Amount from other sources")]
        [Units("units per AE per day")]
        [GreaterThanEqualValue(0)]
        public double OtherSourcesValue { get; set; }

        /// <summary>
        /// Gets or sets the current target value.
        /// </summary>
        [JsonIgnore]
        public double Target { get; set; }

        /// <summary>
        /// Gets or sets the current maximum target value.
        /// </summary>
        [JsonIgnore]
        public double TargetMaximum { get; set; }

        /// <summary>
        /// Gets or sets the current stored level achieved.
        /// </summary>
        [JsonIgnore]
        public double CurrentAchieved { get; set; }

        /// <summary>
        /// Gets a value indicating whether the target has been achieved.
        /// </summary>
        [JsonIgnore]
        public bool TargetAchieved { get { return Math.Round(CurrentAchieved, 4) >= Math.Round(Target, 4); } }

        /// <summary>
        /// Gets a value indicating whether the target maximum has been achieved.
        /// </summary>
        [JsonIgnore]
        public bool TargetMaximumAchieved { get { return Math.Round(CurrentAchieved, 4) >= Math.Round(TargetMaximum, 4); } }
    }
}
