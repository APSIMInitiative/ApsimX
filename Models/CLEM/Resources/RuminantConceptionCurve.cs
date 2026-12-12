using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the simplest ruminant conception using a single curve (based on IAT and NABSA).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantType))]
    [Description("Define ruminant conception using a single curve")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantConceptionCurve.htm")]
    public class RuminantConceptionCurve : CLEMModel, IConceptionModel
    {
        /// <summary>
        /// Gets or sets the conception rate coefficient of breeder.
        /// </summary>
        [Description("Conception rate coefficient of breeder PW")]
        [Required]
        public double ConceptionRateCoefficent { get; set; }

        /// <summary>
        /// Gets or sets the conception rate intercept of breeder.
        /// </summary>
        [Description("Conception rate intercept of breeder PW")]
        [Required]
        public double ConceptionRateIntercept { get; set; }

        /// <summary>
        /// Gets or sets the conception rate asymptote of breeder.
        /// </summary>
        [Description("Conception rate asymptote")]
        [Required]
        public double ConceptionRateAsymptote { get; set; }

        /// <summary>
        /// Calculates the conception rate for a female.
        /// </summary>
        /// <param name="female">Female to consider.</param>
        /// <returns>The conception probability.</returns>
        public double ConceptionRate(RuminantFemale female)
        {
            double rate = 0;
            if (female.Weight.StandardReferenceWeight > 0)
                rate = ConceptionRateAsymptote / (1 + Math.Exp(ConceptionRateCoefficent * female.Weight.Live / female.Weight.StandardReferenceWeight + ConceptionRateIntercept));

            rate = Math.Max(0, Math.Min(rate, 100));
            return rate / 100;
        }
    }
}
