using Models.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.CLEM.Groupings;
using System.ComponentModel.DataAnnotations;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>Perform death of individuals in the herd.</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Determines death of ruminants.")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantDeath.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantActivityDeath : CLEMRuminantActivityBase, IHandlesActivityCompanionModels, IValidatableObject
    {
        private IEnumerable<IRuminantDeathGroup> filterGroups;

        /// <summary>
        /// Gets or sets the list of current individuals considered for death.
        /// </summary>
        public List<Ruminant> CurrentIndividuals { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantActivityDeath"/> class.
        /// </summary>
        public RuminantActivityDeath()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <inheritdoc/>
        /// <param name="type">Provides the type value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "RuminantDeathGroup" or "RuminantDeathGroupCondition" or "RuminantDeathGroupRate" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: []
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            InitialiseHerd(true, true);
            filterGroups = Structure.FindChildren<IRuminantDeathGroup>();
        }

        /// <summary>An event handler responding to <c>CLEMAnimalDeath</c> for the processing and reporting of any deaths.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalDeath")]
        private void OnCLEMAnimalDeath(object sender, EventArgs e)
        {
            if (!TimingOK) return;
            Status = ActivityStatus.NotNeeded;

            CurrentIndividuals = [.. CurrentHerd()];
            List<Ruminant> died  = [.. CurrentIndividuals.Where(a => a.Died)];
            CurrentIndividuals.RemoveAll(a => a.Died);

            foreach (var group in filterGroups)
            {
                died.AddRange(group.DetermineDeaths((group as RuminantGroup).Filter(CurrentIndividuals)));
                CurrentIndividuals.RemoveAll(a => a.Died);
            }

            // remove individuals that died from the herd.
            if (died.Count > 0)
            {
                Status = ActivityStatus.Success;
                HerdResource.RemoveRuminant(died, this);
            }

            //todo: check if any individuals not checked
            // not easy to achieve as we need to remember which individuals have been assessed, probably with another list. 
        }

        #region validation
        /// <inheritdoc/>
        /// <param name="validationContext">Provides the validationContext value.</param>
        /// <returns>Provides the resulting value.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // if no filter groups error
            var filterGroups = Structure.FindChildren<IRuminantDeathGroup>();
            if(!filterGroups.Any())
            {
                yield return new ValidationResult($"At least one [RuminantDeathGroup] is required as a child of the [a=RuminantActivityDeath] component [{NameWithParent}]", ["Missing FilterGroup"]);
            }
        }
        #endregion

    }
}
