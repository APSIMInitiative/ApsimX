using System.ComponentModel;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for activities that report partial-resource actions.
    /// </summary>
    public interface IReportPartialResourceAction
    {
        /// <summary>
        /// Gets or sets a value specifying the action to perform when resources are insufficient.
        /// </summary>
        public OnPartialResourcesAvailableActionTypes OnPartialResourcesAvailableAction { get; set; }

        /// <summary>
        /// Gets a value indicating whether the activity supports partial resource actions.
        /// </summary>
        public bool AllowsPartialResourcesAvailable { get; }

        /// <summary>
        /// Gets or sets a value specifying the current status of this activity component.
        /// </summary>
        public ActivityStatus Status { get; set; }

        /// <summary>
        /// Gets the additional message relating to the current status of this activity component.
        /// </summary>
        public string StatusMessage { get; }
    }
}
