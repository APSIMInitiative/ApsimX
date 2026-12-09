using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a parcel of land on the farm which based on soil or land type is predicted to have specific
    /// production.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Land))]
    [Description("This resource represents a land type (e.g. clay region). Bunded and interbund land areas must be separated into individual land types, but paddocks are managed by activities")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Land/LandType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class LandType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <inheritdoc/>
        [Description("Units")]
        public string Units { get { return (Parent as Land).UnitsOfArea; } }

        /// <summary>
        /// Gets or sets the area provided.
        /// </summary>
        [Description("Land area")]
        [Required, GreaterThanValue(0)]
        public double LandArea { get; set; }

        /// <summary>
        /// Gets or sets the unusable portion - Buildings, paths etc. (%).
        /// </summary>
        /// <remarks>
        /// The unusable area can represent buildings, roads, paths, etc.
        /// </remarks>
        [Description("Proportion taken up with buildings etc.")]
        [Required, Proportion]
        public double PortionBuildings { get; set; }

        /// <summary>
        /// Gets or sets the proportion of the area to allocate.
        /// </summary>
        /// <remarks>
        /// This can be used to specifiy the proportion of the land that in inaccessible to animals and
        /// will not be grazed.
        /// </remarks>
        [Description("Allocate only proportion of Land area")]
        [Required, Proportion, GreaterThanValue(0)]
        public double ProportionOfTotalArea { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the soil type or land type id label.
        /// </summary>
        [Description("Land type id")]
        [Required]
        public string SoilType { get; set; }

        /// <summary>
        /// Gets the total area available.
        /// </summary>
        [JsonIgnore]
        public double UsableArea { get { return Math.Round(this.LandArea * ProportionOfTotalArea, 5); } }

        /// <summary>
        /// A list of currently allocated land.
        /// </summary>
        [JsonIgnore]
        public List<LandActivityAllocation> AllocatedActivitiesList;

        /// <summary>The activity requesting remaining land value.</summary>
        /// <remarks>
        /// Certain activities have a switch that allows them to dynamically use the unallocated land rather than request
        /// a specific amount.
        /// </remarks>
        private CLEMModel ActivityRequestingRemainingLand;

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            AddToResource(UsableArea, null, null, "Starting value");

            // take away buildings (allows building to change over time. 
            if (PortionBuildings > 0)
            {
                ResourceRequest resourceRequest = new()
                {
                    ActivityModel = this,
                    AllowTransmutation = false,
                    Category = "Allocate buildings",
                    Required = UsableArea * PortionBuildings,
                    Resource = this as IResourceType,
                    ResourceTypeName = this.Name,
                };
                this.RemoveFromResource(resourceRequest);
            }
        }

        #region Transactions

        /// <summary>
        /// Provides add to the land store.
        /// </summary>
        /// <param name="resourceAmount">
        /// Object to add.
        /// </param>
        /// <param name="activity">Name of activity adding resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">The transaction category.</param>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            if (resourceAmount.GetType().ToString() != "System.Double")
                throw new Exception(String.Format("ResourceAmount object of type [{0}] is not supported. Add method in [r={1}]", resourceAmount.GetType().ToString(), this.GetType().ToString()));

            double addAmount = (double)resourceAmount;

            if (AmountAvailable + addAmount > UsableArea)
            {
                addAmount = AmountAvailable + addAmount - UsableArea;
                string message = $"Tried to add more available land to [r={Name}] than exists.";
                Summary.WriteMessage(this, message, MessageType.Warning);
            }

            if (addAmount == 0)
                return;

            Add(addAmount);

            ReportTransaction(TransactionType.Gain, addAmount, activity, relatesToResource, category, this);

            if (category != "Starting value")
            {
                UpdateLandAllocatedList(activity, addAmount, true);
                // adjust activity using all remaining land as well.
                if (ActivityRequestingRemainingLand != null && ActivityRequestingRemainingLand != activity)
                    UpdateLandAllocatedList(ActivityRequestingRemainingLand, addAmount, false);
            }
        }

        /// <summary>
        /// Provides remove from the land store.
        /// </summary>
        /// <param name="request">Resource request class with details.</param>
        public new void RemoveFromResource(ResourceRequest request)
        {
            if (request.Required == 0)
                return;

            double amountRemoved = request.Required;
            // avoid taking too much
            amountRemoved = Math.Min(AmountAvailable, amountRemoved);

            if (request.Category != "Assign unallocated")
                RemoveFromResource(amountRemoved, request.TransactionPending?request:null);
            else
            {
                // activitiy requesting all unallocated land.
                if (ActivityRequestingRemainingLand == null)
                    ActivityRequestingRemainingLand = request.ActivityModel;
                else if (ActivityRequestingRemainingLand != request.ActivityModel)
                    // error! more than one activity is requesting all unallocated land.
                    throw new ApsimXException(this, "More than one activity [" + ActivityRequestingRemainingLand.Name + "] and [" + request.ActivityModel.Name + "] is requesting to use all unallocated land from land type [" + Name + "]");
            }

            request.Provided = amountRemoved;

            if (request.Category != "Assign unallocated")
                ReportTransaction(TransactionType.Loss, amountRemoved, request.ActivityModel, request.RelatesToResource, request.Category, this);

            UpdateLandAllocatedList(request.ActivityModel, amountRemoved, false);
            // adjust activity using all remaining land as well.
            if (ActivityRequestingRemainingLand != null && ActivityRequestingRemainingLand != request.ActivityModel)
                UpdateLandAllocatedList(ActivityRequestingRemainingLand, amountRemoved, true);
        }

        /// <inheritdoc/>
        public new void Set(double newValue)
        {
            throw new NotImplementedException("Set() method of LandType is not currently implemented. Use add and Remove to modify this resource.");
        }

        /// <summary>Updates the land allocated list based on an activity change.</summary>
        /// <param name="activity">The activity.</param>
        /// <param name="amountChanged">The amountChanged.</param>
        /// <param name="added">Indicates whether the land was added.</param>
        private void UpdateLandAllocatedList(CLEMModel activity, double amountChanged, bool added)
        {
            AllocatedActivitiesList ??= [];

            // find activity in list
            LandActivityAllocation allocation = AllocatedActivitiesList.Where(a => a.Activity.Name == activity.Name).FirstOrDefault();
            if (allocation != null)
            {
                // modify - remove if added by activity and add if removed or taken for the activity
                allocation.LandAllocated += amountChanged * (added ? -1 : 1);
                if (allocation.LandAllocated < 0.00001)
                    AllocatedActivitiesList.Remove(allocation);
            }
            else
            {
                // if resource was removed by activity it is added to the activty 
                if (!added && amountChanged > 0)
                {
                    AllocatedActivitiesList.Add(new LandActivityAllocation()
                    {
                        LandName = this.Name,
                        Activity = activity,
                        LandAllocated = amountChanged,
                        ActivityName = (activity.Name == this.Name) ? "Buildings" : activity.Name
                    });
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Represents class to store land allocation details.
    /// </summary>
    [Serializable]
    public class LandActivityAllocation
    {
        /// <summary>
        /// Gets or sets the name of activity using the land.
        /// </summary>
        public string LandName { get; set; }

        /// <summary>
        /// Gets or sets the unique activity ID.
        /// </summary>
        public CLEMModel Activity { get; set; }

        /// <summary>
        /// Gets or sets the name for activity.
        /// </summary>
        public string ActivityName { get; set; }

        /// <summary>
        /// Gets or sets the amount of land allocated.
        /// </summary>
        public double LandAllocated { get; set; }
    }

}


