using APSIM.Numerics;
using DocumentFormat.OpenXml.Wordprocessing;
using Models.CLEM.Activities;
using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents applies mortality to ruminants using body condition and cutoffs based on a group of filters.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityDeath))]
    [Description("Manages the death of specified ruminants based on body condition.")]
    [HelpUri(@"Content/Features/Filters/Groups/RuminantDeathGroupCondition.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantDeathGroupCondition : RuminantDeathGroup, IRuminantDeathGroup
    {
        /// <summary>
        /// Gets or sets a value specifying the metric for calculating condition-based mortality.
        /// </summary>
        [Category("Farm", "Survival")]
        [Description("Condition metric to use")]
        [System.ComponentModel.DefaultValue(ConditionBasedCalculationStyle.RelativeCondition)]
        [Required]
        public ConditionBasedCalculationStyle ConditionMetric { get; set; }

        /// <summary>
        /// Gets or sets the cut-off for condition-based mortality.
        /// </summary>
        [Category("Farm", "Survival")]
        [Description("Cut-off for death")]
        [Required, GreaterThanValue(0)]
        public double CutOff { get; set; }

        /// <summary>
        /// Gets or sets the probability of dying when the cut-off condition is met.
        /// </summary>
        [Category("Farm", "Survival")]
        [Description("Probability of death when condition met.")]
        [System.ComponentModel.DefaultValue(1)]
        [Required, GreaterThanValue(0), Proportion]
        public double ProbabilityOfDying { get; set; }

        /// <inheritdoc/>
        public override List<Ruminant> DetermineDeaths(IEnumerable<Ruminant> individuals)
        {
            List<Ruminant> died = [];
            switch (ConditionMetric)
            {
                case ConditionBasedCalculationStyle.ProportionOfMaxWeightToSurvive:
                    died = [.. individuals.Where(a => a.Died == false && MathUtilities.IsLessThanOrEqual(a.Weight.ProportionOfHighWeight, CutOff) && MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), ProbabilityOfDying))];
                    break;
                case ConditionBasedCalculationStyle.RelativeCondition:
                    died = [.. individuals.Where(a => a.Died == false && MathUtilities.IsLessThanOrEqual(a.Weight.RelativeCondition, CutOff) && MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), ProbabilityOfDying))];
                    break;
                case ConditionBasedCalculationStyle.BodyConditionScore:
                    died = [.. individuals.Where(a => a.Died == false && MathUtilities.IsLessThanOrEqual(a.BodyConditionScore, CutOff) && MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), ProbabilityOfDying))];
                    break;
                case ConditionBasedCalculationStyle.EmptyBodyFatProportion:
                    died = [.. individuals.Where(a => a.Died == false && MathUtilities.IsLessThanOrEqual(a.Weight.EBF, CutOff) && MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), ProbabilityOfDying))];
                    break;
                default:
                    break;
            }

            foreach (Ruminant ind in died)
            {
                ind.Died = true;
                ind.SaleFlag = HerdChangeReason.DiedUnderweight;
            }
            return died;
        }
    }

}

