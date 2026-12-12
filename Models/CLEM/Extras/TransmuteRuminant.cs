using APSIM.Numerics;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides the individual ruminants (B) required for the transmutation of shortfall
    /// resource (A).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Transmutation))]
    [Description("Identifies how ruminants (as resource B) are transmuted into a shortfall resource (A, e.g.food)")]
    [HelpUri(@"Content/Features/Transmutation/TransmuteRuminant.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class TransmuteRuminant : CLEMModel, ITransmute, IValidatableObject
    {
        /// <summary>Represents the <c>resources</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>Current shortfall packet size value.</summary>
        private double shortfallPacketSize = 1;
        
        /// <summary>Indicates whether shortfall whole packets.</summary>
        private bool shortfallWholePackets = false;
        
        /// <summary>Cached value used for finance type.</summary>
        private FinanceType financeType = null;
        
        /// <summary>Cached value used for shortfall pricing.</summary>
        private ResourcePricing shortfallPricing = null;
        
        /// <summary>Cached collection of groupings.</summary>
        private IEnumerable<RuminantGroup> groupings;

        /// <inheritdoc/>
        [JsonIgnore]
        [field: NonSerialized]
        public IResourceType TransmuteResourceType { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public string TransmuteResourceTypeName { get; set; }

        /// <inheritdoc/>
        [Description("Transmute style")]
        public TransmuteStyle TransmuteStyle { get ; set; }

        /// <summary>
        /// Gets or sets a value specifying the pricing style.
        /// </summary>
        [Description("Measure of ruminant (for direct transmute)")]
        public PricingStyleType DirectExchangeStyle { get; set; }

        /// <inheritdoc/>
        [Description("Amount (B) per packet (A)")]
        [Required, GreaterThanEqualValue(0)]
        [Core.Display(EnabledCallback = "AmountPerPacketEnabled")]
        public double AmountPerPacket { get; set; }

        ///<inheritdoc/>
        [JsonIgnore]
        public ResourceBaseWithTransactions ResourceGroup { get; set; }

        ///<inheritdoc/>
        [Description("Resource for price-based transactions")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "No transactions", typeof(Finance) } })]
        public string FinanceTypeForTransactionsName { get; set; } = "No transactions";

        /// <summary>
        /// Determines whether using the direct transmute style with <c>AmountPerPacket</c>.
        /// </summary>
        /// <returns>True if using the direct transmute style with <c>AmountPerPacket</c>, otherwise false.</returns>
        public bool AmountPerPacketEnabled()
        {
            return TransmuteStyle == TransmuteStyle.Direct;
        }

        ///<inheritdoc/>
        public bool DoTransmute(ResourceRequest request, double shortfall, double requiredByActivities, ResourcesHolder holder, bool queryOnly)
        {
            double needed = 0;
            switch (TransmuteStyle)
            {
                case TransmuteStyle.Direct:
                    needed = shortfall / shortfallPacketSize * AmountPerPacket;
                    break;
                case TransmuteStyle.UsePricing:
                    needed = shortfall / shortfallPacketSize * shortfallPricing.CurrentPrice;
                    break;
                default:
                    break;
            }

            // walk through herd based on filters and take those needed to achieve exchange

            double available = 0;
            foreach (var group in groupings)
            {
                foreach (var ind in group.Filter((ResourceGroup as RuminantHerd).Herd.Where(a => !a.IsReadyForSale)))
                {
                    switch (TransmuteStyle)
                    {
                        case TransmuteStyle.Direct:
                            switch (DirectExchangeStyle)
                            {
                                case PricingStyleType.perHead:
                                    available += 1;
                                    break;
                                case PricingStyleType.perKg:
                                    available += ind.Weight.Live;
                                    break;
                                case PricingStyleType.perAE:
                                    available += ind.Weight.AdultEquivalent;
                                    break;
                                default:
                                    break;
                            }
                            break;
                        case TransmuteStyle.UsePricing:
                            available += ind.Parameters.Details.GetPriceGroupOfIndividual(ind, PurchaseOrSalePricingStyleType.Sale)?.CurrentPrice ?? 0;
                            break;
                        default:
                            break;
                    }

                    if (!queryOnly)
                    {
                        // remove individual from herd immediately
                        (ResourceGroup as RuminantHerd).Herd.Remove(ind);
                    }

                    if (MathUtilities.IsGreaterThanOrEqual(available, needed))
                    {
                        if (queryOnly)
                        {
                            return true;
                        }

                        break;
                    }
                }
            }

            if (!queryOnly)
            {
                if (TransmuteStyle == TransmuteStyle.UsePricing && financeType != null)
                {
                    // finance transaction from sale of animals
                    financeType.AddToResource(available, request.ActivityModel, TransmuteResourceTypeName, request.Category);

                    // finance transaction from purchase of shortfall
                    ResourceRequest financeRequest = new()
                    {
                        Resource = financeType,
                        Required = shortfall / shortfallPacketSize * shortfallPricing.CurrentPrice,
                        RelatesToResource = request.ResourceTypeName,
                        ResourceType = typeof(Finance),
                        ActivityModel = request.ActivityModel,
                        Category = request.Category,
                    };
                    financeType.RemoveFromResource(financeRequest);
                }
            }
            return true;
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

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            // get herd for transmuting
            ResourceGroup = resources.FindResourceGroup<RuminantHerd>();
            TransmuteResourceTypeName = ResourceGroup.Name;
            shortfallPacketSize = (Parent as Transmutation).TransmutationPacketSize;
            shortfallWholePackets = (Parent as Transmutation).UseWholePackets;
            groupings = Structure.FindChildren<RuminantGroup>(relativeTo: ResourceGroup);

            var shortfallResourceType = Structure.FindParent<IResourceType>(relativeTo: this, recurse: true);
            if (shortfallResourceType != null && TransmuteStyle == TransmuteStyle.UsePricing)
            {
                shortfallPricing = shortfallResourceType.Price(PurchaseOrSalePricingStyleType.Purchase);
                if (FinanceTypeForTransactionsName != "No transactions")
                {
                    // link to first bank account
                    financeType = resources.FindResourceType<Finance, FinanceType>(this, FinanceTypeForTransactionsName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.ReportWarning);
                }
            }
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ResourceGroup is null)
            {
                IResourceType parentResource = Structure.FindParent<CLEMResourceTypeBase>(recurse: true) as IResourceType;
                yield return new ValidationResult($"No [r=Ruminant] resource was found for a herd-based transmute [r={Name}] for [r={parentResource.Name}]", ["Ruminant herd resource"]);
            }
        }
        #endregion
    }
}


