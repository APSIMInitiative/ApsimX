using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Provides a timer based on pasture level.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ResourcePricing))]
    [Description("This timer is based on whether a pasture biomass (t/ha) is within a specified range.")]
    [HelpUri(@"Content/Features/Timers/PastureLevel.htm")]
    [Version(1, 0, 1, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ActivityTimerPastureLevel : CLEMModel, IActivityTimer, IActivityPerformedNotifier
    {
        /// <summary>Resource holder used to access resources.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <summary>
        /// CLEM event scheduler used by the timer.
        /// </summary>
        [Link] readonly CLEMEvents events = null;

        /// <summary>
        /// Pasture amount at first check.
        /// </summary>
        double amountAtFirstCheck;

        /// <summary>
        /// Time step index when checks begin.
        /// </summary>
        int checkTimeStepIntervalIndex = -1;

        /// <summary>
        /// Gets or sets the paddock or pasture to measure.
        /// </summary>
        [Description("GrazeFoodStore/pasture to measure")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Graze Food Store/pasture required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(GrazeFoodStore) } })]
        public string GrazeFoodStoreTypeName { get; set; }

        ///<inheritdoc/>
        public string StatusMessage { get; set; }

        /// <summary>
        /// Gets or sets the paddock or pasture model to measure.
        /// </summary>
        [JsonIgnore]
        public IGrazeFoodStoreType GrazeFoodStoreModel { get; set; }

        /// <summary>
        /// Gets or sets the minimum pasture level.
        /// </summary>
        [Description("Minimum pasture level (kg/ha) >=")]
        [Required, GreaterThanEqualValue(0)]
        public double MinimumPastureLevel { get; set; }

        /// <summary>
        /// Gets or sets the maximum pasture level.
        /// </summary>
        [Description("Maximum pasture level (kg/ha) <")]
        [Required, GreaterThan("MinimumPastureLevel", ErrorMessage = "Maximum pasture level must be greater than minimum pasture level")]
        public double MaximumPastureLevel { get; set; }

        /// <summary>
        /// Notify CLEM that this activity was performed.
        /// </summary>
        public event EventHandler ActivityPerformed;

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            GrazeFoodStoreModel = resources.FindResourceType<GrazeFoodStore, IGrazeFoodStoreType>(this, GrazeFoodStoreTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
        }

        /// <inheritdoc/>
        public bool ActivityDue
        {
            get
            {
                if (events.IntervalIndex != checkTimeStepIntervalIndex)
                {
                    amountAtFirstCheck = GrazeFoodStoreModel.KilogramsPerHa;
                    checkTimeStepIntervalIndex = events.IntervalIndex;
                }

                return (amountAtFirstCheck >= MinimumPastureLevel && amountAtFirstCheck < MaximumPastureLevel);
            }
        }

        /// <inheritdoc/>
        public bool Check(DateTime dateToCheck)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual void OnActivityPerformed(EventArgs e)
        {
            ActivityPerformed?.Invoke(this, e);
        }

    }
}


