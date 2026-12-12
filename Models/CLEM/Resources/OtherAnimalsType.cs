using Models.CLEM.Extras;
using APSIM.Core;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents a non-ruminant animal on the farm.
    ///</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(OtherAnimals))]
    [Description("This resource represents an other animal type (e.g. chickens)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Other animals/OtherAnimalType.htm")]
    public class OtherAnimalsType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType, IHandlesActivityCompanionModels
    {
        /// <summary>Cached collection of price groups.</summary>
        private List<AnimalPriceGroup> priceGroups = [];
        /// <summary>Current next cohort index value.</summary>
        private int nextCohortIndex = 1;

        /// <summary>
        /// Gets or sets the relationship between age and weight.
        /// </summary>
        [XmlIgnore]
        public Relationship AgeWeightRelationship { get; set; } = null;

        /// <summary>
        /// Gets or sets the unit type.
        /// </summary>
        [Description("Units (nominal)")]
        public string Units { get; set; } = "Individuals";

        /// <summary>
        /// Gets or sets the age when individuals become adults for feeding and breeding rates.
        /// </summary>
        [Description("Age when adult")]
        [Units("years, months, days")]
        public AgeSpecifier AgeWhenAdult { get; set; } = new int[] { 12, 0 };

        /// <summary>
        /// Gets or sets the age when individuals die.
        /// </summary>
        [Description("Maximum age before death")]
        [Units("years, months, days")]
        public AgeSpecifier MaxAge { get; set; } = new int[] { 20, 0 };

        /// <summary>Current cohorts of this Other Animal Type.</summary>
        private List<OtherAnimalsTypeCohort> Cohorts;

        /// <summary>
        /// Current value of individuals in the herd.
        /// </summary>
        [JsonIgnore]
        public AnimalPricing PriceList;

        /// <summary>
        /// Provides determine if a price schedule has been provided for this breed.
        /// </summary>
        /// <returns>True if a price schedule is available for this breed, otherwise false.</returns>
        public bool PricingAvailable() { return (PriceList != null); }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            // locate age to weight relationship
            AgeWeightRelationship = Structure.FindChildren<Relationship>().FirstOrDefault(a => a.Identifier == "Age to weight");

            PriceList = Structure.FindChildren<AnimalPricing>().FirstOrDefault();
            // Components are not permanently modifed during simulation so no need for clone: PriceList = Apsim.Clone(this.FindAllChildren<AnimalPricing>().FirstOrDefault()) as AnimalPricing;
            priceGroups = [.. Structure.FindChildren<AnimalPriceGroup>().Cast<AnimalPriceGroup>()];

            Initialise();
        }

        /// <summary>
        /// Provides the selected cohorts filtered by multiple cohort groups.
        /// </summary>
        /// <param name="filtergroups">The filtergroups.</param>
        /// <param name="includeTakeFilters">The includeTakeFilters.</param>
        /// <returns>An enumerable list of selected cohorts.</returns>
        public IEnumerable<OtherAnimalsTypeCohort> GetCohorts(IEnumerable<OtherAnimalsGroup> filtergroups, bool includeTakeFilters)
        {
            if (filtergroups == null || filtergroups.Any() == false)
            {
                foreach (var cohort in Cohorts)
                    yield return cohort;
                yield break;
            }

            // clear considered flags
            bool multipleFilterGroups = filtergroups.Count() > 1;
            if (multipleFilterGroups)
                ClearCohortConsideredFlags();

            foreach (var filter in filtergroups)
            {
                var filteredCohorts = GetCohorts(filter, includeTakeFilters, multipleFilterGroups);
                foreach (var cohort in filteredCohorts)
                    yield return cohort;
            }
        }

        /// <summary>
        /// Provides the selected cohorts filtered by a single filter group.
        /// </summary>
        /// <param name="filter">An OtherAnimalsGroup to apply as filter.</param>
        /// <param name="includeTakeFilters">Switch to specifiy if TakeFilters are to be mannaged.</param>
        /// <param name="applyPreviouslyConsidered">Switch to specifiy if the considered state of cohort is used.</param>
        /// <returns>An enumerable list of available cohorts.</returns>
        public IEnumerable<OtherAnimalsTypeCohort> GetCohorts(OtherAnimalsGroup filter, bool includeTakeFilters, bool applyPreviouslyConsidered = false)
        {
            var filteredCohorts = filter.Filter(Cohorts.Where(a => a.Number > 0));

            if (includeTakeFilters && filteredCohorts.Any())
            {
                ApplyTakeFilters(filteredCohorts.Where(a => (!applyPreviouslyConsidered || (a.Considered == false))), filter, Structure);
            }

            foreach (var cohort in filteredCohorts)
            {
                if (cohort.Considered == false)
                {
                    cohort.Considered = true;
                    yield return cohort;
                }
            }
        }

        /// <summary>Provides support for the <c>ApplyTakeFilters</c> operation.</summary>
        /// <param name="filteredCohorts">The filteredCohorts.</param>
        /// <param name="filter">The filter.</param>
        /// <param name="structure">The structure.</param>
        private static void ApplyTakeFilters(IEnumerable<OtherAnimalsTypeCohort> filteredCohorts, OtherAnimalsGroup filter, IStructure structure)
        {
            if(!structure.FindChildren<TakeFromFiltered>(relativeTo: filter).Any())
            {
                return;
            }

            // adjust the numbers based on take and skip filters
            IEnumerable<TakeFromFiltered> takeFilters = structure.FindChildren<TakeFromFiltered>(relativeTo: filter);
            foreach (var takeFilter in takeFilters)
            {
                int totalNumber = filteredCohorts.Sum(a => a.AdjustedNumber);
                int numberToTake = 0;
                int numberToSkip = 0;

                switch (takeFilter.TakeStyle)
                {
                    case TakeFromFilterStyle.TakeProportion:
                        numberToTake = Convert.ToInt32(totalNumber * takeFilter.Value);
                        break;
                    case TakeFromFilterStyle.TakeIndividuals:
                        numberToTake = Convert.ToInt32(takeFilter.Value);
                        break;
                    case TakeFromFilterStyle.SkipProportion:
                        numberToSkip = Convert.ToInt32(totalNumber * takeFilter.Value);
                        numberToTake = totalNumber - numberToSkip;
                        break;
                    case TakeFromFilterStyle.SkipIndividuals:
                        numberToSkip = Convert.ToInt32(takeFilter.Value);
                        numberToTake = totalNumber - numberToSkip;
                        break;
                    default:
                        break;
                }

                if (numberToSkip == 0 & totalNumber - numberToTake > 0 & takeFilter.TakePositionStyle == TakeFromFilteredPositionStyle.End)
                {
                    numberToSkip = totalNumber - numberToTake;
                }

                // step through cohorts and adjust numbers based on skip and take using position start/end
                foreach (OtherAnimalsTypeCohort cohort in filteredCohorts)
                {
                    if (numberToSkip > 0)
                    {
                        int numberSkipped = Math.Min(numberToSkip, cohort.AdjustedNumber);
                        numberToSkip -= numberSkipped;
                        cohort.AdjustedNumber -= numberSkipped;
                    }
                    if (cohort.AdjustedNumber > 0 & numberToTake > 0)
                    {
                        int numberTaken = Math.Min(numberToTake, cohort.AdjustedNumber);
                        numberToTake -= numberTaken;
                        cohort.AdjustedNumber = numberTaken;
                    }
                }
            }
        }

        /// <summary>Provides the next unique cohort index.</summary>
        /// <returns>Cohort id.</returns>
        private int GetNextCohortIndex()
        {
            int index = nextCohortIndex;
            nextCohortIndex++;
            return index;
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("Completed")]
        private void OnSimulationCompleted(object sender, EventArgs e)
        {
            Cohorts?.Clear();
            Cohorts = null;
        }

        /// <summary>An event handler responding to <c>CLEMEndOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("CLEMEndOfTimeStep")]
        private void OnEndOfTimneStep(object sender, EventArgs e)
        {
            Cohorts.RemoveAll(cohort => cohort.Number == 0);
        }

        /// <summary>
        /// Provides initialise resource type.
        /// </summary>
        public void Initialise()
        {
            Cohorts = [];
            foreach (var child in this.Children)
            {
                if (child is OtherAnimalsTypeCohort cohort)
                {
                    cohort.SaleFlag = HerdChangeReason.InitialHerd;
                    cohort.AdjustedNumber = cohort.Number;
                    AddToResource(child, null, null, "Initial numbers");
                }
            }
        }

        /// <summary>Provides reset all AlreadyConsidered flags.</summary>
        private void ClearCohortConsideredFlags()
        {
            foreach (var cohort in Cohorts)
            {
                cohort.Considered = false;
            }
        }

        /// <summary>
        /// Gets the total value of the resource.
        /// </summary>
        public new double? Value
        {
            get
            {
                // ToDo: need to implement this using the price list
                return 0;
            }
        }

        /// <inheritdoc/>
        public LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "Relationship" => new LabelsForCompanionModels(
                                        identifiers: ["Age to weight"],
                                        measures: []
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>
        /// Provides get value of a specific individual.
        /// </summary>
        /// <param name="cohort">The cohort.</param>
        /// <param name="purchaseStyle">The purchaseStyle.</param>
        /// <param name="warningMessage">The warningMessage.</param>
        /// <returns>An animal price group with pricing.</returns>
        public AnimalPriceGroup GetPriceGroupOfCohort(OtherAnimalsTypeCohort cohort, PurchaseOrSalePricingStyleType purchaseStyle, string warningMessage = "")
        {
            if (PricingAvailable())
            {
                AnimalPriceGroup animalPrice = (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase) ? cohort.CurrentPriceGroups.Buy : cohort.CurrentPriceGroups.Sell;
                if (animalPrice == null || !animalPrice.Filter(cohort))
                {
                    // search through RuminantPriceGroups for first match with desired purchase or sale flag
                    foreach (AnimalPriceGroup priceGroup in priceGroups.Where(a => a.PurchaseOrSale == purchaseStyle || a.PurchaseOrSale == PurchaseOrSalePricingStyleType.Both))
                        if (priceGroup.Filter(cohort))
                        {
                            if (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase)
                            {
                                cohort.CurrentPriceGroups = (priceGroup, cohort.CurrentPriceGroups.Sell);
                                return priceGroup;
                            }
                            else
                            {
                                cohort.CurrentPriceGroups = (cohort.CurrentPriceGroups.Buy, priceGroup);
                                return priceGroup;
                            }
                        }

                    // no price match found.
                    string warningString = warningMessage;
                    if (warningString == "")
                        warningString = $"No [{purchaseStyle}] price entry was found for [r={cohort.Name}] meeting the required criteria [f=age: {cohort.AgeDetails.InDays} days] [f=sex: {cohort.Sex}] [f=weight: {cohort.Weight:##0}]";
                    Warnings.CheckAndWrite(warningString, Summary, this, MessageType.Warning);
                }
                return animalPrice;
            }
            return null;
        }

        #region Transactions

        /// <summary>
        /// Gets or sets the number of individuals in this resource type.
        /// </summary>
        [JsonIgnore]
        public double Amount { get; set; }

        /// <summary>
        /// Provides add individuals to type based on cohort.
        /// </summary>
        /// <param name="addIndividuals">OtherAnimalsTypeCohort Object to add. This object can be double or contain additional information (e.g. Nitrogen) of food being added.</param>
        /// <param name="activity">Name of activity adding resource.</param>
        /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
        /// <param name="category">The category of the transaction.</param>
        public new void AddToResource(object addIndividuals, CLEMModel activity, string relatesToResource, string category)
        {
            if (addIndividuals is OtherAnimalsTypeCohort cohortDetails && cohortDetails.Number > 0)
            {
                OtherAnimalsTypeCohort cohortToAdd = null;
                OtherAnimalsTypeCohort cohortexists = Cohorts.Where(a => a.AgeDetails.InDays == cohortDetails.AgeDetails.InDays && a.Sex == cohortDetails.Sex).FirstOrDefault();

                if (cohortexists == null)
                {
                    cohortToAdd = (cohortDetails).Clone() as OtherAnimalsTypeCohort;
                    cohortToAdd.Number = cohortToAdd.AdjustedNumber;
                    cohortToAdd.AnimalType = this;
                    cohortToAdd.AnimalTypeName = this.NameWithParent;
                    cohortToAdd.ID = GetNextCohortIndex();
                    Cohorts.Add(cohortToAdd);
                }
                else
                {
                    cohortexists.Number += cohortDetails.Number;
                }
                (Parent as OtherAnimals).LastCohortChanged = cohortexists ?? cohortToAdd;
                ReportTransaction(TransactionType.Gain, cohortToAdd.Number, activity, relatesToResource, category, this);
            }
        }

        /// <summary>
        /// Provides remove individuals from type based on cohort.
        /// </summary>
        /// <param name="removeIndividuals">OtherAnimalsTypeCohort Object to remove.</param>
        /// <param name="activity">Name of activity removing resource.</param>
        /// <param name="reason">The reason for the removal.</param>
        public void Remove(object removeIndividuals, CLEMModel activity, string reason)
        {
            if (removeIndividuals is OtherAnimalsTypeCohort cohortDetails && cohortDetails.Number > 0)
            {
                // tried to remove individuals that do not exist
                OtherAnimalsTypeCohort cohortexists = Cohorts.Where(a => a.AgeDetails.InDays == cohortDetails.AgeDetails.InDays && a.Sex == cohortDetails.Sex).FirstOrDefault() ?? 
                    throw new Exception($"Tried to remove individuals from [r={this.Name}] that do not exist [Sex: {cohortDetails.Sex}, Age: {cohortDetails.AgeDetails.InDays} days]");

                cohortexists.Number = Math.Max(0, cohortexists.Number - cohortDetails.AdjustedNumber);

                (Parent as OtherAnimals).LastCohortChanged = cohortexists;
                ReportTransaction(TransactionType.Loss, cohortDetails.AdjustedNumber, activity, "", reason, this);
            }
        }

        /// <summary>
        /// Provides set the amount in an account.
        /// </summary>
        /// <param name="newAmount">The new amount to set.</param>
        public new void Set(double newAmount)
        {
            throw new NotImplementedException();
        }

        #endregion

    }
}

