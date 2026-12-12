using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for components that raise activity-performed notifications.
    /// </summary>
    public interface IActivityPerformedNotifier
    {
        /// <summary>
        /// Activity performed event handler.
        /// </summary>
        event EventHandler ActivityPerformed;
    }
}
