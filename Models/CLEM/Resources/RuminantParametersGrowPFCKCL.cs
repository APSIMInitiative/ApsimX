using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowPF for a ruminant Type (CK- efficiency) (CL - lactation).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant efficiency (CK) and lactation (CL) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCKCL.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCKCL : CLEMModel, ISubParameters, ICloneable
    {
        #region Efficiency of... CK#

        // CK1-CK3 hard coded for efficiency of milk energy used for maintenance.

        // CK4 not used

        /// <summary>
        /// Gets or sets the intercept for lactation efficiency (kl) for lactating animals.
        /// </summary>
        /// <reference>SCA CK5, Table 3.</reference>
        [Category("Breed", "Growth")]
        [Description("Energy lactation efficiency intercept")]
        [Required, GreaterThanValue(0), Proportion]
        public double ELactationEfficiencyIntercept_CK5 { get; set; } = 0.4;

        /// <summary>
        /// Gets or sets the slope for lactation efficiency (kl) for lactating animals.
        /// </summary>
        /// <reference>SCA CK6, Table 3.</reference>
        [Category("Breed", "Growth")]
        [Description("Energy lactation efficiency slope")]
        [Required, GreaterThanValue(0), Proportion]
        [Units("MJ/MD solid diet")]
        public double ELactationEfficiencyCoefficient_CK6 { get; set; } = 0.02;

        // CK7 - Not used

        // CK8 - CK16 hard coded

        #endregion

        #region Lactation CL#
        /// <summary>
        /// Gets or sets the expected peak yield lactation.
        /// </summary>
        [Category("Farm:Summary", "Lactation")]
        [Description("Expected peak yield from lactation")]
        [Required, GreaterThanEqualValue(0)]
        [Units("kg")]
        public double ExpectedPeakYield { get; set; } = 20.0;

        /// <summary>
        /// Gets or sets the peak yield scalar for if suckling based on n offspring [1,2,..].
        /// </summary>
        /// <reference>SCA CL0Y, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Peak lactation yield scalar if suckling based on n offspring [1,2,..]")]
        [Required, MinLength(1)]
        [Units("MJ/kg SRW^0.75")]
        public double[] PeakYieldScalar_CL0 { get; set; } = [0.375, 0.375];  // sheep 0.486, 0.778, 0.934

        /// <summary>
        /// Gets or sets the metabolisability of milk (ME to GE).
        /// </summary>
        /// <reference>SCA CL5, Table 7.</reference>
        [Category("Core", "Lactation")]
        [Description("Metabolisability of milk (ME to GE)")]
        [Required, GreaterThanValue(0)]
        [Units("proportion")]
        public double MetabolisabilityOfMilk_CL5 { get; set; } = 0.94;

        /// <summary>
        /// Gets or sets the energy content of milk (gross energy, i.e. what is leaving the dam).
        /// </summary>
        /// <reference>SCA CL6, Table 7.</reference>
        [Category("Farm:Summary", "Lactation")]
        [Description("Energy content of milk (gross, what leaves mother)")]
        [Required, GreaterThanValue(0)]
        [Units("MJ/kg fluid")]
        public double EnergyContentMilk_CL6 { get; set; } = 0.031; // sheep 0.047

        /// <summary>
        /// Gets or sets the lactation energy deficit term.
        /// </summary>
        /// <reference>SCA CL7, Table 7.</reference> 
        [Category("Core", "Lactation")]
        [Description("Lactation energy deficit term")]
        [Required, GreaterThanValue(0)]
        public double LactationEnergyDeficit_CL7 { get; set; } = 1.17;

        // CL8 - CL11 Not Used

        /// <summary>
        /// Gets or sets the intercept for suckling young milk consumption limit.
        /// </summary>
        /// <reference>SCA CL12, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk consumption limit intercept")]
        [Required, GreaterThanValue(0)]
        [Units("kg/kg^0.75")]
        public double MilkConsumptionLimit1_CL12 { get; set; } = 0.42; // sheep 0.3

        /// <summary>
        /// Gets or sets the slope on age #1 for suckling milk consumption limit.
        /// </summary>
        /// <reference>SCA CL13, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk consumption limit slope #1")]
        [Required, GreaterThanValue(0)]
        [Units("kg/kg^0.75")]
        public double MilkConsumptionLimit2_CL13 { get; set; } = 0.58; // sheep 0.41

        /// <summary>
        /// Gets or sets the slope on age #2 for suckling milk consumption limit.
        /// </summary>
        /// <reference>SCA CL14, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk consumption limit slope #2")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public double MilkConsumptionLimit3_CL14 { get; set; } = 0.036;  // sheep 0.071

        /// <summary>
        /// Gets or sets the average protein percent of milk.
        /// </summary>
        /// <reference>SCA CL15, Table 7.</reference>
        [Category("Farm:Summary", "Lactation")]
        [Description("Average protein percent of milk")]
        [Required, GreaterThanValue(0)]
        [Units("%")]
        public double ProteinPercentMilk_CL15 { get; set; } = 3.2; // sheep 4.5

        /// <summary>
        /// Gets or sets the potential lactation yield reduction coefficient #1.
        /// </summary>
        /// <reference>SCA CL16, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Potential lactation yield reduction coefficient #1")]
        [Required, GreaterThanValue(0)]
        public double AdjustmentOfPotentialYieldReduction_CL16 { get; set; } = 0.7;

        /// <summary>
        /// Gets or sets the potential lactation yield reduction coefficient #2.
        /// </summary>
        /// <reference>SCA CL17, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Potential lactation yield reduction coefficient #2")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldReduction_CL17 { get; set; } = 0.01;

        /// <summary>
        /// Gets or sets the potential lactation yield reduction coefficient #3.
        /// </summary>
        /// <reference>SCA CL18, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Potential lactation yield reduction coefficient #3")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldReduction2_CL18 { get; set; } = 0.1;

        /// <summary>
        /// Gets or sets the energy defecit adjustment intercept for lactation.
        /// </summary>
        /// <reference>SCA CL19, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit adjustment intercept for lactation")]
        [Required, GreaterThanValue(0)]
        public double PotentialLactationYieldParameter_CL19 { get; set; } = 1.6;

        /// <summary>
        /// Gets or sets the energy defecit slope on ME available.
        /// </summary>
        /// <reference>SCA CL20, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit slope on ME available")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldMEIEffect_CL20 { get; set; } = 4.0;

        /// <summary>
        /// Gets or sets the energy defecit slope on age and ME available.
        /// </summary>
        /// <reference>SCA CL21, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit slope on age and ME available")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldLactationEffect_CL21 { get; set; } = 0.004; // sheep 0.008

        /// <summary>
        /// Gets or sets the energy defecit slope on age.
        /// </summary>
        /// <reference>SCA CL22, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit slope on age")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldLactationEffect2_CL22 { get; set; } = 0.006;  // sheep 0.012

        /// <summary>
        /// Gets or sets the energy defecit slope on relative condition.
        /// </summary>
        /// <reference>SCA CL23, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit slope on relative condition")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldConditionEffect_CL23 { get; set; } = 3.0;

        /// <summary>
        /// Gets or sets the energy defecit slope on ME and relative condition.
        /// </summary>
        /// <reference>SCA CL24, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Energy defecit slope on ME and relative condition")]
        [Required, GreaterThanValue(0)]
        public double PotentialYieldConditionEffect2_CL24 { get; set; } = 0.6;

        #endregion

        /// <summary>
        /// Creates a copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCKCL clonedParameters = new()
            {
                ELactationEfficiencyIntercept_CK5 = ELactationEfficiencyIntercept_CK5,
                ELactationEfficiencyCoefficient_CK6 = ELactationEfficiencyCoefficient_CK6,
                PeakYieldScalar_CL0 = PeakYieldScalar_CL0.Clone() as double[],
                MetabolisabilityOfMilk_CL5 = MetabolisabilityOfMilk_CL5,
                EnergyContentMilk_CL6 = EnergyContentMilk_CL6,
                LactationEnergyDeficit_CL7 = LactationEnergyDeficit_CL7,
                MilkConsumptionLimit1_CL12 = MilkConsumptionLimit1_CL12,
                MilkConsumptionLimit2_CL13 = MilkConsumptionLimit2_CL13,
                MilkConsumptionLimit3_CL14 = MilkConsumptionLimit3_CL14,
                ProteinPercentMilk_CL15 = ProteinPercentMilk_CL15,
                AdjustmentOfPotentialYieldReduction_CL16 = AdjustmentOfPotentialYieldReduction_CL16,
                PotentialYieldReduction_CL17 = PotentialYieldReduction_CL17,
                PotentialYieldReduction2_CL18 = PotentialYieldReduction2_CL18,
                PotentialLactationYieldParameter_CL19 = PotentialLactationYieldParameter_CL19,
                PotentialYieldMEIEffect_CL20 = PotentialYieldMEIEffect_CL20,
                PotentialYieldLactationEffect_CL21 = PotentialYieldLactationEffect_CL21,
                PotentialYieldLactationEffect2_CL22 = PotentialYieldLactationEffect2_CL22,
                PotentialYieldConditionEffect_CL23 = PotentialYieldConditionEffect_CL23,
                PotentialYieldConditionEffect2_CL24 = PotentialYieldConditionEffect2_CL24
            };
            return clonedParameters;
        }
    }
}
