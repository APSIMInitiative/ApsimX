using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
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
    [Description("Ruminant wool (CW) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCWP.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCW : CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the standard fleece weight.
        /// </summary>
        /// <reference>SCA SFW.</reference>
        [Category("Farm:Summary", "Wool")]
        [Description("Standard Fleece Weight")]
        [Units("kg greasy")]
        public double StandardFleeceWeight { get; set; } = 4;

        /// <summary>
        /// Gets or sets the energy content of clean wool.
        /// </summary>
        /// <reference>SCA CW1, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Energy Content Clean Wool")]
        [Units("MJ/kg clean")]
        public double EnergyContentCleanWool_CW1 { get; set; } = 24;

        /// <summary>
        /// Gets or sets the basal clean wool growth included in maintenance.
        /// </summary>
        /// <reference>SCA CW2, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Basal Clean Wool Growth")]
        [Units("proportion of relative size")]
        public double BasalCleanWoolGrowth_CW2 { get; set; } = 0.004;

        /// <summary>
        /// Gets or sets the yield of clean wool from greasy.
        /// </summary>
        /// <reference>SCA CW3, Table 8.</reference>
        [Category("Farm:Summary", "Wool")] 
        [Description("Yield of Clean Wool from Greasy")]
        [Units("proportion")]
        public double CleanToGreasyCRatio_CW3 { get; set; } = 0.7;

        /// <summary>
        /// Gets or sets the lag Factor For Wool.
        /// </summary>
        /// <reference>SCA CW4, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Lag Factor For Wool")]
        public double LagFactorForWool_CW4 { get; set; } = 0.04;

        /// <summary>
        /// Gets or sets the proportion of wool present at birth.
        /// </summary>
        /// <reference>SCA CW5, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Proportion of wool present at birth")]
        [Units("proportion of relative size")]
        public double WoolGrowthProportionAtBirth_CW5 { get; set; } = 0.25;

        // CW6 - photoperiod effect NOT INCLUDED

        /// <summary>
        /// Gets or sets the coefficient for when DPLS limits wool growth.
        /// </summary>
        /// <reference>SCA CW7, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Coefficient for when DPLS limits wool growth")]
        [Units("kg/kg DPLS")]
        public double DPLSLimitationForWoolGrowth_CW7 { get; set; } = 1.35;

        /// <summary>
        /// Gets or sets the coefficient for when MEI limits wool growth.
        /// </summary>
        /// <reference>SCA CW8, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Coefficient for when MEI limits wool growth")]
        [Units("kg/MJ")]
        public double MEILimitationOnWoolGrowth_CW8 { get; set; } = 0.016;

        /// <summary>
        /// Gets or sets the adjustment for pregnancy and lactation on wool.
        /// </summary>
        /// <reference>SCA CW9, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Adjustment for pregnancy/lactation on wool")]
        public double PregLactationAdjustment_CW9 { get; set; } = 1.0;

        // CW10 and CW11 - not included - Fibre diameter

        /// <summary>
        /// Gets or sets the age Factor Exponent.
        /// </summary>
        /// <reference>SCA CW12, Table 8.</reference>
        [Category("Breed", "Wool")]
        [Description("Age Factor Exponent")]
        public double AgeFactorExponent_CW12 { get; set; } = 0.025;

        /// <summary>
        /// Provides calculate the age factor for wool growth.
        /// </summary>
        /// <param name="ageInDays">Age of the individual in days.</param>
        /// <returns>The proportion of standard fleece weight expected for age.</returns>
        public double AgeFactorForWool(int ageInDays) 
        { 
            return WoolGrowthProportionAtBirth_CW5 + ((1 - WoolGrowthProportionAtBirth_CW5) * (1 - Math.Exp(-1 * AgeFactorExponent_CW12 * ageInDays)));
        }

        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCW clonedParameters = new()
            {
                StandardFleeceWeight = StandardFleeceWeight,
                EnergyContentCleanWool_CW1 = EnergyContentCleanWool_CW1,
                BasalCleanWoolGrowth_CW2 = BasalCleanWoolGrowth_CW2,
                CleanToGreasyCRatio_CW3 = CleanToGreasyCRatio_CW3,
                LagFactorForWool_CW4 = LagFactorForWool_CW4,
                WoolGrowthProportionAtBirth_CW5 = WoolGrowthProportionAtBirth_CW5,
                DPLSLimitationForWoolGrowth_CW7 = DPLSLimitationForWoolGrowth_CW7,
                MEILimitationOnWoolGrowth_CW8 = MEILimitationOnWoolGrowth_CW8,
                PregLactationAdjustment_CW9 = PregLactationAdjustment_CW9,
                AgeFactorExponent_CW12 = AgeFactorExponent_CW12
            };
            return clonedParameters;
        }
    }
}
