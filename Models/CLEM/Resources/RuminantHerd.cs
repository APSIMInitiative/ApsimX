using Models.CLEM.Extras;
using Docker.DotNet.Models;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="RuminantType"/> (i.e. herd) instances available on the
    /// farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all rumiant types (herds or breeds) in the simulation")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantHerd.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantHerd : ResourceBaseWithTransactions
    {
        /// <summary>The id value.</summary>
        private int id = 1;

        /// <summary>Access to the herd grouped by transaction style for reporting.</summary>
        private IEnumerable<RuminantReportTypeDetails> groupedHerdForReporting;

        /// <summary>
        /// Gets or sets a value specifying the transaction grouping style.
        /// </summary>
        [Description("Herd transactions grouping style")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Herd transactions grouping style required")]
        public RuminantTransactionsGroupingStyle TransactionStyle { get; set; }

        /// <summary>
        /// Current list of all ruminant individuals on the farm.
        /// </summary>
        [JsonIgnore]
        public List<Ruminant> Herd;

        /// <summary>
        /// A list of requested individual ruminant purchases.
        /// </summary>
        [JsonIgnore]
        public List<Ruminant> PurchaseIndividuals;

        /// <summary>
        /// Gets or sets the last individual to be added or removed (for reporting).
        /// </summary>
        [JsonIgnore]
        public Ruminant LastIndividualChanged { get; set; }

        /// <summary>
        /// Gets or sets the details of an individual for reporting.
        /// </summary>
        [JsonIgnore]
        public RuminantReportItemEventArgs ReportIndividual { get; set; }

        /// <summary>
        /// Gets the get the next unique individual id number.
        /// </summary>
        public int NextUniqueID { get { return id++; } }

        /// <summary>
        /// Gets or sets the ruminant grow activity used in the simulation.
        /// </summary>
        [JsonIgnore]
        public IRuminantActivityGrow RuminantGrowActivity { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnInitialise(object sender, EventArgs e)
        {
            // performed on CLEMInitialise before InitialiseResources as we need this setup ready for other early initialisation and the creation of individuals in the herd.
            id = 1;
            Herd = [];
            PurchaseIndividuals = [];
            RuminantGrowActivity = Structure.FindAll<IRuminantActivityGrow>().Where(a => (a as CLEMActivityBase).ActivityEnabled).FirstOrDefault();

            foreach (RuminantType rType in Structure.FindChildren<RuminantType>())
                rType.Parameters.Initialise(rType);

            // check for big erros and stop after initialisation
            if (RuminantGrowActivity is null)
            {
                // check that a grow activity is present for the herd if ruminant types are present.
                string warn = $"[r={Name}] requires at least one [a=RuminantActivityGrow_____] to manage growth and aging of individuals.";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
            }
            if (Structure.FindAll<IRuminantActivityGrow>().Where(a => (a as CLEMModel).Enabled).Count() > 1)
            {
                string warn = $"Only one [a=RuminantActivityGrow_____] activity is permitted in the simulation";
                string warnfull = $"{warn}{Environment.NewLine}CLEM does not support using different growth models in a simulation even if filtered by herds or breeds. Ensure a single growth component is enabled (ActivityEnabled property or Disable in UI tree)";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error, warnfull);
            }

            if (!Structure.FindAll<RuminantActivityDeath>().Any())
            {
                // check that a death activity is present for the herd if ruminant types are present.
                string warn = $"[r={Name}] requires at least one [a=RuminantActivityDeath] to manage death and remove individuals that died.{Environment.NewLine}No individuals will be removed from this simulation even if they have beed identified to have died.";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
            }
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivities(object sender, EventArgs e)
        {
            // group herd ready for reporting
            string warnMessage = $"Some ruminants did not have a [PriceGroup] of style [Purchase] for reporting value in a [Herd Summary].{System.Environment.NewLine}The values reported will not include these individuals. Ensure all individuals have a purchase price in order to provide ruminant value in summary reports.";
            groupedHerdForReporting = SummarizeIndividualsByGroups(Herd, PurchaseOrSalePricingStyleType.Purchase, warnMessage);
        }

        /// <summary>An event handler responding to <c>EndOfSimulation</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("EndOfSimulation")]
        private void OnEndOfSimulation(object sender, EventArgs e)
        {
            // report all females of breeding age at end of simulation
            RuminantReportItemEventArgs args = new()
            {
                Category = "breeding stats"
            };

            foreach (RuminantFemale female in Herd.OfType<RuminantFemale>().Where(a => a.IsMature))
            {
                args.RumObj = female;
                OnFinalFemaleOccurred(args);
            }
        }

        /// <summary>
        /// Adds an individual/cohort to the herd.
        /// </summary>
        /// <param name="ind">Individual Ruminant to add.</param>
        /// <param name="model">Model adding individual.</param>
        public void AddRuminant(Ruminant ind, IModel model)
        {
            if (ind.ID == 0)
                ind.ID = NextUniqueID;

            Herd.Add(ind);
            LastIndividualChanged = ind;

            // check mandatory attributes
            ind.Parameters.Details.CheckMandatoryAttributes(ind, model);

            LastTransaction.TransactionType = TransactionType.Gain;
            LastTransaction.Amount = 1;
            LastTransaction.Activity = model as CLEMModel;
            LastTransaction.RelatesToResource = null;
            LastTransaction.Category = ind.SaleFlag.ToString();
            LastTransaction.ResourceType = ind.Parameters.Details;
            LastTransaction.ExtraInformation = ind;

            OnTransactionOccurred(null);

            // remove change flag
            ind.SaleFlag = HerdChangeReason.None;
        }

        /// <summary>
        /// Removes a list of Ruminants from the herd.
        /// </summary>
        /// <param name="list">List of Ruminants to remove.</param>
        /// <param name="model">Model removing individuals.</param>
        public void RemoveRuminant(IEnumerable<Ruminant> list, IModel model)
        {
            foreach (var ind in list.ToList())
                // report removal
                RemoveRuminant(ind, model);
        }

        /// <summary>
        /// Removes an individual/cohort from the herd.
        /// </summary>
        /// <param name="ind">Individual Ruminant to remove.</param>
        /// <param name="model">Model removing individual.</param>
        public void RemoveRuminant(Ruminant ind, IModel model)
        {
            // Remove mother ID from any suckling offspring
            if (ind is RuminantFemale female)
            {
                while (female.NumberOfSucklings > 0)
                {
                    female.SucklingOffspringList.FirstOrDefault().MotherLost();
                }
            }

            // if sold and unweaned set mothers weaning count + 1 as effectively weaned in process
            // if died just remove from sucklings
            if (!ind.IsWeaned && ind.Mother != null)
            {
                ind.Mother.SucklingOffspringList.Remove(ind);
                if (!ind.Died)
                {
                    ind.Mother.NumberOfWeaned++;
                }
            }

            Herd.Remove(ind);
            LastIndividualChanged = ind;

            LastTransaction.TransactionType = TransactionType.Loss;
            LastTransaction.Amount = 1;
            LastTransaction.Activity = model as CLEMModel;
            LastTransaction.RelatesToResource = null;
            LastTransaction.Category = ind.SaleFlag.ToString();
            LastTransaction.ResourceType = ind.Parameters.Details;
            LastTransaction.ExtraInformation = ind;

            OnTransactionOccurred(null);

            // report female breeding stats if needed
            if (ind.Sex == Sex.Female && ind.IsMature)
            {
                RuminantReportItemEventArgs args = new()
                {
                    RumObj = ind,
                    Category = "breeding stats"
                };
                OnFinalFemaleOccurred(args);
            }

            // remove change flag
            ind.SaleFlag = HerdChangeReason.None;
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Completed")]
        private new void OnSimulationCompleted(object sender, EventArgs e)
        {
            Herd?.Clear();
            Herd = null;
            PurchaseIndividuals?.Clear();
            PurchaseIndividuals = null;
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
        {
            // update age in days counter for individuals
            foreach (Ruminant ind in Herd)
            {
                ind.UpdateAgeInDays(ind.Parameters.Details.CurrentTimeStep.TimeStepStart);
            }

            // clear purchased individuals at start of time step as there is no carryover
            // this is not the responsibility of any activity as we cannot be assured of what activities will be run.
            PurchaseIndividuals?.Clear();
        }

        /// <summary>An event handler responding to <c>CLEMHerdSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMHerdSummary")]
        private void OnCLEMHerdSummary(object sender, EventArgs e)
        {
            // group herd ready for reporting
            // performed at herd summary to avoid end of step aging purchases etc
            string warnMessage = $"Some ruminants did not have a [PriceGroup] of style [Purchase] for reporting value in a [Herd Summary].{System.Environment.NewLine}The values reported will not include these individuals. Ensure all individuals have a purchase price in order to provide ruminant value in summary reports.";
            groupedHerdForReporting = SummarizeIndividualsByGroups(Herd, PurchaseOrSalePricingStyleType.Purchase, warnMessage);
        }

        /// <summary>
        /// Provides the specific report group with details to report from the grouped herd.
        /// </summary>
        /// <param name="ruminantTypeName">Name of ruminant type.</param>
        /// <param name="groupName">Name of group category.</param>
        /// <returns>The group details.</returns>
        public RuminantReportGroupDetails GetRuminantReportGroup(string ruminantTypeName, string groupName)
        {
            if (groupedHerdForReporting.Any())
            {
                var rumGroup = groupedHerdForReporting.FirstOrDefault(a => a.RuminantTypeName == ruminantTypeName);
                if (rumGroup != null)
                {
                    if (groupName == "") // blank requests the totals across all groups if present.
                    {
                        return new RuminantReportGroupDetails
                        {
                            GroupName = "All",
                            TotalAdultEquivalent = rumGroup.RuminantTypeGroup.Sum(a => a.TotalAdultEquivalent),
                            TotalPrice = rumGroup.RuminantTypeGroup.Sum(a => a.TotalPrice),
                            TotalWeight = rumGroup.RuminantTypeGroup.Sum(a => a.TotalWeight),
                            Count = rumGroup.RuminantTypeGroup.Sum(a => a.Count)
                        };
                    }
                    else
                    {
                        var catGroup = rumGroup.RuminantTypeGroup.FirstOrDefault(a => a.GroupName == groupName);
                        if (catGroup != null)
                            return catGroup;
                    }
                }
            }
            return new RuminantReportGroupDetails() { Count = 0, TotalAdultEquivalent = 0, TotalWeight = 0, TotalPrice = 0, GroupName = groupName };
        }

        /// <summary>
        /// Generates the store for tracking individuals in groups for reporting.
        /// </summary>
        /// <param name="ruminantType">The ruminantType.</param>
        /// <returns>A list of group categories.</returns>
        public IEnumerable<string> GetReportingGroups(RuminantType ruminantType)
        {
            List<string> catNames = [];
            switch (TransactionStyle)
            {
                case RuminantTransactionsGroupingStyle.Combined:
                    catNames.Add("All");
                    break;
                case RuminantTransactionsGroupingStyle.ByPriceGroup:
                    var animalPricing = Structure.FindChildren<AnimalPricing>(relativeTo: ruminantType).FirstOrDefault();
                    if (animalPricing != null)
                        catNames.AddRange(Structure.FindChildren<AnimalPriceGroup>(relativeTo: animalPricing).Select(a => a.Name));
                    break;
                case RuminantTransactionsGroupingStyle.ByClass:
                    catNames.AddRange(Enum.GetNames<RuminantClass>());
                    break;
                case RuminantTransactionsGroupingStyle.BySexAndClass:
                    var classes = Enum.GetNames<RuminantClass>();
                    foreach (var item in classes)
                    {
                        catNames.Add($"Female_{item}");
                        catNames.Add($"Male_{item}");
                    }
                    break;
                default:
                    throw new ApsimXException(this, $"The Transaction style [{TransactionStyle}] is not currently available for summarising individuals by groups");
            }
            return catNames;
        }

        /// <summary>
        /// Provides group and summarises individuals by transaction style for reporting.
        /// </summary>
        /// <param name="individuals">Individuals to summarize.</param>
        /// <param name="priceStyle">A value specifying the price style to use.</param>
        /// <param name="warningMessage">
        /// A custom warning message used if prices cannot be found otherwise the standard message will be reported for
        /// each unique missing price.
        /// </param>
        /// <returns>A grouped summary of individuals.</returns>
        public IEnumerable<RuminantReportTypeDetails> SummarizeIndividualsByGroups(IEnumerable<Ruminant> individuals, PurchaseOrSalePricingStyleType priceStyle, string warningMessage = "")
        {
            bool multi = individuals.Select(a => a.Parameters.Details.Name).Distinct().Count() > 1;
            var groupedInd = from ind in individuals
                             group ind by ind.Parameters.Details.Name into breedGroup
                             select new RuminantReportTypeDetails()
                             {
                                 RuminantTypeName = breedGroup.Key,
                                 RuminantTypeNameToDisplay = (multi ? breedGroup.Key : ""),
                                 RuminantTypeGroup = from gind in breedGroup
                                                     group gind by gind.GetTransactionCategory(TransactionStyle, priceStyle) into catind
                                                     select new RuminantReportGroupDetails()
                                                     {
                                                         GroupName = catind.Key,
                                                         Count = catind.Count(),
                                                         TotalAdultEquivalent = catind.Sum(a => a.Weight.AdultEquivalent),
                                                         TotalWeight = catind.Sum(a => a.Weight.Live),
                                                         TotalPrice = catind.Sum(a => a.Parameters.Details.GetPriceGroupOfIndividual(a, priceStyle, warningMessage)?.CalculateValue(a))
                                                     }
                             };
            return groupedInd;
        }

        /// <inheritdoc/>
        public void OnWeanOccurred(EventArgs e)
        {
            ReportIndividual = e as RuminantReportItemEventArgs;
            WeanOccurred?.Invoke(this, e);
        }

        /// <inheritdoc/>
        public event EventHandler WeanOccurred;

        /// <summary>Provides the <c>Resource_WeanOccurred</c> operation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        private void Resource_WeanOccurred(object sender, EventArgs e)
        {
            OnWeanOccurred(e);
        }

        /// <summary>
        /// Provides override base event.
        /// </summary>
        /// <param name="e">The e.</param>
        public void OnFinalFemaleOccurred(EventArgs e)
        {
            ReportIndividual = e as RuminantReportItemEventArgs;
            FinalFemaleOccurred?.Invoke(this, e);
        }

        /// <summary>
        /// Override base event.
        /// </summary>
        public event EventHandler FinalFemaleOccurred;

        /// <summary>Provides the <c>Resource_FinalFemaleOccurred</c> operation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        private void Resource_FinalFemaleOccurred(object sender, EventArgs e)
        {
            OnFinalFemaleOccurred(e);
        }
    }

    /// <summary>
    /// Represents a list of the ruminant type groups found in herd.
    /// </summary>
    public class RuminantReportTypeDetails
    {
        /// <summary>
        /// Gets or sets the name of ruminant type.
        /// </summary>
        public string RuminantTypeName { get; set; }

        /// <summary>
        /// Gets or sets the name of ruminant type.
        /// </summary>
        public string RuminantTypeNameToDisplay { get; set; }

        /// <summary>
        /// Gets or sets a list of all the details for the type.
        /// </summary>
        public IEnumerable<RuminantReportGroupDetails> RuminantTypeGroup { get; set; }
    }

    /// <summary>
    /// Represents details of a ruminant reporting group.
    /// </summary>
    public class RuminantReportGroupDetails
    {
        /// <summary>
        /// Gets or sets the name of group.
        /// </summary>
        public string GroupName { get; set; }

        /// <summary>
        /// Gets or sets the number of individuals.
        /// </summary>
        public int? Count { get; set; }

        /// <summary>
        /// Gets or sets the sum of adult equivalents.
        /// </summary>
        public double? TotalAdultEquivalent { get; set; }

        /// <summary>
        /// Gets or sets the sum of weight.
        /// </summary>
        public double? TotalWeight { get; set; }

        /// <summary>
        /// Gets or sets the sum of price.
        /// </summary>
        public double? TotalPrice { get; set; }

        /// <summary>
        /// Gets the average adult equivalents.
        /// </summary>
        public double AverageAdultEquivalent { get { return (TotalAdultEquivalent ?? 0.0) / Convert.ToDouble(Count ?? 1); } }

        /// <summary>
        /// Gets the average weight.
        /// </summary>
        public double AverageWeight { get { return (TotalWeight ?? 0.0) / Convert.ToDouble(Count ?? 1); } }

        /// <summary>
        /// Gets the average price.
        /// </summary>
        public double AveragePrice { get { return (TotalPrice ?? 0.0) / Convert.ToDouble(Count ?? 1); } }

    }
}


