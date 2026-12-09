using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for activity timer components that determine whether an activity is performed.
    /// </summary>
    public interface IActivityTimer
    {
        /// <summary>
        /// Gets a value indicating whether the activity is due in the current time step.
        /// </summary>
        bool ActivityDue { get; }

        /// <summary>
        /// Provides a value indicating whether the activity is due for a specified date.
        /// </summary>
        /// <param name="date">The date to assess.</param>
        /// <returns>True if the activity is due for the date, otherwise false.</returns>
        bool Check(DateTime date);

        /// <summary>
        /// Handles the activity performed trigger.
        /// </summary>
        /// <param name="e">The event data.</param>
        void OnActivityPerformed(EventArgs e);

        /// <summary>
        /// Gets or sets a status message for this performed timer.
        /// </summary>
        string StatusMessage { get; set; }
    }
}
