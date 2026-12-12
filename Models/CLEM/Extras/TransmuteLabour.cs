using Models.Core;
using Models.CLEM.Resources;
using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using Models.CLEM.Interfaces;
using System.Collections.Generic;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using System.Linq;
using System.IO;
using APSIM.Numerics;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides the amount of the Labour resource (B) required for the transmutation of shortfall resource (A).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Transmutation))]
    [Description("Identifies how the labour (as resource B) is transmuted into a shortfall resource (A, e.g.food)")]
    [HelpUri(@"Content/Features/Transmutation/TransmutationCostLabour.htm")]
    public class TransmuteLabour : CLEMModel, ITransmute, IValidatableObject
    {
        /// <summary>Represents the <c>resources</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <summary>Current shortfall packet size value.</summary>
        private double shortfallPacketSize = 1;
        
        /// <summary>Indicates whether shortfall whole packets.</summary>
        private bool shortfallWholePackets = false;
        
        /// <summary>Cached collection of groupings.</summary>
        private List<object> groupings;

        /// <inheritdoc/>
        [JsonIgnore]
        [field: NonSerialized]
        public IResourceType TransmuteResourceType { get; set; }

        /// <inheritdoc/>
        [Description("Days labour (B) per shortfall packet (A)")]
        [Required, GreaterThanEqualValue(0)]
        [Core.Display(EnabledCallback = "AmountPerPacketEnabled")]
        public double AmountPerPacket { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public string TransmuteResourceTypeName { get; set; }

        ///<inheritdoc/>
        [JsonIgnore]
        public TransmuteStyle TransmuteStyle { get; set; }

        ///<inheritdoc/>
        [JsonIgnore]
        public ResourceBaseWithTransactions ResourceGroup { get; set; }

        ///<inheritdoc/>
        [JsonIgnore]
        public string FinanceTypeForTransactionsName { get; set; }

        /// <summary>
        /// Determines whether using a non-direct transmute style with <c>AmountPerPacket</c>.
        /// </summary>
        /// <returns>True if using a non-direct transmute style with <c>AmountPerPacket</c>, otherwise false.</returns>
        public bool AmountPerPacketEnabled()
        {
            return TransmuteStyle != TransmuteStyle.Direct;
        }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            ResourceGroup = resources.FindResourceGroup<Labour>();
            shortfallPacketSize = (Parent as Transmutation).TransmutationPacketSize;
            shortfallWholePackets = (Parent as Transmutation).UseWholePackets;
            groupings = [.. Structure.FindChildren<RuminantGroup>()];
        }

        ///<inheritdoc/>
        public bool DoTransmute(ResourceRequest request, double shortfall, double requiredByActivities, ResourcesHolder holder, bool queryOnly)
        {
            request.Required = shortfall / shortfallPacketSize * AmountPerPacket;

            if (MathUtilities.IsPositive(request.Required))
            {
                request.FilterDetails = groupings;
                CLEMActivityBase.TakeLabour(request, !queryOnly, request.ActivityModel, resources,
                                            (request.ActivityModel is CLEMActivityBase) && (request.ActivityModel as CLEMActivityBase).AllowsPartialResourcesAvailable,
                                            Structure);
            }
            return (request.Provided >= request.Required);
        }

        ///<inheritdoc/>
        public double ShortfallPackets(double amount)
        {
            double unitsNeeded = amount / shortfallPacketSize;
            if (shortfallWholePackets)
            {
                unitsNeeded = Math.Ceiling(unitsNeeded);
            }

            return unitsNeeded;
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IResourceType parentResource = null;
            if (ResourceGroup is null)
            {
                parentResource = Structure.FindParent<CLEMResourceTypeBase>(recurse: true) as IResourceType;
                yield return new ValidationResult($"No [r=Labour] resource was found for a labour-based transmutation [{this.Name}] of [{parentResource.Name}]", ["Labour resource"]);
            }

            if (TransmuteStyle == TransmuteStyle.UsePricing)
            {
                parentResource ??= Structure.FindParent<CLEMResourceTypeBase>(recurse: true) as IResourceType;

                yield return new ValidationResult($"The UsePricing Transmute style is not supported in the [{this.Name}] of [{parentResource.Name}]", ["Transmte pricing"]);
            }
        }
        #endregion
    }

}


