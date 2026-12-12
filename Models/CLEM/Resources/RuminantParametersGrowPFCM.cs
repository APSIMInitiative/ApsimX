using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowPF for a ruminant Type (CM - metabolism parameters).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant metabolism (CM) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCM.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCM : CLEMModel, ISubParameters, ICloneable
    {
        #region Metabolism CM#

        /// <summary>
        /// Gets or sets the basal heat production from viscera.
        /// </summary>
        /// <reference>SCA CM1, Table 4.</reference>
        [Category("Core", "Growth")]
        [Description("Basal heat production from viscera")]
        [Units("MJ ME/MJ MEI")]
        public double HPVisceraFL_CM1 { get; set; } = 0.09;

        /// <summary>
        /// Gets or sets the basal heat production from live weight.
        /// </summary>
        /// <reference>SCA CM2, Table 4.</reference>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Basal heat production from live weight")]
        [Units("MJ ME/kg LWT ^0.75")]
        public double FHPScalar_CM2 { get; set; } = 0.36; // B.indicus 0.31 // sheep 0.26

        /// <summary>
        /// Gets or sets the exponent on age for basal heat production.
        /// </summary>
        /// <reference>SCA CM3, Table 4.</reference>
        [Category("Breed", "Growth")]
        [Description("Exponent on age for basal heat production")]
        [Units("1/day")]
        public double MainExponentForAge_CM3 { get; set; } = 8e-5;

        /// <summary>
        /// Gets or sets the max value for exponent on age for basal heat production.
        /// </summary>
        /// <reference>SCA CM4, Table 4.</reference>
        [Category("Breed", "Growth")]
        [Description("Max value for exponent on age for basal heat production")]
        [Units("1/day")]
        public double AgeEffectMin_CM4 { get; set; } = 0.84;

        /// <summary>
        /// Gets or sets the maintenance energy scalar from milk consumption in unweaned individuals.
        /// </summary>
        /// <reference>SCA CM5, Table 4.</reference>
        [Category("Breed", "Growth")]
        [Description("Maintenance energy scalar from milk consumption")]
        public double MilkScalar_CM5 { get; set; } = 0.23;

        // Note: Not in SCA tables. CLEM work around. all converted into grazing energy factor in grazing.
        /// <summary>
        /// Gets or sets the chewing cost (energy from grazing).
        /// </summary>
        /// <reference>SCA CM6, Table 4.</reference>
        [Description("Chewing cost (energy from grazing)")]
        [Category("Breed", "Growth")]
        [Units("MJ/kg LWT")]
        public double GrazingEnergyFromMetabolicScalar_CM6 { get; set; } = 0.0025;

        // chewing scalar CM6

        // digestibility on chewing CM7

        // Walking Slope CM8

        // Walking intercept CM9

        // Solid diet EFP CM10 - hard coded

        // milk diet EFP CM11 - hard coded

        /// <summary>
        /// Gets or sets the endogenous faecal protein from milk in diet.
        /// </summary>
        /// <reference>SCA CM11, Table 4.</reference>
        [Description("Endogenous faecal protein from milk diet")]
        [Category("Breed", "Growth")]
        [Units("kg/MJ consumed")]
        public double EFPFromMilkDiet_CM11 { get; set; } = 5.26e-4; // sheep 4.6e-4

        /// <summary>
        /// Gets or sets the endogenous urinary protein slope.
        /// </summary>
        /// <reference>SCA CM12, Table 4.</reference>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Endogenous urinary protein slope")]
        public double BreedEUPFactor1_CM12 { get; set; } = 1.61e-2;  // B.indicus 1.29e-2 // sheep 1.47e-4

        /// <summary>
        /// Gets or sets the endogenous urinary protein intercept.
        /// </summary>
        /// <reference>SCA CM13, Table 4.</reference>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Endogenous urinary protein intercept")]
        [Units("kg")]
        public double BreedEUPFactor2_CM13 { get; set; } = 4.22e-2; // B.indicus 3.38e-2 // sheep 3.375e-3

        /// <summary>
        /// Gets or sets the endogenous dermal protein slope (for cattle).
        /// </summary>
        /// <reference>SCA CM14, Table 4.</reference>
        [Category("Breed", "Growth")]
        [Description("Endogenous dermal protein slope (for cattle)")]
        [Units("kg/kg LWT ^0.75")]
        public double DermalLoss_CM14 { get; set; } = 1.1e-4; // sheep 0

        // sme CM15 - hard coded

        // energy cost walking CM16

        // threshold stocking density CM17

        #endregion

        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCM clonedParameters = new()
            {
                HPVisceraFL_CM1 = HPVisceraFL_CM1,
                FHPScalar_CM2 = FHPScalar_CM2,
                MainExponentForAge_CM3 = MainExponentForAge_CM3,
                AgeEffectMin_CM4 = AgeEffectMin_CM4,
                MilkScalar_CM5 = MilkScalar_CM5,
                GrazingEnergyFromMetabolicScalar_CM6 = GrazingEnergyFromMetabolicScalar_CM6,
                EFPFromMilkDiet_CM11 = EFPFromMilkDiet_CM11,
                BreedEUPFactor1_CM12 = BreedEUPFactor1_CM12,
                BreedEUPFactor2_CM13 = BreedEUPFactor2_CM13,
                DermalLoss_CM14 = DermalLoss_CM14
            };
            return clonedParameters;
        }
    }
}
