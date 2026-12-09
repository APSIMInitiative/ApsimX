using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the grazing parameters for a ruminant.
    /// </summary>
    /// <remarks>
    /// Default values for properties represent the _Bos taurus_ cattle breed.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("Ruminant grazing parameters")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrazing.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrazing: CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the maximum proportion green (fresh) permitted in diet.
        /// </summary>
        [Category("Farm:Summary", "Diet")]
        [Description("Maximum green in diet")]
        [Required, Proportion]
        [Units("proportion of intake")]
        public double GreenDietMax { get; set; } = 0.98;

        /// <summary>
        /// Gets or sets the shape of curve for diet vs pasture.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Shape of curve for diet vs pasture")]
        [Required, GreaterThanValue(0)]
        public double GreenDietCoefficient { get; set; } = 0.15;

        /// <summary>
        /// Gets or sets the proportion green in pasture at zero in diet.
        /// </summary>
        [Category("Farm:Summary", "Diet")]
        [Description("Proportion green in pasture at zero in diet")]
        [Required, Proportion]
        [Units("proportion of pasture")]
        public double GreenDietZero { get; set; } = 0.04;

        /// <summary>
        /// Gets or sets the coefficient to adjust intake for herbage biomass.
        /// </summary>
        [Category("Farm:Summary", "Diet")]
        [Description("Coefficient to adjust intake for herbage biomass")]
        [Required, GreaterThanValue(0)]

        public double IntakeCoefficientBiomass { get; set; } = 0.01;

        /// <summary>
        /// Gets or sets a value specifying whether enforce strict feeding limits.
        /// </summary>
        [Category("Farm:Summary", "Diet")]
        [Description("Enforce strict feeding limits")]
        [Required]
        [Units("true/false")]
        public bool StrictFeedingLimits { get; set; } = true;

        /// <summary>
        /// Provides clone of the Grazing Parameters.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrazing clonedParameters = new()
            {
                GreenDietMax = GreenDietMax,
                GreenDietCoefficient = GreenDietCoefficient,
                GreenDietZero = GreenDietZero,
                IntakeCoefficientBiomass = IntakeCoefficientBiomass,
                StrictFeedingLimits = StrictFeedingLimits
            };
            return clonedParameters;
        }
    }
}
