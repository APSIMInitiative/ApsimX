using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Provides a timer based on calendar ranges, including specific dates, month ranges,
    /// day-of-year ranges, and floating ranges with repeat intervals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ResourcePricing))]
    [ValidParent(ParentType = typeof(SummariseRuminantHerd))]
    [ValidParent(ParentType = typeof(ReportRuminantHerd))]
    [Description("This timer defines a calendar period in which to perform activities")]
    [HelpUri(@"Content/Features/Timers/Calendar.htm")]
    [Version(1, 0, 1, "Release version based on monthly time-step.")]
    [Version(2, 0, 1, "New combined timer that handles all time-step intervals.")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ActivityTimerCalendar : CLEMModel, IActivityTimer, IActivityPerformedNotifier, IValidatableObject
    {
        /// <summary>CLEM event scheduler used by the timer.</summary>
        [Link]
        private readonly CLEMEvents events = null;

        /// <summary>Gets or sets the timer range used for calendar checks.</summary>
        private TimerRange Range { get; set; }

        /// <summary>Last assessed time step index.</summary>
        private int lastAssessedTimeStepIndex = -1;

        /// <summary>Last assessed activity-due outcome.</summary>
        private bool lastAssessedOutcome = false;

        /// <summary>
        /// Gets or sets the start of range in a user friendly format of "years (optional), months (optional), days".
        /// </summary>
        [Description("Start of range details")]
        [Category("Timer", "Range")]
        public AgeSpecifier StartDetails { get; set; } = new int[] { 0, 0, 0 };

        /// <summary>
        /// Gets or sets the end of range in a user friendly format of "years (optional), months (optional), days".
        /// </summary>
        [Description("End of range details")]
        [Category("Timer", "Range")]
        public AgeSpecifier EndDetails { get; set; } = new int[] { 0, 0, 0 };

        /// <summary>
        /// Gets or sets an interval based on years, months, and days before a floating range is repeated.
        /// </summary>
        [Description("Interval between repeated ranges")]
        [Category("Timer", "Repeat")]
        public AgeSpecifier RepeatInterval { get; set; } = new int[] { 0, 0, 0 };

        /// <summary>
        /// Gets or sets a value specifying whether the timer is true only when the whole time step is in range.
        /// </summary>
        [Description("Whole time-step must be in range")]
        [Core.Display(VisibleCallback = "IsSubMonthlyTimeStep")]
        [Category("Timer", "Conditions")]
        public bool WholeTimeStepMustBeInRange { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether the timer result should be inverted (not in selected range).
        /// </summary>
        [Description("Invert (NOT in selected range)")]
        [Category("Timer", "Range")]
        [Required]
        public bool Invert { get; set; }

        ///<inheritdoc/>
        public string StatusMessage { get; set; }

        /// <summary>
        /// Activity performed.
        /// </summary>
        public event EventHandler ActivityPerformed;

        /// <summary>
        /// Determines whether a non-monthly time step is being used from <see cref="CLEMEvents"/> for custom property display.
        /// </summary>
        /// <returns>True if a non-monthly time step is being used, otherwise false.</returns>
        public bool IsSubMonthlyTimeStep()
        {
            return (events?.TimeStep ?? TimeStepTypes.Daily) != TimeStepTypes.Monthly;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            Range = new(events, StartDetails, EndDetails, RepeatInterval, WholeTimeStepMustBeInRange, Structure.FindChildren<ActivityTimerSequence>());
        }

        /// <summary>
        /// Gets a value indicating whether the activity is due.
        /// </summary>
        /// <returns>True if the activity is due in the current time step, otherwise false.</returns>
        public bool ActivityDue
        {
            get
            {
                if (events is null)
                {
                    return true;
                }

                if (events.IntervalIndex == lastAssessedTimeStepIndex)
                {
                    return lastAssessedOutcome;
                }

                bool inRange = Range.IsInRange();
                inRange = (Invert) ? !inRange : inRange;
                if (inRange)
                {
                    // report activity performed.
                    ActivityPerformedEventArgs activitye = new()
                    {
                        Name = Name,
                        Status = ActivityStatus.Timer,
                        Id = UniqueID.ToString(),
                    };
                    OnActivityPerformed(activitye);
                }
                lastAssessedTimeStepIndex = events.IntervalIndex;
                lastAssessedOutcome = inRange;

                return inRange;
            }
        }

        /// <inheritdoc/>
        public bool Check(DateTime dateToCheck)
        {
            bool inRange = IsInRange(dateToCheck);
            return (Invert) ? !inRange : inRange;
        }

        /// <summary>Determines whether the specified date is in range.</summary>
        /// <param name="date">The date to assess.</param>
        /// <returns>True if the date is in range, otherwise false.</returns>
        private bool IsInRange(DateTime date)
        {
            bool inRange = Range?.IsInRange(date)??false;
            return (Invert) ? !inRange : inRange;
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
            // if all details blank error for each of start and end
            foreach (string message in Range.Start.ErrorMessages)
            {
                yield return new ValidationResult($"Start: {message}", [nameof(StartDetails)]);
            }
            foreach (string message in Range.End.ErrorMessages)
            {
                yield return new ValidationResult($"End: {message}", [nameof(EndDetails)]);
            }

            if (Range.Start.Date > Range.End.Date)
            {
                yield return new ValidationResult("Start date must be before end date", [nameof(StartDetails), nameof(EndDetails)]);
            }

            // Check if either but not both Start and End ymd.year = 0
            if ((Range.Start.ymd.year == 0 && Range.End.ymd.year != 0) || (Range.Start.ymd.year != 0 && Range.End.ymd.year == 0))
            {
                yield return new ValidationResult("Either both or neither of Start and End year must be 0", [nameof(StartDetails), nameof(EndDetails)]);
            }
        }

        #endregion

    }
}


