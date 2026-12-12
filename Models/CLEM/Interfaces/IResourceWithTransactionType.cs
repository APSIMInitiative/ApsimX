using Models.CLEM.Extras;
using Docker.DotNet.Models;
using System;
using Models.CLEM.Reporting;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for resource components that report transactions.
    /// </summary>
    public interface IResourceWithTransactionType
    {
        /// <summary>
        /// Resource transaction occurred event handler.
        /// </summary>
        event EventHandler TransactionOccurred;

        /// <summary>
        /// Gets or sets the last transaction received.
        /// </summary>
        ResourceTransaction LastTransaction { get; set; }

        /// <summary>
        /// Gets the last gain transaction amount.
        /// </summary>
        double LastGain { get; }
    }
}
