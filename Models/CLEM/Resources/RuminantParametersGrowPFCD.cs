using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowPF for a ruminant Type (CD - Death parameters).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant mortality (CD) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCD.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCD : CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the basal mortality rate.
        /// </summary>
        /// <reference>SCA CD1, Table 11.</reference>
        [Category("Farm:Summary", "Survival")]
        [Description("Basal mortality rate")]
        [Required, GreaterThanValue(0)]
        [Units("number/day")]
        public double BasalMortalityRate_CD1 { get; set; } = 5.53e-5;

        /// <summary>
        /// Gets or sets the effect body condition on mortality coefficient # 1.
        /// </summary>
        /// <reference>SCA CD2, Table 11.</reference>
        [Category("Farm:Summary", "Survival")]
        [Description("Effect body condition on mortality coefficient #1")]
        [Required, GreaterThanValue(0)]
        public double EffectBCOnMortality1_CD2 { get; set; } = 0.3;

        /// <summary>
        /// Gets or sets the effect body condition on mortality coefficient # 2.
        /// </summary>
        /// <reference>SCA CD3, Table 11.</reference>
        [Category("Farm:Summary", "Survival")]
        [Description("Effect body condition on mortality coefficient #2")]
        [Required, GreaterThanValue(0)]
        public double EffectBCOnMortality2_CD3 { get; set; } = 0.6;

        ///// <summary>
        ///// Lower bound for pregnancy toximia 
        ///// </summary>
        //[Category("Farm", "Survival")]
        //[Description("Lower bound for pregnancy toximia")]
        //[Required, GreaterThanEqualValue(0)]
        //public double LowerBoundsPregnancyToximia_CD4 { get; set; } = 0.0;

        ///// <summary>
        ///// Upper bound for pregnancy toximia 
        ///// </summary>
        //[Category("Farm", "Survival")]
        //[Description("Upper bound for pregnancy toximia")]
        //[Required, GreaterThanEqualValue(0)]
        //public double UpperBoundsPregnancyToximia_CD5 { get; set; } = 0.0;

        ///// <summary>
        ///// Lower bound for pregnancy dystocia
        ///// </summary>
        //[Category("Farm", "Survival")]
        //[Description("Lower bound for pregnancy dystocia")]
        //[Required, GreaterThanEqualValue(0)]
        //public double LowerBoundsPregnancyDystocia_CD6 { get; set; } = 0.0;

        ///// <summary>
        ///// Upper bound for pregnancy dystocia 
        ///// </summary>
        //[Category("Farm", "Survival")]
        //[Description("Upper bound for pregnancy dystocia")]
        //[Required, GreaterThanEqualValue(0)]
        //public double UpperBoundsPregnancyDystocia_CD7 { get; set; } = 0.0;

        /// <summary>
        /// Gets or sets the critical lower bound of empty body fat (EBF) for survival .
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Critical lower bound of empty body fat (EBF) for survival")]
        [Required, GreaterThanValue(0), Proportion]
        [Units("proportion EBM")]
        public double CriticalFatToEBMForSurvival { get; set; } = 0.05;

        // ToDo: Add dystocia for cattle at some stage.

        // CD8-CD11 Chilling effect - not implemented

        // CD12 and CD13 are not implemented in CLEM

        /// <summary>
        /// Gets or sets the relative difference in weight of dying animals Used to select the ones in a cohort most
        /// likely to die.
        /// </summary>
        /// <reference>SCA CD12, Table 11.</reference>
        [Category("Farm:Summary", "Survival")]
        [Description("Relative difference in weight of dying animals")]
        [Required, GreaterThanValue(0)]
        public double RelativeDifferenceWeightDyingIndividuals_CD12 { get; set; } = 0.1;

        /// <summary>
        /// Gets or sets the upper limit for mortality in weaners .
        /// </summary>
        /// <reference>SCA CD13, Table 11.</reference>
        [Category("Farm:Summary", "Survival")]
        [Description("Upper limit for mortality in weaners")]
        [Required, GreaterThanValue(0)]
        public double UpperLimitForMortalityInWeaners_CD13 { get; set; } = 1e-4; //ToDo find suitable default.. This is about 2x base mortality for now. So 2x mort at weaning dropping to base by 1 year old.

        // CD14 age where individual considered weaner for mort.

        // CD15 upper age of reduction in mort for weaners. Set in code based on weaner rule (12 months).

        /// <summary>
        /// Creates a copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCD clonedParameters = new()
            {
                BasalMortalityRate_CD1 = BasalMortalityRate_CD1,
                EffectBCOnMortality1_CD2 = EffectBCOnMortality1_CD2,
                EffectBCOnMortality2_CD3 = EffectBCOnMortality2_CD3,
                //LowerBoundsPregnancyToximia_CD4 = LowerBoundsPregnancyToximia_CD4,
                //UpperBoundsPregnancyToximia_CD5 = UpperBoundsPregnancyToximia_CD5,
                //LowerBoundsPregnancyDystocia_CD6 = LowerBoundsPregnancyDystocia_CD6,
                //UpperBoundsPregnancyDystocia_CD7 = UpperBoundsPregnancyDystocia_CD7,
                RelativeDifferenceWeightDyingIndividuals_CD12 = RelativeDifferenceWeightDyingIndividuals_CD12,
                UpperLimitForMortalityInWeaners_CD13 = UpperLimitForMortalityInWeaners_CD13
            };
            return clonedParameters;
        }
    }
}
