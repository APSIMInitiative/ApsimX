using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Provides an activity timer linked to an existing timer.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Description("This timer provides a link to an existing timer")]
    [HelpUri(@"Content/Features/Timers/LinkedTimer.htm")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ResourcePricing))]
    [ValidParent(ParentType = typeof(ReportResourceBalances))]
    [ValidParent(ParentType = typeof(SummariseRuminantHerd))]
    [ValidParent(ParentType = typeof(ReportRuminantHerd))]
    [Version(1, 0, 1, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ActivityTimerLinked : CLEMModel, IActivityTimer, IActivityPerformedNotifier, IValidatableObject
    {
        /// <summary>Available timers in the current zone.</summary>
        [NonSerialized]
        private IEnumerable<IActivityTimer> timersAvailable;

        /// <summary>The linked timer selected for use.</summary>
        [NonSerialized]
        private IActivityTimer linkedTimer;

        /// <summary>
        /// Gets or sets the name of the existing timer.
        /// </summary>
        [Description("Existing timer to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetAllTimerNames")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "An existing timer must be selected")]
        public string ExistingTimerName { get; set; }

        /// <summary>
        /// Notify CLEM that timer was ok.
        /// </summary>
        public event EventHandler ActivityPerformed;

        ///<inheritdoc/>
        public string StatusMessage { get; set; }

        /// <inheritdoc/>
        public bool ActivityDue
        {
            get
            {
                return linkedTimer?.ActivityDue ?? false;
            }
        }

        /// <summary>Provides all enabled timers available in the current zone to timersAvailable.</summary>
        private void GetAllTimersAvailable()
        {
            var zone = Structure.FindParent<Zone>(recurse: true);
            timersAvailable = Structure.FindChildren<IActivityTimer>(relativeTo: zone, recurse: true).Where(a => (a as IModel).Enabled);
        }

        /// <summary>Gets all timer names available for selection.</summary>
        /// <returns>A list of available timer names.</returns>
        private List<string> GetAllTimerNames()
        {
            GetAllTimersAvailable();
            return [.. timersAvailable.Cast<Model>().Select(a => $"{a.Parent.Name}.{a.Name}")];
        }

        /// <inheritdoc/>
        public bool Check(DateTime dateToCheck)
        {
            if (linkedTimer != null)
                return linkedTimer.Check(dateToCheck);
            else
                return false;
        }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            GetAllTimersAvailable();
            linkedTimer = timersAvailable.Cast<Model>().Where(a => $"{a.Parent.Name}.{a.Name}" == ExistingTimerName).FirstOrDefault() as IActivityTimer;
        }

        /// <inheritdoc/>
        public virtual void OnActivityPerformed(EventArgs e)
        {
            ActivityPerformed?.Invoke(this, e);
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (linkedTimer is null)
            {
                string errorMsg;
                if (ExistingTimerName is null)
                {
                    errorMsg = "No existing timer has been specified";
                }
                else
                {
                    errorMsg = $"The timer {ExistingTimerName} could not be found.{Environment.NewLine}Ensure the name matches the name of an enabled timer in the simulation tree below the same ZoneCLEM";
                }

                yield return new ValidationResult(errorMsg, ["Linked timer"]);
            }
        }
        #endregion
    }
}


