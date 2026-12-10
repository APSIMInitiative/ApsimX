using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a component to specify previous concpetion for new females added to the herd.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.GridView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantTypeCohort))]
    [Description("Specify the conception status of a new female")]
    [HelpUri(@"Content/Features/Resources/SetPreviousConception.htm")]
    [Version(1, 0, 1, "")]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SetPreviousConception : CLEMModel, IValidatableObject
    {
        /// <summary>The resources holder component.</summary>
        [Link]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>The clock component.</summary>
        [Link]
        private readonly IClock clock = null;

        /// <summary>
        /// Gets or sets the number of days pregnant.
        /// </summary>
        [Description("Number of days pregnant")]
        [GreaterThanEqualValue(0)]
        public int NumberDaysPregnant { get; set; }

        /// <summary>
        /// Sets the conception details of a female provided.
        /// </summary>
        /// <param name="female">Female to consider.</param>
        public void SetConceptionDetails(RuminantFemale female)
        {
            // if female can breed
            // estimated age at maturity is determined from the min size at maturity and the age for this normalised weight.
            if (NumberDaysPregnant < female.Parameters.General.GestationLength.InDays && female.TimeSince(RuminantTimeSpanTypes.Birth,  clock.Today.AddDays(-NumberDaysPregnant)).TotalDays >= female.Parameters.Details.EstimatedAgeAtMaturityFemale)
            {
                int offspring = female.CalulateNumberOfOffspringThisPregnancy();
                if (offspring > 0)
                {
                    female.UpdateConceptionDetails(offspring, 1, -1 * NumberDaysPregnant, clock.Today);
                    // report conception status changed
                    female.Parameters.Details.OnConceptionStatusChanged(new Reporting.ConceptionStatusChangedEventArgs(Reporting.ConceptionStatus.Conceived, female, clock.Today.AddDays(-1 * NumberDaysPregnant)));
                }
            }
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            RuminantTypeCohort ruminantCohort = Parent as RuminantTypeCohort;
            if ((Parent as RuminantTypeCohort).Sex == Sex.Female)
            {
                // get the breed to check gestation
                RuminantType ruminantType = Structure.FindParent<RuminantType>(recurse: true);
                if (ruminantType is null)
                {
                    // find type from a specify ruminant component
                    var specifyRuminant = Structure.FindParent<SpecifyRuminant>(recurse: true);
                    if (specifyRuminant != null)
                        ruminantType = resources.FindResourceType<RuminantHerd, RuminantType>(this, specifyRuminant.RuminantTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

                    if (ruminantType != null)
                    {
                        if (NumberDaysPregnant < ruminantType.Parameters.General.GestationLength.InDays)
                        {
                            string[] memberNames = ["Ruminant cohort details"];
                            yield return new ValidationResult($"The number of days pregant [{NumberDaysPregnant}] for [r=SetPreviousConception] must be less than the gestation length of the breed [{ruminantType.Parameters.General.GestationLength.InDays}]", memberNames);
                        }
                        // get the individual to check female and suitable age for conception supplied.
                        if (ruminantCohort.Age - NumberDaysPregnant >= ruminantType.Parameters.Details.EstimatedAgeAtMaturityFemale)
                        {
                            string[] memberNames = ["Ruminant cohort details"];
                            yield return new ValidationResult($"The individual specified must be at least [{ruminantType.EstimatedAgeAtMaturityFemale}] days old at the time of conception [r=SetPreviousConception] based on estimated age at minimum size for maturity", memberNames);
                        }
                    }
                    else
                    {
                        string[] memberNames = ["Ruminant cohort details"];
                        yield return new ValidationResult($"Cannot locate a [r=RuminantType] in tree structure above [r=SetPreviousConception]", memberNames);
                    }
                }
            }
            else
            {
                string[] memberNames = ["ActivityHolder"];
                yield return new ValidationResult("Previous conception status can only be calculated for female ruminants", memberNames);
            }
        }
        #endregion
    }
}
