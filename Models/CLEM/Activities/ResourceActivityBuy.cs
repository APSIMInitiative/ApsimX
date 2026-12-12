using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the purchase of resources.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Perform the purchase of a specified resource")]
    [HelpUri(@"Content/Features/Activities/All resources/BuyResource.htm")]
    [Version(1, 0, 2, "Automatically handles transactions with Marketplace if present")]
    [Version(1, 0, 1, "")]
    public class ResourceActivityBuy : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Current units to do value.</summary>
        private double unitsToDo;
        
        /// <summary>Current units to skip value.</summary>
        private double unitsToSkip;
        
        /// <summary>Cached value used for price.</summary>
        private ResourcePricing price;
        
        /// <summary>Cached value used for bank account.</summary>
        private FinanceType bankAccount;
        
        /// <summary>Cached value used for resource to buy.</summary>
        private IResourceType resourceToBuy;
        
        /// <summary>Cached value used for market request.</summary>
        private ResourceRequest marketRequest = null;

        /// <summary>
        /// Gets or sets the name of the account to use.
        /// </summary>
        [Description("Bank account to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "No finance required", typeof(Finance) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of account to use required")]
        public string AccountName { get; set; } = "No finance required";

        /// <summary>
        /// Gets or sets the name of the resource to buy.
        /// </summary>
        [Description("Resource to buy")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(AnimalFoodStore), typeof(HumanFoodStore), typeof(Equipment), typeof(GreenhouseGases), typeof(HumanFoodStore), typeof(OtherAnimals), typeof(ProductStore), typeof(WaterStore) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of resource type required")]
        public string ResourceTypeName { get; set; }

        /// <summary>
        /// Gets or sets the number of packets to purchase.
        /// </summary>
        [Description("Number of packets")]
        [Required, GreaterThanEqualValue(0)]
        public double Units { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            if (AccountName != "No finance required")
            {
                bankAccount = Resources.FindResourceType<Finance, FinanceType>(this, AccountName, OnMissingResourceActionTypes.ReportWarning, OnMissingResourceActionTypes.ReportErrorAndStop);
            }

            resourceToBuy = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ResourceTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

            if ((resourceToBuy as CLEMResourceTypeBase).MarketStoreExists)
            {
                if ((resourceToBuy as CLEMResourceTypeBase).EquivalentMarketStore.PricingExists(PurchaseOrSalePricingStyleType.Sale))
                {
                    price = (resourceToBuy as CLEMResourceTypeBase).EquivalentMarketStore.Price(PurchaseOrSalePricingStyleType.Sale);
                }
            }

            // no market price found... look in local resources and allow 0 price if not found
            price ??= resourceToBuy.Price(PurchaseOrSalePricingStyleType.Purchase);
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "LabourRequirement" or "ActivityFee" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per packet",
                                            "purchase value"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            unitsToSkip = 0;
            List<ResourceRequest> requests = [];

            // calculate units
            unitsToDo = Units;
            if (price != null && price.UseWholePackets)
            {
                unitsToDo = Math.Truncate(unitsToDo);
            }

            // if market then ensure then try and take request from market to determine shortfalls
            if (unitsToDo > 0)
            {
                if ((resourceToBuy as CLEMResourceTypeBase).MarketStoreExists)
                {
                    CLEMResourceTypeBase mkt = (resourceToBuy as CLEMResourceTypeBase).EquivalentMarketStore;
                    marketRequest = new ResourceRequest()
                    {
                        AllowTransmutation = true,
                        Required = unitsToDo * price.PacketSize * FarmMultiplier,
                        Resource = mkt as IResourceType,
                        ResourceType = mkt.Parent.GetType(),
                        ResourceTypeName = (mkt as IModel).Name,
                        Category = "Purchase " + (resourceToBuy as Model).Name,
                        ActivityModel = this
                    };
                    requests.Add(marketRequest);
                }
                // request funds
                if (bankAccount != null)
                {
                    requests.Add(new ResourceRequest()
                    {
                        Resource = bankAccount,
                        ResourceType = typeof(Finance),
                        ResourceTypeName = AccountName,
                        AllowTransmutation = true,
                        Required = unitsToDo * price.PricePerPacket,
                        Category = TransactionCategory,
                        AdditionalDetails = this,
                        RelatesToResource = ResourceTypeName,
                        ActivityModel = this
                    });
                }
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "purchase value" => unitsToDo * price.PacketSize,
                    "per packet" => unitsToDo,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }

            return requests;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            // check finance and labour reduction
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                var unitShort = shortfalls.FirstOrDefault();
                unitsToSkip = Convert.ToInt32(unitsToDo * (1 - unitShort.Available / unitShort.Required));
                if (unitShort.Available == 0)
                {
                    Status = ActivityStatus.Warning;
                    AddStatusMessage("Resource shortfall prevented any action");
                }

                marketRequest?.Required *= (1 - unitShort.Available / unitShort.Required);
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (unitsToDo - unitsToSkip > 0)
            {
                resourceToBuy.AddToResource((unitsToDo - unitsToSkip) * price.PacketSize, this, null, TransactionCategory);
                SetStatusSuccessOrPartial(unitsToSkip > 0);
            }
        }
    }
}


