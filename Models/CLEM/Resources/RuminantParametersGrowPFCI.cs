using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents this stores the parameters relating to RuminantActivityGrowPF for a ruminant Type (CI - intake parameters) All default values are provided for Bos taurus cattle with Bos indicus values provided as a comment.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant intake (CD) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCI.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCI : CLEMModel, ISubParameters, ICloneable, IValidatableObject
    {
        /// <summary>
        /// Gets or sets the intake reduction factor due to insufficient RDP from intake.
        /// </summary>
        [Description("Intake reduction due to insufficient RDP from intake")]
        [Category("Breed:CrossBreed", "Intake")]
        [Units("proportion of calculation")]
        public double IntakeReductionFromInsufficientRDPIntake { get; set; } = 1.0; // 0.5 B.indicus, 0.75 cross bred

        /// <summary>
        /// Gets or sets a value specifying whether to ignore the adjustment of intake as a function of feed quality.
        /// </summary>
        [Description("Do not adjust intake by quality")]
        [Category("Breed", "Intake")]
        public bool IgnoreFeedQualityIntakeAdjustment { get; set; } = false;

        /// <summary>
        /// Gets or sets the relative size scalar on potential intake - base proportion of SRW before any
        /// modifiers.
        /// </summary>
        /// <reference>SCA CI1, Table 1.</reference>
        [Description("Relative size scalar on potential intake")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg")]
        public double RelativeSizeScalar_CI1 { get; set; } = 0.025; // sheep 0.04

        /// <summary>
        /// Gets or sets the effect of relative size (Z) on potential intake.
        /// </summary>
        /// <reference>SCA CI2, Table 1.</reference>
        [Description("Effect of relative size on potential intake")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        public double RelativeSizeQuadratic_CI2 { get; set; } = 1.7;

        /// <summary>
        /// Gets or sets the effect of rumen development on potential intake.
        /// </summary>
        /// <reference>SCA CI3, Table 1.</reference>
        [Description("Effect of rumen development on potential intake")]
        [Category("Breed", "Growth")]
        [Required, GreaterThanValue(0)]
        [Units("kg/day")]
        public double RumenDevelopmentCurvature_CI3 { get; set; } = 0.22; // sheep 0.5

        /// <summary>
        /// Gets or sets the time effect of rumen development on potential intake.
        /// </summary>
        /// <reference>SCA CI4, Table 1.</reference>
        [Description("Time effect of rumen development on potential intake")]
        [Required, GreaterThanValue(0)]
        [Category("Breed", "Growth")]
        [Units("kg/day")]
        public double RumenDevelopmentAge_CI4 { get; set; } = 60; // sheep 25

        // SCA CI5, CI6, CI7 for temperature effect not currrently used in CLEM

        /// <summary>
        /// Gets or sets the day of lactation where intake peaks.
        /// </summary>
        /// <reference>SCA CI8, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("The day of lactation where intake peaks")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public double PeakLactationIntakeDay_CI8 { get; set; } = 62; // sheep 28

        /// <summary>
        /// Gets or sets the curve term for the effect of lactation on intake.
        /// </summary>
        /// <reference>SCA CI9, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Curve term for the effect of lactation on intake")]
        [Required, GreaterThanValue(0)]
        public double LactationResponseCurvature_CI9 { get; set; } = 1.7; // sheep 1.4

        /// <summary>
        /// Gets or sets the dairy cow factor #1, effect of levels of milk production on intake.
        /// </summary>
        /// <reference>SCA CI10, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Effect of levels of milk production on intake")]
        [Required, GreaterThanValue(0)]
        public double EffectLevelsMilkProdOnIntake_CI10 { get; set; } = 0.6;

        /// <summary>
        /// Gets or sets the dairy cow factor #2, basal milk relative to SRW.
        /// </summary>
        /// <reference>SCA CI11, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Basal milk relative to SRW")]
        [Required, GreaterThanValue(0)]
        public double BasalMilkRelSRW_CI11 { get; set; } = 0.05;

        /// <summary>
        /// Gets or sets the lactation condition loss adjustment (SCA CI12).
        /// </summary>
        /// <reference>SCA CI12, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Lactation condition loss adjustment")]
        [Required, GreaterThanValue(0)]
        public double LactationConditionLossAdjustment_CI12 { get; set; } = 0.15;

        /// <summary>
        /// Gets or sets the lactation condition loss threshold.
        /// </summary>
        /// <reference>SCA CI13, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Lactation condition loss threshold")]
        [Required, GreaterThanValue(0)]
        public double LactationConditionLossThreshold_CI13 { get; set; } = 0.005;

        /// <summary>
        /// Gets or sets the lactation condition loss threshold decay.
        /// </summary>
        /// <reference>SCA CI14, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Lactation condition loss threshold decay")]
        [Required, GreaterThanValue(0)]
        public double LactationConditionLossThresholdDecay_CI14 { get; set; } = 0.002;

        /// <summary>
        /// Gets or sets the adjustment to effect of lactation on intake for BCS at parturition.
        /// </summary>
        /// <reference>SCA CI15, Table 1.</reference>
        [Category("Breed", "Lactation-Intake")]
        [Description("Adjustment to effect of lactation on intake for BCS at parturition")]
        [Required, GreaterThanValue(0)]
        public double ConditionAtParturitionAdjustment_CI15 { get; set; } = 0.5;

        // CI16 EMPTY

        // CI17 and CI18 for temperature and rainfall effects not currently used in CLEM

        /// <summary>
        /// Gets or sets the effect of peak lactation on intake based on [0,1,2,...] offspring.
        /// </summary>
        /// <reference>SCA CI19n, Table 1.</reference>
        [Category("Farm:Summary", "Lactation-Intake")]
        [Description("Effect of peak lactation on intake based on [0,1,2,...] offspring")]
        [Required, GreaterThanValue(0)]
        public double[] PeakLactationIntakeLevel_CI19 { get; set; } = [0.416, 0.416];

        /// <summary>
        /// Gets or sets the effect of relative condition on intake.
        /// </summary>
        /// <reference>SCA CI20, Table 1.</reference>
        [Category("Farm:Summary", "Lactation-Intake")]
        [Description("Effect of relative condition on intake")]
        [Required, GreaterThanEqualValue(1)]
        public double RelativeConditionEffect_CI20 { get; set; } = 1.5;

        /// <summary>
        /// Gets or sets the peak digestibility term related to relative quality.
        /// </summary>
        /// <reference>SCA CR1, Table 2.</reference>
        [Description("Peak digestibility term related to relative quality")]
        [Required, Proportion]
        [Category("Breed", "Intake")]
        public double DigestibilityPeak_CR1 { get; set; } = 0.8;

        /// <summary>
        /// Gets or sets the slope of relative digestibility.
        /// </summary>
        /// <reference>SCA CR3, Table 2.</reference>
        [Description("Slope of relative digestibility")]
        [Required]
        [Category("Breed", "Intake")]
        public double DigestibilitySlope_CR3 { get; set; } = 1.25; // originally 1.75 but 1.25 passes through origin.

        /// <summary>
        /// Gets or sets the effect of quality on intake substitution for non-lactating animals.
        /// </summary>
        /// <reference>SCA CR11, Table 2.</reference>
        [Category("Breed", "Intake")]
        [Description("Effect of quality on intake substitution for non-lactating animals")]
        [Required, GreaterThanValue(0)]
        public double QualityIntakeSubsititutionFactorNonLactating_CR11 { get; set; } = 10.5;

        /// <summary>
        /// Gets or sets the effect of quality on intake substitution for lactating animals.
        /// </summary>
        /// <reference>SCA CR20, Table 2.</reference>
        [Category("Breed", "Intake")]
        [Description("Effect of quality on intake substitution for lactating animals")]
        [Required, GreaterThanValue(0)]
        public double QualityIntakeSubsititutionFactorLactating_CR20 { get; set; } = 11.5;

        /// <summary>
        /// Gets or sets the enteric methane emissions parameter 1 from Blaxter and Claperton 1965.
        /// </summary>
        /// <reference>SCA CH1, Table 10.</reference>
        [Description("Methane emissions parameter 1")]
        [Category("Breed", "Emissions")]
        [Units("MJ/kg DMI")]
        public double MethaneEmissionsParameter1 { get; set; } = 0.0184;

        /// <summary>
        /// Gets or sets the enteric methane emissions parameter 2 from Blaxter and Claperton 1965.
        /// </summary>
        /// <reference>SCA CH2, Table 10.</reference>
        [Description("Methane emissions parameter 2")]
        [Category("Breed", "Emissions")]
        public double MethaneEmissionsParameter2 { get; set; } = 13.0;

        /// <summary>
        /// Gets or sets the enteric methane emissions parameter 3 from Blaxter and Claperton 1965.
        /// </summary>
        /// <reference>SCA CH3, Table 10.</reference>
        [Description("Methane emissions parameter 3")]
        [Category("Breed", "Emissions")]
        [Units("MJ/MD ME in diet")]
        public double MethaneEmissionsParameter3 { get; set; } = 7.52;

        /// <summary>
        /// Gets or sets the enteric methane emissions parameter 4 from Blaxter and Claperton 1965.
        /// </summary>
        /// <reference>SCA CH4, Table 10.</reference>
        [Description("Methane emissions parameter 4")]
        [Category("Breed", "Emissions")]
        public double MethaneEmissionsParameter4 { get; set; } = 23.7;

        /// <summary>
        /// Gets or sets the enteric methane emissions parameter 5 from Blaxter and Claperton 1965.
        /// </summary>
        /// <reference>SCA CH5, Table 10.</reference>
        [Description("Methane emissions parameter 5")]
        [Category("Breed", "Emissions")]
        [Units("MJ/MD ME in diet")]
        public double MethaneEmissionsParameter5 { get; set; } = 3.36;

        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCI clonedParameters = new()
            {
                RelativeSizeScalar_CI1 = RelativeSizeScalar_CI1,
                RelativeSizeQuadratic_CI2 = RelativeSizeQuadratic_CI2,
                RumenDevelopmentCurvature_CI3 = RumenDevelopmentCurvature_CI3,
                RumenDevelopmentAge_CI4 = RumenDevelopmentAge_CI4,
                PeakLactationIntakeDay_CI8 = PeakLactationIntakeDay_CI8,
                LactationResponseCurvature_CI9 = LactationResponseCurvature_CI9,
                EffectLevelsMilkProdOnIntake_CI10 = EffectLevelsMilkProdOnIntake_CI10,
                BasalMilkRelSRW_CI11 = BasalMilkRelSRW_CI11,
                LactationConditionLossAdjustment_CI12 = LactationConditionLossAdjustment_CI12,
                LactationConditionLossThreshold_CI13 = LactationConditionLossThreshold_CI13,
                LactationConditionLossThresholdDecay_CI14 = LactationConditionLossThresholdDecay_CI14,
                ConditionAtParturitionAdjustment_CI15 = ConditionAtParturitionAdjustment_CI15,
                PeakLactationIntakeLevel_CI19 = PeakLactationIntakeLevel_CI19.Clone() as double[],
                RelativeConditionEffect_CI20 = RelativeConditionEffect_CI20,
            };
            return clonedParameters;
        }

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Structure.Find<RuminantActivityGrowPF>() is not null || Structure.Find<RuminantActivityGrowSCA07>() is not null)
            {
                Summary summary = null;
                RuminantType ruminantType = null;
                // condition-based intake reduction turned off
                if (RelativeConditionEffect_CI20 == 1.0)
                {
                    ruminantType = Structure.FindParent<RuminantType>(recurse: true);
                    summary = Structure.Find<Summary>();
                    summary.WriteMessage(this, $"Ruminant intake reduction based on high condition is disabled for [{ruminantType?.Name??"Unknown"}].{Environment.NewLine}To allow this functionality set [Parameters].[GrowPF].[GrowPF CI].RelativeConditionEffect_CI20 to a value greater than [1] (default 1.5)", MessageType.Warning);
                }
                // intake reduced by quality of feed turned off
                if (IgnoreFeedQualityIntakeAdjustment)
                {
                    ruminantType ??= Structure.FindParent<RuminantType>(recurse: true);
                    summary ??= Structure.Find<Summary>();
                    summary.WriteMessage(this, $"Ruminant intake reduction based on intake quality is disabled for [{ruminantType?.Name ?? "Unknown"}].{Environment.NewLine}To allow this functionality set [Parameters].[GrowPF].[GrowPF CI].IgnoreFeedQualityIntakeAdustment to [False]", MessageType.Warning);
                }
            }
            return [];
        }
    }
}
