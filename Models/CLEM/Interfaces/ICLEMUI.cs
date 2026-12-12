using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for components that store APSIMNG UI state for CLEM presenters.
    /// </summary>
    public interface ICLEMUI
    {
        /// <summary>
        /// Gets or sets the name of the user selected tab in the interface.
        /// </summary>
        string SelectedTab { get; set; }
    }
}
