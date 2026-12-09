using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Represents the range class for timers.
    /// </summary>
    public class TimerRange
    {
        /// <summary>Cached value used for events.</summary>
        private readonly CLEMEvents events;
        /// <summary>Indicates whether minimal setup.</summary>
        private readonly bool minimalSetup;

        /// <summary>
        /// Gets or sets the start of range.
        /// </summary>
        public TimerRangeItem Start { get; set; }
        /// <summary>
        /// Gets or sets the end of range.
        /// </summary>
        public TimerRangeItem End { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether is this a floating range.
        /// </summary>
        public bool IsFloatingRange { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether must use whole time step in range.
        /// </summary>
        public bool WholeTimeStepInRange { get; set; } = false;

        /// <summary>Cached collection of sequence timer list.</summary>
        private readonly IEnumerable<ActivityTimerSequence> sequenceTimerList;
        /// <summary>Cached value used for repeat interval.</summary>
        private readonly AgeSpecifier repeatInterval = new int[] { 0, 0, 0 };

        /// <summary>
        /// Initialises a new instance of the <see cref="TimerRange"/> class with the specified parameters.
        /// </summary>
        public TimerRange(CLEMEvents events, AgeSpecifier startDetails, AgeSpecifier endDetails, AgeSpecifier repeatInterval, bool wholeTimeStepInRange, IEnumerable<ActivityTimerSequence> sequences, bool minimalSetup = false)
        {
            if (events is null)
                throw new Exception("CLEMEvents link not provided to timer range");

            Start = new(events, startDetails, true);
            End = new(events, endDetails, false);
            this.sequenceTimerList = sequences;
            this.events = events;
            this.WholeTimeStepInRange = wholeTimeStepInRange;
            this.IsFloatingRange = (Start.ymd.year == 0) && (End.ymd.year == 0);
            this.repeatInterval = repeatInterval;
            this.minimalSetup = minimalSetup;
            if (Start.ErrorMessages.Count == 0 && End.ErrorMessages.Count == 0)
            {
                InitialiseRange();
            }
        }

        /// <summary>
        /// Provides convert the repeat interval to a string.
        /// </summary>
        /// <returns>The <see cref="string"/> value.</returns>
        public string RepeatIntervalToString()
        {
            string repeatString = "";
            if (IsFloatingRange)
            {
                if (repeatInterval.Parts.Sum() > 0)
                {
                    if (repeatInterval.Parts[0] > 0)
                        repeatString = $"{(repeatInterval.Parts[0] > 1 ? repeatInterval.Parts[0]: "") } year{(repeatInterval.Parts[0] > 1 ? "s" : "")}";
                    if (repeatInterval.Parts[1] > 0)
                        repeatString += $"{(repeatString == "" ? "" : "and ")}{(repeatInterval.Parts[1] > 1 ? repeatInterval.Parts[1] : "")} month{(repeatInterval.Parts[1] > 1 ? "s" : "")}";
                    if (repeatInterval.Parts[2] > 0)
                        repeatString += $"{(repeatString == "" ? "" : "and ")}{(repeatInterval.Parts[2] > 1 ? repeatInterval.Parts[2] : "")} day{(repeatInterval.Parts[2] > 1 ? "s" : "")}";
                    
                    string moreThanYearly = "";
                    if (repeatInterval.Parts[0] == 0 & repeatInterval.Parts.Sum() > 0)
                    {
                        moreThanYearly = " then";
                    }

                    repeatString = $"{moreThanYearly} every {repeatString}";
                }
                else
                {
                    repeatString = " every year";
                }
            }
            return repeatString;
        }

        /// <summary>
        /// Provides initialisation of the range based on intial dates provided.
        /// </summary>
        public void InitialiseRange()
        {
            // set up floating range and years when range crosses Dec-Jan
            if (IsFloatingRange)
            {
                if (Start.ymd.month > 0 && Start.ymd.month > End.ymd.month)
                {
                    Start.YearOffset = -1;
                }

                if (events.TimeStepStart.Year != 1)
                {
                    Start.Date = new DateTime(events.TimeStepStart.Year + Start.YearOffset, Start.ymd.month, Start.ymd.day);
                    End.Date = new DateTime(events.TimeStepStart.Year + End.YearOffset, End.ymd.month, End.ymd.day);
                }
                else
                {
                    // required to display descriptive summary in UI before the model is run
                    Start.Date = new DateTime(events.Clock.StartDate.Year + Start.YearOffset, Start.ymd.month, Start.ymd.day);
                    End.Date = new DateTime(events.Clock.StartDate.Year + End.YearOffset, End.ymd.month, End.ymd.day);
                }

                // if no interval provided then default to 1 year
                if (repeatInterval.Parts.Sum() == 0)
                {
                    repeatInterval.SetAgeSpecifier([1, 0, 0]);
                }

                // if being called for a descriptive summary presentation
                if (minimalSetup)
                {
                    return;
                }

                if (End.Date < events.TimeStepStart)
                {
                    while (End.Date < events.TimeStepStart)
                    {
                        MoveToNextRange();
                    }
                    return;
                }
            }
            TrimAndIdentifyTimeStepIndex();
        }

        /// <summary>
        /// Provides shift the range to the next defined occurence.
        /// </summary>
        public void MoveToNextRange()
        {
            // if not floating range then return
            if (!IsFloatingRange)
            {
                return;
            }

            // if floating range then move start and end dates forward by interval specified
            Start.Date = Start.Date.AddYears(repeatInterval.Parts[0]).AddMonths(repeatInterval.Parts[1]).AddDays(repeatInterval.Parts[2]); // shift end date by interval
            End.Date = End.Date.AddYears(repeatInterval.Parts[0]).AddMonths(repeatInterval.Parts[1]).AddDays(repeatInterval.Parts[2]); // shift end date by interval

            // if monthly increment (no daily component)
            // and if endDate month is February
            if (repeatInterval.Parts[2] == 0 && End.Date.Month == 2)
            {
                // set end day to account for leap years
                DateTime.DaysInMonth(End.Date.Year, End.Date.Month);
            }

            TrimAndIdentifyTimeStepIndex();
        }

        /// <summary>Provides shift the range to the next defined occurrence.</summary>
        private void TrimAndIdentifyTimeStepIndex()
        {
            // alter start and end dates to be in range if whole time step in range required
            var startEnd = events.GetTimeStepRangeContainingDate(Start.Date);
            if (WholeTimeStepInRange && startEnd.start < Start.Date)
                Start.Date = startEnd.end;
            startEnd = events.GetTimeStepRangeContainingDate(End.Date);
            if (WholeTimeStepInRange && startEnd.end > End.Date)
                End.Date = startEnd.start;

            // get time-step index for start and end
            Start.TimeStepIndex = events.CalculateTimeStepIntervalIndex(Start.Date);
            End.TimeStepIndex = events.CalculateTimeStepIntervalIndex(End.Date);
        }

        /// <summary>
        /// Is date in range.
        /// </summary>
        /// <param name="date">The date to check.</param>
        /// <returns>True if the date is in this range, otherwise false.</returns>
        public bool IsInRange(DateTime date)
        {
            _ = events.CalculateTimeStepIntervalIndex(date);
            if (IsFloatingRange)
            {
                //todo
                // create copy of start and end dates
                // walk back in annual steps until end of range is < date
                // if in range true
            }
            else
            {
                if (date < Start.Date || date > End.Date)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Is current time step in range.
        /// </summary>
        /// <returns>True if the current time step is in this range, otherwise false.</returns>
        public bool IsInRange()
        {
            if (events is null)
            {
                return false;
            }

            return IsInRange(events.IntervalIndex);
        }

        /// <summary>
        /// Is time step index in range.
        /// </summary>
        /// <param name="timeStepIndex">The index of the current time step.</param>
        /// <returns>True if the index is in this range, otherwise false.</returns>
        public bool IsInRange(int timeStepIndex)
        {
            if (events is null)
            {
                return false;
            }

            if (timeStepIndex >= Start.TimeStepIndex && timeStepIndex <= End.TimeStepIndex)
            {
                return ActivityTimerSequence.IsInSequence(sequenceTimerList, timeStepIndex - Start.TimeStepIndex);
            }

            if (IsFloatingRange && timeStepIndex > End.TimeStepIndex)
            {
                MoveToNextRange();
            }
            return false;
        }
    }
}
