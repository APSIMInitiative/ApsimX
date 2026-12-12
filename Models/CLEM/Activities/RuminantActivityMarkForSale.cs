using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents performs marking of ruminants for sale.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Mark the specified individuals for sale with specified sale reason")]
    [Version(1, 1, 0, "Implements event based activity control")]
    [Version(1, 0, 2, "Allows specification of sale reason for reporting")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantMarkForSale.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantActivityMarkForSale: CLEMRuminantActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Number to do.</summary>
        private int numberToDo;
        
        /// <summary>Number to skip.</summary>
        private int numberToSkip;
        
        /// <summary>Cached collection of unique individuals.</summary>
        private IEnumerable<Ruminant> uniqueIndividuals;
        
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<RuminantGroup> filterGroups;

        /// <summary>
        /// Gets or sets a value specifying the value indicating the sale reason.
        /// </summary>
        [Description("Sale reason to apply")]
        [System.ComponentModel.DefaultValueAttribute("MarkedSale")]
        [GreaterThanValue(0, ErrorMessage = "A sale reason must be provided")]
        [HerdSaleReason("sale", ErrorMessage = "The herd change reason provided must relate to a sale")]
        public HerdChangeReason SaleFlagToUse { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether a value to indicate whether any current sale flag should be overwritten.
        /// </summary>
        [Description("Overwrite existing sale flag")]
        [System.ComponentModel.DefaultValueAttribute(false)]
        public bool OverwriteFlag { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityMarkForSale"/> class with the specified parameters.
        /// </summary>
        public RuminantActivityMarkForSale()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            this.InitialiseHerd(false, true);
            filterGroups = GetCompanionModelsByIdentifier<RuminantGroup>( true, false);
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "RuminantGroup" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per head"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <inheritdoc/>
        [EventSubscribe("CLEMAnimalMark")]
        protected override void OnGetResourcesPerformActivity(object sender, EventArgs e)
        {
            ManageActivityResourcesAndTasks();
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            numberToDo = 0;
            numberToSkip = 0;
            IEnumerable<Ruminant> herd = GetIndividuals<Ruminant>(GetRuminantHerdSelectionStyle.AllOnFarm).Where(a => OverwriteFlag || a.SaleFlag == HerdChangeReason.None);
            uniqueIndividuals = GetUniqueIndividuals<Ruminant>(filterGroups, herd, Structure);
            numberToDo = uniqueIndividuals?.Count() ?? 0;

            foreach (var valueToSupply in valuesForCompanionModels)
            {
                int number = numberToDo;
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per head" => number,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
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
                var tagsShort = shortfalls.FirstOrDefault();
                if (tagsShort != null)
                {
                    numberToSkip = Convert.ToInt32(numberToDo * (1 - tagsShort.Available / tagsShort.Required));
                    if (numberToSkip == numberToDo)
                    {
                        Status = ActivityStatus.Warning;
                        AddStatusMessage("Resource shortfall prevented any action");
                    }
                }
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (numberToDo - numberToSkip > 0)
            {
                int number = 0;
                foreach (Ruminant ruminant in uniqueIndividuals.SkipLast(numberToSkip).ToList())
                {
                    ruminant.SaleFlag = SaleFlagToUse;
                    number++;
                }
                SetStatusSuccessOrPartial(number != numberToDo);
            }
        }
    }
}


