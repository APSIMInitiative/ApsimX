using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating to RuminantActivityGrowSCA for a ruminant Type.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("General ruminant lactation parameters")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersLactation.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersLactation : CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the typical lactation length.
        /// </summary>
        [Category("Farm:Summary", "Lactation")]
        [Description("Typical lactation length")]
        [Required, GreaterThanEqualValue(0)]
        [Units("days")]
        public double MilkingDays { get; set; } = 300;

        /// <summary>
        /// Gets or sets the peak milk yield.
        /// </summary>
        /// <remarks>Initial estimate 5% of SRW.</remarks>
        /// <reference>SCA WmPeak.</reference>
        [Category("Farm:Summary", "Lactation")]
        [Description("Peak milk yield")]
        [Required, GreaterThanValue(0)]
        [Units("kg/day")]
        public double MilkPeakYield { get; set; } = 4.0;

        /// <summary>
        /// Gets or sets the milk curve shape for suckling.
        /// </summary>
        /// <reference>SCA CL3, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk curve shape for suckling")]
        [Required, GreaterThanValue(0)]
        public double MilkCurveSuckling_CL3 { get; set; } = 0.6;
        
        /// <summary>
        /// Gets or sets the milk curve shape for non-suckling.
        /// </summary>
        /// <reference>SCA CL4, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk curve shape for non-suckling")]
        [Required, GreaterThanValue(0)]
        public double MilkCurveNonSuckling_CL4 { get; set; } = 0.11;
        
        /// <summary>
        /// Gets or sets the milk offset day.
        /// </summary>
        /// <reference>SCA CL1, Table 7.</reference>
        [Category("Breed", "Lactation")]
        [Description("Milk offset day")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public double MilkOffsetDay { get; set; } = 4;
        
        /// <summary>
        /// Gets or sets the milk peak day.
        /// </summary>
        /// <reference>SCA CL2, Table 7.</reference>
        [Category("Farm:Summary", "Lactation")]
        [Description("Milk peak day")]
        [Required, GreaterThanValue(0)]
        [Units("days")]
        public double MilkPeakDay { get; set; } = 45;

        /// <summary>
        /// Provides create copy of the class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        public object Clone()
        {
            RuminantParametersLactation clonedParameters = new()
            {
                MilkingDays = MilkingDays,
                MilkPeakYield = MilkPeakYield,
                MilkCurveSuckling_CL3 = MilkCurveSuckling_CL3,
                MilkCurveNonSuckling_CL4 = MilkCurveNonSuckling_CL4,
                MilkOffsetDay = MilkOffsetDay,
                MilkPeakDay = MilkPeakDay
            };
            return clonedParameters;
        }
    }
}
