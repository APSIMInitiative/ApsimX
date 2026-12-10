using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Represents the start or end details of a timer range.
    /// </summary>
    public class TimerRangeItem
    {
        /// <summary>
        /// Gets or sets the date of the range item.
        /// </summary>
        public DateTime Date { get; set; }

        /// <summary>
        /// A tuple representing the year, month, and day of the range item.
        /// </summary>
        public (int year, int month, int day) ymd = (0, 0, 0);

        /// <summary>
        /// Gets or sets a value specifying whether this is a month-only range item.
        /// </summary>
        public bool IsMonthOnly { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether this item represents the start of a range.
        /// </summary>
        public bool IsStartOfRange { get; set; } = false;

        /// <summary>
        /// Gets or sets the time step index for this range date item.
        /// </summary>
        public int TimeStepIndex { get; set; }

        /// <summary>
        /// Gets or sets a list of error messages generated while creating this item.
        /// </summary>
        public List<string> ErrorMessages { get; set; } = [];

        /// <summary>
        /// Gets or sets the year offset to allow month ranges across Dec-Jan.
        /// </summary>
        public int YearOffset { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="TimerRangeItem"/> class with the specified parameters.
        /// </summary>
        /// <param name="events">Access to CLEMEvents model.</param>
        /// <param name="details">Details specifying the date and time as an AgeSpecifier.</param>
        /// <param name="startOfRange">Determines if this is a date unit at start of range.</param>
        public TimerRangeItem(CLEMEvents events, AgeSpecifier details, bool startOfRange)
        {
            this.IsStartOfRange = startOfRange;
            ymd = GetDateParts(details, events);
            UpdateDate(events);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            string dateString;

            if (ErrorMessages.Count > 0)
            {
                return string.Join(", ", ErrorMessages);
            }

            if (ymd.month > 0)
            {
                if (ymd.day > 0 & IsMonthOnly == false)
                {
                    dateString = $"{ymd.day} {DateTimeFormatInfo.CurrentInfo.GetAbbreviatedMonthName(ymd.month)}";
                }
                else
                {
                    dateString = $"{DateTimeFormatInfo.CurrentInfo.GetAbbreviatedMonthName(ymd.month)}";
                }
            }
            else
            {
                dateString = new DateTime(1999, 1, 1).AddDays(ymd.day - 1).ToString("dd MMM", CultureInfo.CurrentCulture);
            }

            if (ymd.year > 0)
            {
                dateString += $" {ymd.year}";
            }

            return dateString;
        }

        /// <summary>Updates the date using the provided event clock and date parts.</summary>
        /// <param name="events">The CLEM events used to access clock details.</param>
        private void UpdateDate(CLEMEvents events)
        {
            if (ErrorMessages.Count > 0)
            {
                return;
            }

            if (ymd.year == 0 && ymd.month == 0 && ymd.day == 0)
            {
                ErrorMessages.Add("Empty date specifier supplied");
                return;
            }

            if (ymd.year > 0)
            {
                Date = new DateTime(ymd.year, ymd.month, ymd.day);
            }
            else if (ymd.month > 0)
            {
                Date = new DateTime(events.Clock.StartDate.Year, ymd.month, ymd.day);
            }
            else if (ymd.day > 0)
            {
                Date = new DateTime(events.Clock.StartDate.Year, events.Clock.StartDate.Month, ymd.day);
            }
            else
            {
                Date = new DateTime(1900,0,0);
            }
        }

        /// <summary>Provides the date parts (y, m, d) from an <c href="AgeSpecifer"/>.</summary>
        /// <param name="details">An AgeSpefier providing details,.</param>
        /// <param name="events">The CLEMEvents component.</param>
        /// <returns>The year, month, and day values extracted from the supplied date details.</returns>
        private (int year, int month, int day) GetDateParts(AgeSpecifier details, CLEMEvents events)
        {
            (int year, int month, int day) dateParts = (0, 0, 0);

            if (details.Parts.Sum() == 0)
            {
                ErrorMessages.Add("Empty date specifier supplied");
                return dateParts;
            }

            if (details.Parts[0] < 0 | details.Parts[1] < 0 | details.Parts[2] < 0)
            {
                ErrorMessages.Add("Invalid date parts. All values (y,m,d) must be greater than or equal to 0");
                return dateParts;
            }

            if (details.Parts[1] > 0 && details.Parts[1] > 12)
            {
                ErrorMessages.Add("Month must be between 1 and 12 when providing details with date or month style (x,m,x)");
                return dateParts;
            }

            int yearToUse = events.Clock.StartDate.Year;
            // the year is provided
            if (details.Parts[0] > 0)
            {
                dateParts.year = details.Parts[0];
                yearToUse = dateParts.year;
            }

            if (details.Parts[2] > 0) // day provided
            {
                if (details.Parts[1] > 0) // day and month provided
                {
                    if (details.Parts[2] > DateTime.DaysInMonth(yearToUse, details.Parts[1]))
                    {
                        ErrorMessages.Add($"Invalid days [{details.Parts[2]}] of month [{details.Parts[1]}] for style (x,m,d)");
                        return (0, 0, 0); // will be treated as error in validation
                    }
                    dateParts.month = details.Parts[1];
                    dateParts.day = details.Parts[2];
                }
                else // no month. start from first day of year (default 1999)
                {
                    DateTime date = new DateTime(yearToUse, 1, 1).AddDays(details.Parts[2] - 1);
                    dateParts = (dateParts.year, date.Month, date.Day);
                }
            }
            else // no day provided
            {
                if (details.Parts[0] > 0 && details.Parts[1] == 0) // and only year need to provide month
                {
                    details.Parts[1] = IsStartOfRange ? 1 : 12;
                    dateParts.month = details.Parts[1];
                }
                if (details.Parts[1] == 0) // no month
                {
                    ErrorMessages.Add($"Missing month for style (x,m,d)");
                    return (0, 0, 0); // will be treated as error in validation
                }
                else
                {
                    dateParts.month = details.Parts[1];
                }
                dateParts.day = IsStartOfRange ? 1 : DateTime.DaysInMonth(yearToUse, dateParts.month);
            }

            // if year and missing month
            if (dateParts.year > 0 && dateParts.month == 0)
            {
                ErrorMessages.Add($"Missing month for style (x,m,d)");
                return (0, 0, 0); // will be treated as error in validation
            }
            // if month and missing day
            if (dateParts.month > 0 && dateParts.day == 0)
            {
                ErrorMessages.Add($"Missing day for style (x,m,d)");
                return (0, 0, 0); // will be treated as error in validation
            }

            return (dateParts.year, dateParts.month, dateParts.day);
        }
    }
}
