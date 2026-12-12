using Models.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Models.CLEM.Interfaces;
using System.ComponentModel.DataAnnotations;
using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using Newtonsoft.Json;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents performs the sale of other animals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manages the sale of specified other animals")]
    [HelpUri(@"Content/Features/Activities/OtherAnimals/OtherAnimalsActivitySell.htm")]
    public class OtherAnimalsActivitySell : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<OtherAnimalsGroup> filterGroups;
        /// <summary>Number to do.</summary>
        private int numberToDo = 0;
        /// <summary>Number sold.</summary>
        private int numberSold = 0;
        /// <summary>Total value.</summary>
        private double totalValue = 0;
        /// <summary>Cached value used for bank account.</summary>
        private FinanceType bankAccount = null;
        /// <summary>Cached value used for other animals.</summary>
        private OtherAnimals otherAnimals;

        /// <summary>
        /// Gets or sets the bank account to use.
        /// </summary>
        [Description("Bank account to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "No finance required", typeof(Finance) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of account to use required")]
        [System.ComponentModel.DefaultValueAttribute("No finance required")]
        public string BankAccountName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the sale flag to use.
        /// </summary>
        [Description("Sale reason to apply")]
        [GreaterThanValue(0, ErrorMessage = "A sale reason must be provided")]
        [HerdSaleReason("sale", ErrorMessage = "The herd change reason provided must relate to a sale")]
        public HerdChangeReason SaleFlagToUse { get; set; } = HerdChangeReason.MarkedSale;

        /// <summary>
        /// Gets or sets the name of the animal type.
        /// </summary>
        [JsonIgnore]
        public string PredictedAnimalType { get; set; } = "";

        /// <summary>
        /// Gets or sets the list of cohorts remaining to be sold in the current time step.
        /// </summary>
        [JsonIgnore]
        public List<OtherAnimalsTypeCohort> CohortsToBeSold { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="OtherAnimalsActivitySell"/> class with the specified parameters.
        /// </summary>
        public OtherAnimalsActivitySell()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            filterGroups = GetCompanionModelsByIdentifier<OtherAnimalsGroup>(true, false);

            // check if finance is available and warn if not supplying bank account.
            if (Resources.ResourceItemsExist<Finance>())
            {
                if (BankAccountName == "")
                {
                    Summary.WriteMessage(this, $"No bank account has been specified in [a={this.Name}] while Finances are available in the simulation. No financial transactions will be recorded for the purchase and sale of animals.", MessageType.Warning);
                }
            }
            if (BankAccountName != "")
            {
                bankAccount = Resources.FindResourceType<Finance, FinanceType>(this, BankAccountName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.ReportErrorAndStop);
            }

            otherAnimals = Resources.FindResourceGroup<OtherAnimals>();
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "OtherAnimalsGroup" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [
                                            "Number to sell",
                                            "Value of sales"
                                        ],
                                        measures: [
                                            "fixed",
                                            "per head",
                                            "total"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMAnimalSell</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalSell")]
        private void OnCLEMAnimalBuyPerformActivity(object sender, EventArgs e)
        {
            if (TimingOK)
            {
                ManageActivityResourcesAndTasks();
            }
        }

        /// <inheritdoc/>
        public override void PrepareForTimestep()
        {
            CohortsToBeSold = [.. otherAnimals.GetCohorts(filterGroups, true)];
            // number to sell
            numberToDo = CohortsToBeSold.Sum(a => a.AdjustedNumber);
            numberSold = 0;
            // value of sale
            totalValue = CohortsToBeSold.Sum(a => a.AdjustedNumber * a.AnimalType.GetPriceGroupOfCohort(a, PurchaseOrSalePricingStyleType.Sale)?.Value??0);
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            Status = ActivityStatus.NotNeeded;
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.type switch
                {
                    "OtherAnimalsGroup" => numberToDo,
                    "LabourRequirement" or "ActivityFee" => valueToSupply.Key.identifier switch
                    {
                        "Number to sell" => valueToSupply.Key.unit switch
                        {
                            "fixed" => 1,
                            "per head" => numberToDo,
                            _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                        },
                        "Value of sales" => valueToSupply.Key.unit switch
                        {
                            "fixed" => 1,
                            "total" => (double?)totalValue,
                            _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                        },
                        _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                    },
                    _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                };
            }
            return null;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                // get greatest shortfall by proportion
                var sellShort = shortfalls.OrderBy(a => a.Provided / a.Required).FirstOrDefault();

                foreach (var cohort in CohortsToBeSold.Where(a => a.AdjustedNumber > 0 & a.Number > 0))
                {
                    int reduce = Convert.ToInt32((cohort.Number - cohort.AdjustedNumber) * sellShort.Provided / sellShort.Required);
                    cohort.AdjustedNumber -= reduce;
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            Status = ActivityStatus.NotNeeded;

            double finalSaleAmount = 0;
            // walk through each OtherAnimalsGroup and sell the required number using the NumberAdjusted property
            foreach (var cohort in CohortsToBeSold.Where(a => a.AdjustedNumber > 0))
            {
                OtherAnimalsTypeCohort newCohort = new ()
                {
                    AgeDetails = new int[] { 0, 0, cohort.AgeDetails.InDays },
                    Weight = cohort.Weight,
                    Number = cohort.AdjustedNumber,
                    AdjustedNumber = cohort.AdjustedNumber,
                    Sex = cohort.Sex,
                    SaleFlag = SaleFlagToUse,
                    AnimalType = cohort.AnimalType,
                    AnimalTypeName = cohort.AnimalTypeName
                };
                numberSold += newCohort.AdjustedNumber;
                finalSaleAmount += newCohort.AdjustedNumber * cohort.CurrentPriceGroups.Sell.Value;
                cohort.AnimalType.Remove(newCohort, this, SaleFlagToUse.ToString());
            }

            if (numberSold == 0)
            {
                return;
            }

            bankAccount?.AddToResource(finalSaleAmount, this, PredictedAnimalType, TransactionCategory);
            SetStatusSuccessOrPartial(numberSold < numberToDo);
        }
    }
}
