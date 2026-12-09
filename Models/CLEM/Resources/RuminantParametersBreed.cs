using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Text.Json.Serialization;

namespace Models.CLEM.Resources
{ 
    /// <summary>
    /// Represents the ruminant breeding parameters used by a range of activities.
    /// </summary>
    /// <remarks>
    /// Default values for properties represent the _Bos taurus_ cattle breed.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("Ruminant breeding parameters")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersBreeding.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersBreeding: CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the advanced conception component if present.
        /// </summary>
        [JsonIgnore]
        public IConceptionModel ConceptionModel { get; set; }

        /// <summary>
        /// Gets or sets the length of the oestrus cycle.
        /// </summary>
        /// <reference>SCA CF4, Table 11</reference>
        [Category("Breed:CrossBreed", "Breeding")]
        [Description("Length of oestrus cycle")]
        [Required]
        [Units("days")]
        public int OestrusCycleLength { get; set; } = 20;

        /// <summary>
        /// Gets or sets the number of days in heat.
        /// </summary>
        [Category("Breed:CrossBreed", "Breeding")]
        [Description("Days in heat")]
        [Required]
        [Units("days")]
        public int DaysInHeat { get; set; } = 2;

        /// <summary>
        /// Gets or sets the number of days before resuming oestrus after giving birth.
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Days before resuming oestrus after a birth")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public int DaysLastBirthToStartOestrus { get; set; } = 20;

        /// <summary>
        /// Gets or sets the ratio of males to females at birth.
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Male:female birth ratio")]
        [Required, Proportion]
        [Units("proportion")]
        public double ProportionOffspringMale { get; set; } = 0.5;
        
        /// <summary>
        /// Gets or sets the maximum number of matings per male per day for simple inheritance tracking.
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Maximum number of matings per male per day")]
        [Required, GreaterThanValue(0)]
        [Units("matings/day")]
        public double MaximumMaleMatingsPerDay { get; set; } = 30;
        
        /// <summary>
        /// Gets or sets a value specifying whether to allow freemartins for this breed.
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Include freemartins")]
        [Required]
        [Units("true/false")]
        public bool AllowFreemartins { get; set; } = false;

        /// <summary>
        /// Gets or sets the the conception while lactating modifier.
        /// </summary>
        [Category("Breed", "Breeding")]
        [Description("Conception rate modifier during lactation")]
        [Required, Proportion]
        [Units("proportion")]
        public double ConceptionDuringLactationProbability { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the probability of dystocia at birth coefficients.
        /// </summary>
        /// <reference>SCA CD6, SCA CD7, Table 11</reference>
        [Category("Breed", "Breeding")]
        [Description("Probability of dystocia at birth coefficients")]
        [Required]
        [Units("[coefficientA, coefficientB]")]
        public double[] DystociaCoefficients { get; set; } = [0.0, 0.0]; // cattle 0,0 sheep 1.4, 9.815  

        // Deprecated properties since Grow Activity

        ///// <summary>
        ///// Inter-parturition interval intercept of PW (months)
        ///// </summary>
        //[Category("Breed", "Breeding")]
        //[Description("Inter-parturition interval intercept of PW (months)")]
        //[Required, GreaterThanValue(0)]
        //public double InterParturitionIntervalIntercept { get; set; } = 10.847;

        ///// <summary>
        ///// Inter-parturition interval coefficient of PW (months)
        ///// </summary>
        //[Category("Breed", "Breeding")]
        //[Description("Inter-parturition interval coefficient of PW (months)")]
        //[Required]
        //public double InterParturitionIntervalCoefficient { get; set; } = -0.7994;

        ///// <summary>
        ///// Prenatal mortality rate
        ///// </summary>
        //[Category("Breed", "Breeding")]
        //[Description("Mortality rate from conception to birth (proportion)")]
        //[Required, Proportion]
        //public double PrenatalMortality { get; set; } = 0.079;

        ///// <summary>
        ///// Proportion of SRW for zero calving/lambing rate
        ///// </summary>
        //[Category("Farm", "Breeding")]
        //[Description("Proportion of SRW to conceive (min size for mating)")]
        //[Required, Proportion]
        //public double CriticalCowWeight { get; set; }

        ///// <summary>
        ///// Proportion of wet mother's with no offspring accepting orphan
        ///// </summary>
        //[Category("Farm", "Breeding")]
        //[Description("Proportion suitable females accepting orphan")]
        //[Required, Proportion]
        //public double ProportionAcceptingSurrogate { get; set; } = 0;

        /// <summary>
        /// Provides create a clone of this class.
        /// </summary>
        /// <returns>A copy of the class.</returns>
        public object Clone()
        {
            RuminantParametersBreeding clonedParameters = new()
            {
                AllowFreemartins = AllowFreemartins,
                //InterParturitionIntervalCoefficient = InterParturitionIntervalCoefficient,
                //InterParturitionIntervalIntercept = InterParturitionIntervalIntercept,
                DaysLastBirthToStartOestrus = DaysLastBirthToStartOestrus,
                MaximumMaleMatingsPerDay = MaximumMaleMatingsPerDay, 
                ConceptionDuringLactationProbability = ConceptionDuringLactationProbability,
            };
            return clonedParameters;
        }
    }
}
