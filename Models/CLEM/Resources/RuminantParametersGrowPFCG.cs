using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowPF for a ruminant Type (CG - Growth parameters).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant growth (CG) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCG.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCG: CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the efficiency of DPLS use for wool.
        /// </summary>
        /// <reference>SCA CG1, Table 10.</reference>
        [Description("Efficiency of DPLS use for wool")]
        [Category("Breed", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double EfficiencyOfDPLSUseForWool_CG1 { get; set; } = 0.6;

        /// <summary>
        /// Gets or sets the efficiency of DPLS use from feed (solid) for non-wool purposes.
        /// </summary>
        /// <reference>SCA CG2, Table 10.</reference>
        [Description("Efficiency of DPLS use from feed (solid) for non-wool purposes")]
        [Category("Breed", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double EfficiencyOfDPLSUseFromFeed_CG2 { get; set; } = 0.7;

        /// <summary>
        /// Gets or sets the efficiency of DPLS use from milk for non-wool purposes.
        /// </summary>
        /// <reference>SCA CG3, Table 10.</reference>
        [Description("Efficiency of DPLS use from milk for non-wool purposes")]
        [Category("Breed", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double EfficiencyOfDPLSUseFromMilk_CG3 { get; set; } = 0.8;

        /// <summary>
        /// Gets or sets the gain curvature re relative size and ZF1.
        /// </summary>
        /// <reference>SCA CG4, Table 10.</reference>
        [Description("Gain curvature")]
        [Category("Breed", "Growth")]
        [Required]
        public double GainCurvature_CG4 { get; set; } = 6.0;

        /// <summary>
        /// Gets or sets the proportion of relative size at which ZF1 = 0.5.
        /// </summary>
        /// <reference>SCA CG5, Table 10.</reference>
        [Description("Proportion of relative size at which ZF1 = 0.5")]
        [Category("Breed", "Growth")]
        [Units("proportion of relative size")]
        [Required] public double GainMidpoint_CG5 { get; set; } = 0.4;

        /// <summary>
        /// Gets or sets the relative size below which ZF2 = 0.
        /// </summary>
        /// <reference>SCA CG6, Table 10.</reference>
        [Description("Relative size below which ZF2 = 0")]
        [Category("Breed", "Growth")]
        [Units("proportion of relative size")]
        [Required] public double ConditionNoEffect_CG6 { get; set; } = 0.9;

        /// <summary>
        /// Gets or sets the relative size above which ZF2 = 1.
        /// </summary>
        /// <reference>SCA CG7, Table 10.</reference>
        [Description("Relative size above which ZF2 = 1")]
        [Category("Breed", "Growth")]
        [Units("proportion of relative size")]
        [Required] public double ConditionMaxEffect_CG7 { get; set; } = 0.97;

        /// <summary>
        /// Gets or sets the intercept parameter #1 for calculation of energy needed per kg empty body gain.
        /// </summary>
        /// <reference>SCA CG8, Table 10.</reference>
        /// <remarks>
        /// (A, see p37 Table 1.11 Nutrient Requirements of domesticated ruminants, SCA CG8)
        /// The 'b' indicates this is a different value to that reported by Freer et al. 2012 due to the corrected rearrangement of equation 104 based on eqn 1.3 in Freer 2007
        /// This value is used to calculate energyEmptyBodyGain in CalculateEnergy(ind)
        /// </remarks>
        [Category("Breed", "Growth")]
        [Description("Energy needed per kg empty body gain parameter #1")]
        [Required, GreaterThanValue(0)]
        [Units("MJ/kg EBG")]
        public double GrowthEnergyIntercept1_CG8b { get; set; } = 6.7;

        /// <summary>
        /// Gets or sets the intercept parameter #2 for calculation of energy needed per kg empty body gain.
        /// </summary>
        /// <reference>SCA CG9, Table 10.</reference>
        [Category("Breed:CrossBreed", "Growth:Growth")]
        [Description("Energy per kg growth #2")]
        [Required, GreaterThanValue(0)] 
        [Units("MJ/kg EBG")]
        public double GrowthEnergyIntercept2_CG9 { get; set; } = 20.3; // B.indicus 16.5 // sheep 20.3

        /// <summary>
        /// Gets or sets the slope parameter #1 for calculation of energy needed per kg empty body gain.
        /// </summary>
        /// <reference>SCA CG10, Table 10.</reference>
        [Category("Breed", "Growth")]
        [Description("Slope parameter #1 energy needed per kg empty body gain")]
        [Required, GreaterThanValue(0)] 
        [Units("MJ/kg EBG")]
        public double GrowthEnergySlope1_CG10 { get; set; } = 2.0;

        /// <summary>
        /// Gets or sets the slope parameter #2 for calculation of energy needed per kg empty body gain.
        /// </summary>
        /// <reference>SCA CG11, Table 10.</reference>
        [Category("Breed", "Growth")]
        [Description("Slope parameter #2 energy needed per kg empty body gain")]
        [Required, GreaterThanValue(0)]
        [Units("MJ/kg EBG")]
        public double GrowthEnergySlope2_CG11 { get; set; } = 13.8; 

        /// <summary>
        /// Gets or sets the first intercept of equation to determine energy protein mass.
        /// </summary>
        /// <remarks>
        /// The 'b' indicates this is a different value to that reported by Freer et al. 2012 due to the corrected
        /// rearrangement of equation 105 based on eqn 1.31 in Freer 2007 This value is used to calculate
        /// proteinContentOfGain in CalculateEnergy(ind)
        /// </remarks>
        /// <reference>SCA CG12, Table 10.</reference>
        [Description("Adjusted Protein gain intercept #1")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg protein (dry basis)/kg EBG")]
        public double ProteinGainIntercept1_CG12b { get; set; } = 0.21;

        /// <summary>
        /// Gets or sets the second intercept of equation to determine energy protein mass.
        /// </summary>
        /// <reference>SCA CG13, Table 10.</reference>
        [Description("Protein gain intercept #2")]
        [Category("Breed:CrossBreed", "Growth:Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg protein (dry basis)/kg EBG")]
        public double ProteinGainIntercept2_CG13 { get; set; } = 0.140; // B.indicus 0.120

        /// <summary>
        /// Gets or sets the first slope of equation to determine energy protein mass.
        /// </summary>
        /// <remarks>
        /// The 'b' indicates this is a different value to that reported by Freer et al. 2012
        /// </remarks>
        /// <reference>SCA CG14, Table 10.</reference>
        [Description("Adjusted protein gain slope #1")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg protein (dry basis)/kg EBG")]
        public double ProteinGainSlope1_CG14b { get; set; } = 0.004;

        /// <summary>
        /// Gets or sets the second slope of equation to determine energy protein mass.
        /// </summary>
        /// <reference>SCA CG15, Table 10.</reference>
        [Description("Adjusted protein gain slope #2")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg protein (dry basis)/kg EBG")]
        public double ProteinGainSlope2_CG15 { get; set; } = 0.115;

        /// <summary>
        /// Gets or sets the breed growth efficiency scalar.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Breed growth efficiency scalar")]
        [Required, GreaterThanValue(0)]
        public double BreedGrowthEfficiencyScalar { get; set; } = 1;

        /// <summary>
        /// Gets or sets the breed lactation efficiency scalar.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Breed lactation efficiency scalar")]
        [Required, GreaterThanValue(0)]
        public double BreedLactationEfficiencyScalar { get; set; } = 1;

        /// <summary>
        /// Gets or sets the breed maintenance efficiency scalar.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Breed maintenance efficiency scalar")]
        [Required, GreaterThanValue(0)]
        public double BreedMainenanceEfficiencyScalar { get; set; } = 1;

        /// <summary>
        /// Gets or sets the protein content of fat-free tissue gain on wet basis.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Protein content fat-free issue gain on wet basis")]
        [Required, GreaterThanValue(0)]
        [Units("g/kg fat-free tissue")]
        public double ProteinContentOfFatFreeTissueGainWetBasis { get; set; } = 0.21;

        /// <summary>
        /// Gets or sets the protein content of fat-free tissue gain at birth on wet basis.
        /// </summary>
        [Category("Breed:CrossBreed", "Growth:Growth")]
        [Description("Protein content fat-free issue gain on wet basis at birth")]
        [Required, GreaterThanValue(0)]
        [Units("g/kg fat-free tissue")]
        public double ProteinContentOfFatFreeTissueGainWetBasisAtBirth { get; set; } = 0.1373; // sheep 0.1484

        /// <summary>
        /// Gets or sets the days until protein content of fat-free tissue reaches non-neonatal value.
        /// </summary>
        [Description("Days until protein content of fat-free tissue reaches non-neonatal value")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public double DaysUntilStandardProteinContentOfFatFreeTissueGainWetBasis { get; set; } = 30;

        /// <summary>
        /// Gets or sets the efficiency of releasing dietary protein energy when energy for gain positive.
        /// </summary>
        [Description("Dietary protein energy release efficiency (+ve net energy)")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double DietaryProteinEnergyReleaseEfficiency { get; set; } = 0.4;

        /// <summary>
        /// Gets or sets the efficiency of releasing dietary protein energy when energy for gain is negative.
        /// </summary>
        [Description("Dietary protein energy release efficiency (-ve net energy)")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double DietaryProteinEnergyReleaseEfficiencyWhenNetEnergyDeficit { get; set; } = 0.8; //0.8;

        /// <summary>
        /// Gets or sets the intercept for the relationship on %EBF vs how much energy mobilised comes from fat vs
        /// protein.
        /// </summary>
        [Description("Intercept for %EBF vs energy mobilised from fat vs protein")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("prop E mobilised from fat")]
        public double FatPercentToProportionEDeficitTakenFromBodyFatIntercept { get; set; } = 0.875;

        /// <summary>
        /// Gets or sets the slope for the relationship on %EBF vs how much energy mobilised comes from fat vs
        /// protein.
        /// </summary>
        [Description("Slope for %EBF vs energy mobilised from fat vs protein")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("prop E mobilised from fat")]
        public double FatPercentToProportionEDeficitTakenFromBodyFatSlope { get; set; } = 0.033;

        /// <summary>
        /// Highest relative size to expected proportion of mature protein mass relationship intercept
        /// </summary>
        [Description("Relative size to proportion of mature protein mass relationship intercept")]
        [Category("Core", "Growth")]
        [Required]
        public double RelativeSizeToMatureProteinProportionIntercept { get; set; } = -0.0188;

        /// <summary>
        /// Highest relative size to expected proportion of mature protein mass relationship slope A
        /// </summary>
        [Description("Relative size to proportion of mature protein mass relationship slope A")]
        [Category("Core", "Growth")]
        [Required]
        public double RelativeSizeToMatureProteinProportionSlopeA { get; set; } = -0.5033;

        /// <summary>
        /// Highest relative size to expected proportion of mature protein mass relationship slope B
        /// </summary>
        [Description("Relative size to proportion of mature protein mass relationship slope B")]
        [Category("Core", "Growth")]
        [Required]
        public double RelativeSizeToMatureProteinProportionSlopeB { get; set; } = 1.527;

        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCG clonedParameters = new()
            {
                EfficiencyOfDPLSUseForWool_CG1 = EfficiencyOfDPLSUseForWool_CG1,
                EfficiencyOfDPLSUseFromFeed_CG2 = EfficiencyOfDPLSUseFromFeed_CG2,
                EfficiencyOfDPLSUseFromMilk_CG3 = EfficiencyOfDPLSUseFromMilk_CG3,
                GainCurvature_CG4 = GainCurvature_CG4,
                GainMidpoint_CG5 = GainMidpoint_CG5,
                ConditionNoEffect_CG6 = ConditionNoEffect_CG6,
                ConditionMaxEffect_CG7 = ConditionMaxEffect_CG7,
                GrowthEnergyIntercept1_CG8b = GrowthEnergyIntercept1_CG8b,
                GrowthEnergyIntercept2_CG9 = GrowthEnergyIntercept2_CG9,
                GrowthEnergySlope1_CG10 = GrowthEnergySlope1_CG10,
                GrowthEnergySlope2_CG11 = GrowthEnergySlope2_CG11,
                ProteinGainIntercept1_CG12b = ProteinGainIntercept1_CG12b,
                ProteinGainIntercept2_CG13 = ProteinGainIntercept2_CG13,
                ProteinGainSlope1_CG14b = ProteinGainSlope1_CG14b,
                ProteinGainSlope2_CG15 = ProteinGainSlope2_CG15,
                BreedGrowthEfficiencyScalar = BreedGrowthEfficiencyScalar,
                BreedLactationEfficiencyScalar = BreedLactationEfficiencyScalar,
                BreedMainenanceEfficiencyScalar = BreedMainenanceEfficiencyScalar,
            };
            return clonedParameters;
        }
    }
}
