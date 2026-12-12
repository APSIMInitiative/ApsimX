using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to mortality implemented in original RuminantActivityGrow now in RuminantMortalityGroup.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("Ruminant mortality parameters specific to RuminantActivityGrow")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowMortality.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowMortality : CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the annual mortality rate coefficient.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Mortality rate coefficient")]
        [Required, GreaterThanValue(0)]
        public double MortalityCoefficient { get; set; } = 2.5;

        /// <summary>
        /// Gets or sets the annual mortality rate intercept.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Mortality rate intercept")]
        [Required, GreaterThanValue(0)]
        public double MortalityIntercept { get; set; } = 0.05;

        /// <summary>
        /// Gets or sets the annual mortality rate exponent.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Mortality rate exponent")]
        [Required, GreaterThanValue(0)]
        public double MortalityExponent { get; set; } = 3.0;

        /// <summary>
        /// Gets or sets the annual juvenile mortality rate coefficient.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Juvenile mortality rate coefficient")]
        [Required, GreaterThanValue(0)]
        public double JuvenileMortalityCoefficient { get; set; } = 3.0;

        /// <summary>
        /// Gets or sets the annual juvenile mortality rate maximum.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Juvenile mortality rate maximum")]
        [Required, Proportion]
        public double JuvenileMortalityMaximum { get; set; } = 0.2;

        /// <summary>
        /// Gets or sets the annual juvenile mortality rate exponent.
        /// </summary>
        [Category("Breed", "Survival")]
        [Description("Juvenile mortality rate exponent")]
        [Required]
        public double JuvenileMortalityExponent { get; set; } = 1.8;

        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowMortality clonedParameters = new()
            {
                MortalityCoefficient = MortalityCoefficient,
                MortalityExponent = MortalityExponent,
                MortalityIntercept = MortalityIntercept,
                JuvenileMortalityCoefficient = JuvenileMortalityCoefficient,
                JuvenileMortalityExponent = JuvenileMortalityExponent,
                JuvenileMortalityMaximum = JuvenileMortalityMaximum,
            };
            return clonedParameters;
        }
    }
}
