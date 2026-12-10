using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Representsthe general parameters for a ruminant type.
    /// </summary>
    /// <remarks>
    /// Default values for properties represent the _Bos taurus_ cattle breed.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("General ruminant parameters")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGeneral.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGeneral : CLEMModel, ISubParameters, ICloneable, IValidatableObject
    {
        /// <summary>
        /// Gets or sets the name of the breed.
        /// </summary>
        /// <remarks>
        /// This relates to the breed where the name of herd is defined by the name of the RuminantType component.
        /// </remarks>
        [Category("Breed:CrossBreed:Summary", "General")]
        [Description("Breed name")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of breed required")]
        public string Breed { get; set; } = "Bos taurus";

        #region Age

        /// <summary>
        /// Gets or sets the natural weaning age.
        /// </summary>
        /// <remarks>
        /// Can be assumed same as gestation length. A value of 0 will use the gestation length.
        /// </remarks>
        [Category("Breed", "Growth")]
        [Description("Natural weaning age (0, use gestation length)")]
        [Units("days")]
        public AgeSpecifier NaturalWeaningAge { get; set; } = new int[] { 270 }; // Assumed same as gestation or 9 mths for cattle

        #endregion

        #region breeding

        /// <summary>
        /// Gets or sets the minimum proportion of female standard reference weight for females to mature.
        /// </summary>
        [Category("Farm:Summary", "Breeding")]
        [Description("Minimum proportion of SRW for female maturity")]
        [Required, Proportion, GreaterThanValue(0.0)]
        [Units("proportion")]
        public double MinimumSizeForMaturityFemale { get; set; } = 0.6;

        /// <summary>
        /// Gets or sets the minimum proportion of male standard reference weight for males to mature.
        /// </summary>
        [Category("Farm:Summary", "Breeding")]
        [Description("Minimum proportion of male SRW for male maturity")]
        [Required, Proportion, GreaterThanValue(0.0)]
        [Units("proportion")]
        public double MinimumSizeForMaturityMale { get; set; } = 0.6;

        /// <summary>
        /// Gets or sets the gestation length.
        /// </summary>
        [Category("Breed:CrossBreed", "Breeding")]
        [Description("Gestation length")]
        [Units("days")]
        public AgeSpecifier GestationLength { get; set; } = new int[] { 0, 9, 0 };

        /// <summary>
        /// Gets or sets the probability of a multiple birth pregnancy (twins, triplets, ...).
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Probability of multiple birth")]
        [Proportion]
        [Units("p(twins) optional [, p(triplets), .....]")]
        public double[] MultipleBirthRate { get; set; } = [0.0]; // default no multiple births

        #endregion

        #region Size

        /// <summary>
        /// Gets or sets the standard Reference Weight (live SRW) of female at maturity.
        /// </summary>
        [Category("Farm:CrossBreed:Summary", "General")]
        [Units("kg")]
        [Description("Standard Ref. Weight (live) for female at maturity")]
        [Required, GreaterThanValue(0)]
        public double SRWFemale { get; set; } = 450;

        /// <summary>
        /// Gets or sets the female Standard Reference Weight (live SRW) to castrated male SRW multiplier.
        /// </summary>
        [Category("Farm:CrossBreed:Summary", "General")]
        [Description("Female SRW to castrated male SRW multiplier")]
        [Required, GreaterThanValue(0)]
        [Units("proportion female SRW")]
        public double SRWCastrateMaleMultiplier { get; set; } = 1.2;

        /// <summary>
        /// Gets or sets the female Standard Reference Weight (live SRW) to male SRW multiplier.
        /// </summary>
        [Category("Farm:CrossBreed:Summary", "General")]
        [Description("Female SRW to breeding male SRW multiplier")]
        [Required, GreaterThanValue(0)]
        [Units("proportion female SRW")]
        public double SRWMaleMultiplier { get; set; } = 1.4;

        /// <summary>
        /// Gets or sets the the live weight at birth as proportion of female SRW for [single, twins, triplets, ...].
        /// </summary>
        /// <reference>SCA CP15Y, Table 6</reference>
        [Category("Breed:CrossBreed", "Breeding")]
        [Description("Female SRW to birth weight proportion (singlet,twins,triplets..)")]
        [Required, GreaterThanValue(0), Proportion, MinLength(1)]
        [Units("proportion SRW, [prop twins, ...]")]
        public double[] BirthScalar { get; set; } = [0.07, 0.055];

        /// <summary>
        /// Gets or sets the effect of relative size (Z) on birth weight.
        /// </summary>
        /// <reference>SCA CP4, Table 6</reference>
        [Description("Effect of relative size on birth weight")]
        [Category("Breed", "Breeding")]
        [Required, GreaterThanValue(0)]
        public double EffectRelativeSizeBirthWeight_CP4 { get; set; } = 0.33;

        /// <summary>
        /// Gets or sets the live weight of one animal equivalent (e.g. steer, DSE).
        /// </summary>
        [Category("Farm:Summary", "General")]
        [Description("Live weight of one animal equivalent")]
        [Units("kg")]
        [Required, GreaterThanValue(0)]
        public double BaseAnimalEquivalent { get; set; } = 450;

        /// <summary>
        /// Standard reference live weight to empty body mass conversion factor
        /// </summary>
        [Description("SRW Live to EBM conversion factor")]
        [Category("Core", "Intake")]
        public double SRWLiveToEBMConversionFactor { get; set; } = 0.85;

        #endregion

        #region Condition

        /// <summary>
        /// Gets or sets the relative body condition to score rate.
        /// </summary>
        [Category("Farm:Summary", "Growth")]
        [Description("Rel. Body Cond. to Score rate")]
        [Required, GreaterThanValue(0)]
        public double RelBCToScoreRate { get; set; } = 0.15;

        /// <summary>
        /// Gets or sets the body condition score range (min, mid, max).
        /// </summary>
        [Category("Farm:Summary", "Growth")]
        [Description("Body Condition Score range")]
        [Required, ArrayItemCount(3)]
        [Units("min, mid, max")]
        public double[] BCScoreRange { get; set; } = [0.0, 3.0, 5.0];

        /// <summary>
        /// Gets or sets the female starting fat as a proportion of empty body weight (EBW) assuming relative condition
        /// of 1.
        /// </summary>
        /// <remarks>
        /// (Mid) Still growing (e.g. heifers) will be leaner (RC 0.9) and intake males will be leaner based on sex.
        /// effect (0.85).
        /// </remarks>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Proportion of EBW fat for mature females"), Tooltip("Assumes cow at relative condition 1 (mid condition)")]
        [Required, Proportion, GreaterThanValue(0.0)]
        [Units("proportion EBW")]
        public double ProportionEBWFatFemale { get; set; } = 0.25;

        /// <summary>
        /// Gets or sets the male starting fat as a proportion of empty body weight (EBW) assuming relative condition
        /// of 1.
        /// </summary>
        /// <remarks>
        /// (Mid) males still growing (e.g. steers) will be leaner (RC 0.9) and intake males will be leaner based
        /// on sex effect (0.85).
        /// </remarks>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Proportion of EBW fat for mature males"), Tooltip("Assumes sire at relative condition 1 (mid condition)")]
        [Required, Proportion, GreaterThanValue(0.0)]
        [Units("proportion EBW")]
        public double ProportionEBWFatMale { get; set; } = 0.25;

        /// <summary>
        /// Gets or sets the maximum fat as a proportion of empty body weight (EBW) assuming relative condition
        /// of 1.5.
        /// </summary>
        [Category("Breed:CrossBreed", "Growth")]
        [Description("Proportion of EBW fat at RC=1.5"), Tooltip("Assumes cow at relative condition 1.5")]
        [Required, Proportion]
        [Units("proportion EBW @RC 1.5")]
        public double ProportionEBWFatMax { get; set; } = 0.45;

        /// <summary>
        /// Gets or sets the minimum gut fill in an "empty"/fasted animal.
        /// </summary>
        [Category("Core", "Growth")]
        [Description("Minimum gut fill")]
        [Required, Proportion]
        [Units("proportion EW")]
        public double GutFillMinimum { get; set; } = 0.04;

        #endregion

        #region Normalised Weight CN

        /// <summary>
        /// Gets or sets a value specifying the style of obtaining the age growth rate coefficient (CN1).
        /// </summary>
        [Description("Approach used to provide age growth rate coefficient [CN1]")]
        [Category("Farm", "Growth")]
        public AgeGrowthRateCoefficientProvisionTypes AgeGrowthRateCoefficientProvisionStyle { get; set; }

        /// <summary>
        /// Gets or sets the age growth rate coefficient (CN1 in SCA).
        /// </summary>
        /// <value>Default value for cattle.</value>
        /// <reference>SCA CN1, Table 1</reference>
        [Description("Age growth rate coefficient [CN1]")]
        [Category("Farm:CrossBreed:Summary", "Growth")]
        [Core.Display(VisibleCallback = "IsCN1Supplied")]
        public double AgeGrowthRateCoefficient_CN1 { get; set; } = 0.0145; // updated from previous 0.0115 used in IAT/NABSA based on new analysis and breed improvements

        /// <summary>
        /// Gets or sets the average weaning weight to estimate age growth rate coefficient (CN1).
        /// </summary>
        [Description("Average weaning weight to estimate age growth rate coefficient")]
        [Category("Farm:Summary", "Growth")]
        [Units("kg")]
        [Core.Display(VisibleCallback = "IsCN1EstimatedFromWeaningDetails")]
        public double CN1EstimatedWeaningWeight { get; set; }

        /// <summary>
        /// Gets or sets the average weaning age to estimate age growth rate coefficient (CN1).
        /// </summary>
        [Description("Average weaning age to estimate age growth rate coefficient")]
        [Category("Farm:Summary", "Growth")]
        [Core.Display(VisibleCallback = "IsCN1EstimatedFromWeaningDetails")]
        [Units("years, months, days")]
        public AgeSpecifier CN1EstimatedWeaningAge { get; set; } = new int[] { 0 };

        /// <summary>
        /// Gets a value indicating whether cN1 is to be estimated from weaning details supplied.
        /// </summary>
        public bool IsCN1EstimatedFromWeaningDetails { get { return AgeGrowthRateCoefficientProvisionStyle == AgeGrowthRateCoefficientProvisionTypes.EstimateFromAverageWeaningDetails; } }

        /// <summary>
        /// Gets a value indicating whether cN1 is to be estimated from weaning details supplied.
        /// </summary>
        public bool IsCN1Supplied { get { return !IsCN1EstimatedFromWeaningDetails; } }

        /// <summary>
        /// Gets or sets the standard Reference Weight growth scalar (CN2 in SCA).
        /// </summary>
        /// <reference>SCA CN2, Table 1</reference>
        [Description("Standard Reference Weight growth scalar [CN2]")]
        [Category("Breed:CrossBreed", "Growth")]
        [Required, GreaterThanValue(0)]
        public double SRWGrowthScalar_CN2 { get; set; } = 0.27;

        /// <summary>
        /// Gets or sets the slow growth factor (CN3 in SCA).
        /// </summary>
        /// <reference>SCA CN3, Table 1</reference>
        [Description("Slow growth factor [CN3]")]
        [Category("Farm:CrossBreed:Summary", "Growth")]
        [Required, GreaterThanValue(0)]
        public double SlowGrowthFactor_CN3 { get; set; } = 0.4;

        #endregion

        // CG18 (EBW2LW = 1.09) now determined from gut fill
        // empty body protein content (ProportionSRWEmptyBodyProtein) now calculated from fat and supplied values. 

        /// <summary>
        /// Gets or sets the energy content of fat (MJ/kg) in tissue/feed (Used in GrowPF, SAC07 and Oddy Growth
        /// models).
        /// </summary>
        [Description("MJ energy per kg fat")]
        [Category("Core", "Energy")]
        [Units("MJ E/kg tissue-feed")]
        public double MJEnergyPerKgFat { get; set; } = 39.3; //GrowPF, 39.6 Oddy;

        /// <summary>
        /// Gets or sets the energy content of protein (MJ/kg) in tissue/feed (Used in GrowPF, SAC07 and Oddy Growth models).
        /// </summary>
        [Description("MJ energy per kg protein")]
        [Category("Core", "Energy")]
        [Units("MJ E/kg tissue-feed")]
        public double MJEnergyPerKgProtein { get; set; } = 23.6; // GrowPF, 23.8 Oddy;

        /// <summary>
        /// Gets or sets a value specifying whether wool production is included.
        /// </summary>
        [Description("Include wool production")]
        [Category("Breed:Summary", "General")]
        [Units("true/false")]
        public bool IncludeWool { get; set; } = false;

        /// <summary>
        /// Provides create a clone of this class.
        /// </summary>
        /// <returns>A copy of the class.</returns>
        public object Clone()
        {
            RuminantParametersGeneral clonedParameters = new()
            {
                NaturalWeaningAge = NaturalWeaningAge.Clone() as AgeSpecifier,
                MinimumSizeForMaturityFemale = MinimumSizeForMaturityFemale,
                MinimumSizeForMaturityMale = MinimumSizeForMaturityMale,
                GestationLength = GestationLength.Clone() as AgeSpecifier,
                SRWFemale = SRWFemale,
                SRWCastrateMaleMultiplier = SRWCastrateMaleMultiplier,
                SRWMaleMultiplier = SRWMaleMultiplier,
                BirthScalar = BirthScalar.Clone() as double[],
                MultipleBirthRate = MultipleBirthRate.Clone() as double[],
                BaseAnimalEquivalent = BaseAnimalEquivalent,
                RelBCToScoreRate = RelBCToScoreRate,
                BCScoreRange = BCScoreRange.Clone() as double[],
                AgeGrowthRateCoefficient_CN1 = AgeGrowthRateCoefficient_CN1,
                SRWGrowthScalar_CN2 = SRWGrowthScalar_CN2,
                SlowGrowthFactor_CN3 = SlowGrowthFactor_CN3,
            };
            return clonedParameters;
        }

        /// <summary>
        /// Provides calculate the age growth rate coefficient (CN1) from weaning details.
        /// </summary>
        public void CalculateAgeGrowthRateCoefficientFromWeaningDetails()
        {
            if (IsCN1EstimatedFromWeaningDetails)
            {
                AgeGrowthRateCoefficient_CN1 = 0;
                if (CN1EstimatedWeaningWeight > 0 && CN1EstimatedWeaningAge.InDays > 0)
                {
                    // solved equation for CN1 (JD)
                    AgeGrowthRateCoefficient_CN1 = Math.Pow(SRWFemale, SRWGrowthScalar_CN2) * Math.Log(((CN1EstimatedWeaningWeight - SRWFemale) / ((1 - BirthScalar[0]) * SRWFemale))) * -1 * (1 / CN1EstimatedWeaningAge.InDays);
                }
            }
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {

            if (MultipleBirthRate is null || MultipleBirthRate.Length == 0)
            {
                yield return new ValidationResult($"At least one multiple birth rate [MultipleBirthRate] value is required. Specify [0] for no multiple births or a comma separated list of values for the probability of twins, triplets, quadrulpets etc.", ["RuminantParametersGeneral.MultipleBirthRate"]);
            }
            if (BirthScalar is null || BirthScalar.Length == 0)
            {
                yield return new ValidationResult($"At least one birth scalar [BirthScalar] value is required.", ["RuminantParametersGeneral.MultipleBirthRate"]);
            }
            if (((MultipleBirthRate?.Length ?? 0) > 0) & ((BirthScalar?.Length ?? 0) > 0))
            {
                if (BirthScalar.Length <= MultipleBirthRate.Length & !(MultipleBirthRate.Length == 1 & MultipleBirthRate[0] == 0 & BirthScalar.Length == 1))
                {
                    yield return new ValidationResult($"The number of [BirthScalar] values [{BirthScalar.Length}] must must be one more than the number of [MultipleBirthRate] values [{MultipleBirthRate.Length}].{Environment.NewLine}Birth rate scalars represent the size at birth relative to female SRW with one value (default) required for singlets and an additional value for each rate provided in [MultipleBirthRate] representing twins, triplets, quadrulpets etc where required.", ["RuminantParametersGeneral.BirthScalar"]);
                }
            }

            // estimate from weaning details
            string warnExtra = "Check specified value and contact developers if correct";
            if (IsCN1EstimatedFromWeaningDetails)
            {
                if (CN1EstimatedWeaningWeight <= 0)
                {
                    yield return new ValidationResult($"The [CN1EstimatedWeaningWeight] must be greater than 0", ["RuminantParametersGeneral.CN1EstimatedWeaningWeight"]);
                }
                if (CN1EstimatedWeaningAge.InDays == 0)
                {
                    yield return new ValidationResult($"The [CN1EstimatedWeaningAge] must be greater than 0", ["RuminantParametersGeneral.CN1EstimatedWeaningAge"]);
                }
                warnExtra = $"Check the calculation of AgeGrowthRateCoefficient based on weaning weight [{CN1EstimatedWeaningWeight}] and age [{CN1EstimatedWeaningAge.InDays}] in documentation";
                CalculateAgeGrowthRateCoefficientFromWeaningDetails();
            }
            // ToDo: check the limits for cattle sheep etc
            if (AgeGrowthRateCoefficient_CN1 > 0.02)
            {
                yield return new ValidationResult($"The [AgeGrowthRateCoefficient_CN1] should be less than 0.02{Environment.NewLine}{warnExtra}", ["RuminantParametersGeneral.AgeGrowthRateCoefficient_CN1"]);
            }
            if (AgeGrowthRateCoefficient_CN1 < 0.01)
            {
                yield return new ValidationResult($"The [AgeGrowthRateCoefficient_CN1] should be greater than 0.01{Environment.NewLine}{warnExtra}", ["RuminantParametersGeneral.AgeGrowthRateCoefficient_CN1"]);
            }
        }

        #endregion
    }

    /// <summary>
    /// Represents styles of estimating the age growth rate coefficient (CN1).
    /// </summary>
    public enum AgeGrowthRateCoefficientProvisionTypes
    {
        /// <summary>
        /// Provide the value to use.
        /// </summary>
        ProvideValue,
        /// <summary>
        /// Use average weight and age at weaning to estimate.
        /// </summary>
        EstimateFromAverageWeaningDetails
    }
}
