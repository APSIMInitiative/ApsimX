using Models.Core;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;
using Models.Core.Attributes;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Performs a stand alone labour task.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Arrange payment for a task based on the labour specified in the labour requirement")]
    [HelpUri(@"Content/Features/Activities/Labour/LabourTask.htm")]
    [Version(1, 0, 1, "")]
    public class LabourActivityTask : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        private double amountToSkip = 0;

        /// <inheritdoc/>
        /// <param name="type">Provides the type value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            amountToSkip = 0;

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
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
                // find shortfall by identifiers as these may have different influence on outcome
                var tagsShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "").FirstOrDefault();
                amountToSkip = (1 - tagsShort.Available / tagsShort.Required);
            }
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (ResourceRequestList.Count != 0)
            {
                SetStatusSuccessOrPartial(amountToSkip > 0);
            }
        }


    }
}
