using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowPF for a ruminant Type (CA - digestibility and CRD - Rumen degradability).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant rumen degradability (CRD) and digestibility (CA) for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCACRD.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCACRD : CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the rumen degradability intercept.
        /// </summary>
        /// <reference>SCA CRD1, Table 5</reference>
        [Description("Rumen degradability intercept")]
        [Category("Breed", "Growth")]
        public double RumenDegradabilityIntercept_CRD1 { get; set; } = 0.3;

        /// <summary>
        /// Gets or sets the rumen degradability slope.
        /// </summary>
        /// <reference>SCA CRD2, Table 5</reference>
        [Description("Rumen degradability slope")]
        [Category("Breed", "Growth")]
        public double RumenDegradabilitySlope_CRD2 { get; set; } = 0.25;

        /// <summary>
        /// Gets or sets the rumen degradability slope for concentrates/supplements.
        /// </summary>
        /// <reference>SCA CRD3, Table 5</reference>
        [Description("Rumen degradability slope for concentrates/supplements")]
        [Category("Breed", "Growth")]
        public double RumenDegradabilityConcentrateSlope_CRD3 { get; set; } = 0.1;

        /// <summary>
        /// Gets or sets the rumen degradable protein intercept.
        /// </summary>
        /// <reference>SCA CRD4, Table 5</reference>
        [Description("Rumen degradable protein intercept")]
        [Category("Breed", "Growth")]
        [Units("kg RDP/MJ FMEI")]
        public double RumenDegradableProteinIntercept_CRD4 { get; set; } = 0.007;

        /// <summary>
        /// Gets or sets the rumen degradable protein slope.
        /// </summary>
        /// <reference>SCA CRD5, Table 5</reference>
        [Description("Rumen degradable protein slope")]
        [Category("Core", "Growth")]
        [Units("kg RDP/MJ FMEI")]
        public double RumenDegradableProteinSlope_CRD5 { get; set; } = 0.005;

        /// <summary>
        /// Gets or sets the rumen degradable protein exponent.
        /// </summary>
        /// <reference>SCA CRD6, Table 5</reference>
        [Description("Rumen degradable protein exponent")]
        [Category("Core", "Growth")]
        public double RumenDegradableProteinExponent_CRD6 { get; set; } = 0.35;

        // rumenDegradableProteinTimeOfYear [CRD7] 0.1 - not used in CLEM

        /// <summary>
        /// Gets or sets the proportion of protein requirement shortfall overcome by recycling to rumen scalar (for
        /// tropical breeds).
        /// </summary>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("N recycling to rumen scalar")]
        [Required, GreaterThanEqualValue(0)]
        [Units("proportion of intake reduced")]
        public double ProteinShortfallAlleviationScalar { get; set; } = 0.0; // B.indicus 0.5, B.indicus x breeds 0.25 sheep 0 bos taurus 0

        // CA1- CA4, CA9 hard coded in DUDP calculations FoodResourceStore.DUDP

        /// <summary>
        /// Gets or sets the milk protein digestibility.
        /// </summary>
        /// <reference>SCA CA5, Table 5</reference>
        [Description("Milk protein digestibility")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double MilkProteinDigestibility_CA5 { get; set; } = 0.92;

        /// <summary>
        /// Gets or sets the digestibility of microbial protein.
        /// </summary>
        /// <reference>SCA CA7, Table 5</reference>
        [Description("Digestibility of microbial protein")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double MicrobialProteinDigestibility_CA7 { get; set; } = 0.6;

        /// <summary>
        /// Gets or sets the faecal protein from MCP.
        /// </summary>
        /// <reference>SCA CA8, Table 5</reference>
        [Description("Faecal protein from MCP")]
        [Category("Core", "Growth")]
        [Required, Proportion]
        [Units("proportion")]
        public double FaecalProteinFromMCP_CA8 { get; set; } = 0.25;

        // UDP digestibility in concentrates

        /// <summary>
        /// Creates a copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCACRD clonedParameters = new()
            {
                RumenDegradabilityIntercept_CRD1 = RumenDegradabilityIntercept_CRD1,
                RumenDegradabilitySlope_CRD2 = RumenDegradabilitySlope_CRD2,
                RumenDegradabilityConcentrateSlope_CRD3 = RumenDegradabilityConcentrateSlope_CRD3,
                RumenDegradableProteinIntercept_CRD4 = RumenDegradableProteinIntercept_CRD4,
                RumenDegradableProteinSlope_CRD5 = RumenDegradableProteinSlope_CRD5,
                RumenDegradableProteinExponent_CRD6 = RumenDegradableProteinExponent_CRD6,
                ProteinShortfallAlleviationScalar = ProteinShortfallAlleviationScalar,
                MilkProteinDigestibility_CA5 = MilkProteinDigestibility_CA5,
                MicrobialProteinDigestibility_CA7 = MicrobialProteinDigestibility_CA7,
                FaecalProteinFromMCP_CA8 = FaecalProteinFromMCP_CA8,
            };
            return clonedParameters;
        }
    }
}
