using Models.CLEM.Interfaces;
using Models.CLEM.Extras;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents a request for resources to be provided from a ResourceType.
    ///</summary> 
    [Serializable]
    public class ResourceRequest
    {
        ///<summary>
        /// Gets or sets the link to resource being requested.
        ///</summary> 
        [JsonIgnore]
        public IResourceType Resource { get; set; }

        ///<summary>
        /// Gets or sets the type of resource being requested.
        ///</summary> 
        [JsonIgnore]
        [field: NonSerialized]
        public Type ResourceType { get; set; }

        ///<summary>
        /// Gets or sets the name of resource type being requested.
        ///</summary> 
        public string ResourceTypeName { get; set; }

        ///<summary>
        /// Gets or sets the Activity component requesting resource.
        ///</summary> 
        public CLEMModel ActivityModel { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for instance of activity requesting resources.
        /// </summary>
        /// <remarks>
        /// Used to allow multiple concurrent resource requests i.e labour types.
        /// </remarks>
        public Guid ActivityID { get; set; }

        ///<summary>
        /// Gets or sets the category to associate with the request.
        ///</summary> 
        public string Category { get; set; }

        ///<summary>
        /// Gets or sets the another resource this transaction relates to (not uses).
        ///</summary> 
        public string RelatesToResource { get; set; }

        ///<summary>
        /// Gets or sets the amount required.
        ///</summary> 
        public double Required { get; set; }

        ///<summary>
        /// Gets or sets the amount available.
        ///</summary> 
        public double Available { get; set; }

        ///<summary>
        /// Gets or sets the amount provided.
        ///</summary> 
        public double Provided { get; set; }

        ///<summary>
        /// Gets or sets the value of the resource provided.
        ///</summary> 
        public double Value { get; set; }

        ///<summary>
        /// Gets or sets the filtering and sorting items list.
        ///</summary> 
        public List<object> FilterDetails { get; set; }

        ///<summary>
        /// Gets or sets the additional details provided with this request.
        ///</summary> 
        public object AdditionalDetails { get; set; }

        ///<summary>
        /// Gets or sets a value specifying whether to allow transmutation.
        ///</summary> 
        public bool AllowTransmutation { get; set; } = false;

        ///<summary>
        /// Gets or sets the successful transmutation.
        ///</summary> 
        public Transmutation SuccessfulTransmutation { get; set; } = null;

        ///<summary>
        /// Gets a value indicating whether transmutation is possible.
        ///</summary> 
        public bool TransmutationPossible { get { return (SuccessfulTransmutation != null); } }

        /// <summary>
        /// Gets or sets the market transactions multiplier.
        /// </summary>
        /// <remarks>
        /// Default 0 does not apply multiplier.
        /// </remarks>
        public double MarketTransactionMultiplier { get; set; }

        /// <summary>
        /// The details if this request comes from a companion model managing resources.
        /// </summary>
        public (string type, string identifier, string unit) CompanionModelDetails { get; set; }

        /// <summary>
        /// Gets or sets the final outcome if shortfall for reporting to shortfall reports.
        /// </summary>
        public string ShortfallStatus { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether this request uses the pending resource pathway with the transaction reported at a later time.
        /// </summary>
        public bool TransactionPending { get; set; } = false;
    }

    ///<summary>
    /// Represents information for a food parcel eaten.
    ///</summary> 
    public class HumanFoodParcel
    {
        /// <summary>
        /// Gets or sets the link to the food store.
        /// </summary>
        public HumanFoodStoreType FoodStore { get; set; }

        /// <summary>
        /// Gets or sets the pool of food.
        /// </summary>
        public HumanFoodStorePool Pool { get; set; }

        /// <summary>
        /// Gets or sets the number of months before expires.
        /// </summary>
        public int Expires { get; set; }

        /// <summary>
        /// Gets or sets the proportion eaten.
        /// </summary>
        public double Proportion { get; set; }
    }

    /// <summary>
    /// Represents arguments for reporting transaction details.
    /// </summary>
    [Serializable]
    public class ResourceRequestEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the resource request details.
        /// </summary>
        public ResourceRequest Request { get; set; }
    }

    /// <summary>
    /// Represents arguments for reporting last activity performed details.
    /// </summary>
    [Serializable]
    public class ActivityPerformedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets the name of activity.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the status at time of reporting.
        /// </summary>
        public ActivityStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the additional status message.
        /// </summary>
        public string StatusMessage { get; set; }

        /// <summary>
        /// Gets or sets the unique activity Id.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Gets or sets the type of model reported.
        /// </summary>
        public int ModelType { get; set; }

        /// <summary>
        /// Gets or sets the indentation level of the activity in the tree.
        /// </summary>
        public int Indent { get; set; }
    }

    /// <summary>
    /// Provides the types of activities performed.
    /// </summary>
    public enum ActivityPerformedType
    {
        /// <summary>
        /// Activity.
        /// </summary>
        Activity = 0,
        /// <summary>
        /// Activity folder.
        /// </summary>
        Folder = 1,
        /// <summary>
        /// Activity timer.
        /// </summary>
        Timer = 2

    }
}
