using Models.CLEM.Reporting;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents a resource that needs to manage transactions.
    ///</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Description("This is the CLEM Resource Base Class and should not be used directly.")]
    [Version(1, 0, 1, "")]
    public class ResourceBaseWithTransactions : CLEMModel
    {
        /// <summary>
        /// Gets or sets the last transaction received.
        /// </summary>
        [JsonIgnore]
        public ResourceTransaction LastTransaction { get; set; } = new ResourceTransaction();

        /// <summary>
        /// Provides the full name of resource with parent name.
        /// </summary>
        public string FullName => $"{CLEMParentName}.{Name}";

        /// <summary>
        /// Resource transaction occurred Event handler.
        /// </summary>
        public event EventHandler TransactionOccurred;

        /// <summary>
        /// Provides transaction occurred event.
        /// </summary>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        protected void OnTransactionOccurred(EventArgs e)
        {
            TransactionOccurred?.Invoke(this, e);
        }

        /// <summary>
        /// Provides functionality to add all events when a new child is added to this resource group.
        /// </summary>
        /// <param name="child">The child added.</param>
        public virtual void AddNewResourceType(IResourceWithTransactionType child)
        {
            throw new NotImplementedException();
        }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        protected void OnSimulationCommencing(object sender, EventArgs e)
        {
            foreach (IResourceWithTransactionType childModel in Structure.FindChildren<IResourceWithTransactionType>())
                childModel.TransactionOccurred += Resource_TransactionOccurred;
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("Completed")]
        protected void OnSimulationCompleted(object sender, EventArgs e)
        {
            foreach (IResourceWithTransactionType childModel in Structure.FindChildren<IResourceWithTransactionType>())
                childModel.TransactionOccurred -= Resource_TransactionOccurred;
        }

        /// <summary>
        /// Triggers the transaction occurred event when a child resource has a transaction.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        protected void Resource_TransactionOccurred(object sender, EventArgs e)
        {
            OnTransactionOccurred(e);
        }

        /// <summary>
        /// Handles reporting transactions.
        /// </summary>
        public void PerformTransactionOccurred()
        {
            TransactionOccurred?.Invoke(this, null);
        }

    }
}


