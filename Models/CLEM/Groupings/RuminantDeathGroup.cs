using APSIM.Numerics;
using Models.CLEM.Activities;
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

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents applies mortality to ruminants using the original IAT/NABSA approach based on a group of filters.
    /// </summary>
    /// <remarks>
    /// The base mortality rate is modified by adult body condition or the mother's body condition for sucklings.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityDeath))]
    [Description("Manages the death of specified ruminants based on their condition.")]
    [HelpUri(@"Content/Features/Filters/Groups/Ruminant/RuminantDeathGroup.htm")]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGrow), typeof(RuminantParametersGrowMortality)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType, ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantDeathGroup : RuminantGroup, IRuminantDeathGroup, IValidatableObject
    {
        /// <summary>The <see cref="CLEMEvents"/> component.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <inheritdoc/>
        public virtual List<Ruminant> DetermineDeaths(IEnumerable<Ruminant> individuals)
        {
            List<Ruminant> deaths = [];

            // order descending to ensure mothers' deaths are determined before juveniles.
            foreach (var ind in individuals)
            {
                double mortalityRate;
                if (!ind.IsWeaned)
                {
                    // ToDo: see if we can remove the breed parameter from grow below
                    if (ind.Mother == null)
                    {
                        // if no mother assigned
                        // removed the old additional check usiong critical cow weight (now deleted)
                        mortalityRate = ind.Parameters.GrowMortality.JuvenileMortalityMaximum;
                    }
                    else
                    {
                        // if mother's weight >= criticalCowWeight * SFR
                        mortalityRate = Math.Exp(-Math.Pow(ind.Parameters.GrowMortality.JuvenileMortalityCoefficient * (ind.Mother.Weight.RelativeCondition), ind.Parameters.GrowMortality.JuvenileMortalityExponent));
                    }

                    mortalityRate += ind.Parameters.Grow.MortalityBase;
                    mortalityRate = Math.Min(mortalityRate, ind.Parameters.GrowMortality.JuvenileMortalityMaximum);
                }
                else
                    mortalityRate = 1 - (1 - ind.Parameters.Grow.MortalityBase) * (1 - Math.Exp(Math.Pow(-(ind.Parameters.GrowMortality.MortalityCoefficient * (ind.Weight.RelativeCondition - ind.Parameters.GrowMortality.MortalityIntercept)), ind.Parameters.GrowMortality.MortalityExponent)));

                // convert mortality from annual (calculated) to time-step (applied).
                mortalityRate /= (DateTime.IsLeapYear(events.Clock.Today.Year) ? 366 : 365) / events.Interval;

                if (MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), mortalityRate))
                {
                    ind.Died = true;
                    ind.SaleFlag = HerdChangeReason.DiedMortality;
                    deaths.Add(ind);
                }
            }
            return deaths;
        }

        #region validation

        /// <summary>
        /// Validates the component.
        /// </summary>
        /// <param name="validationContext">The validation context.</param>
        /// <returns>The validation results for the current component.</returns>
        public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            if (Structure.Find<RuminantParametersGrow>() is null)
            {
                string[] memberNames = ["Missing Ruminant.Grow parameters"];
                results.Add(new ValidationResult($"[a=RuminantActivityDeath] requires parameters defined in [r=Ruminant.Parameters.RuminantParametersGrow].{Environment.NewLine}Ensure [r=Ruminant.Parameters.RuminantParametersGrow] is present and has the parameters for your breed provided..", memberNames));
            }
            return results;
        }
        #endregion
    }

}

