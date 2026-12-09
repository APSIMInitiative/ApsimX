using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents this stores the parameters relating to RuminantActivityGrowPF for a ruminant Type (CG - Growth parameters) All default values are provided for Bos taurus cattle with Bos indicus values provided as a comment.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersGrowPF))]
    [Description("Ruminant pregnancy (CP) parameters for GrowPF approach")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPFCP.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrowPFCP : CLEMModel, ISubParameters, ICloneable
    {
        // CP1 gestation length (see Parameters.General.GestationLength) 

        /// <summary>
        /// Gets or sets the fetal normal weight slope parameter #1.
        /// </summary>
        /// <reference>SCA CP2, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Fetal normal weight slope parameter #1")]
        public double FetalNormWeightParameter_CP2 { get; set; } = 2.2; // sheep 1.304

        /// <summary>
        /// Gets or sets the fetal normal weight slope parameter #2.
        /// </summary>
        /// <reference>SCA CP3, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Fetal normal weight slope parameter #2")]
        public double FetalNormWeightParameter2_CP3 { get; set; } = 1.77; // sheep 2.625

        /// <summary>
        /// Gets or sets the effect of fetal relative size on birth weight.
        /// </summary>
        /// <reference>SCA CP4, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Effect of fetal relative size on birth weight")]
        public double EffectFetalRelativeSizeOnBirthWeight_CP4 { get; set; } = 0.33;

        /// <summary>
        /// Gets or sets the ratio of conceptus weight to fetal weight.
        /// </summary>
        /// <reference>SCA CP5, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Ratio of conceptus weight to fetal weight")]
        public double ConceptusWeightRatio_CP5 { get; set; } = 1.8; // sheep 1.43

        /// <summary>
        /// Gets or sets the conceptus weight slope parameter #1.
        /// </summary>
        /// <reference>SCA CP6, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus weight slope parameter #1")]
        public double ConceptusWeightParameter_CP6 { get; set; } = 2.42; // sheep 3.38

        /// <summary>
        /// Gets or sets the conceptus weight slope parameter #2.
        /// </summary>
        /// <reference>SCA CP7, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus weight slope parameter #2")]
        public double ConceptusWeightParameter2_CP7 { get; set; } = 1.16; // sheep 0.91

        /// <summary>
        /// Gets or sets the conceptus energy slope parameter.
        /// </summary>
        /// <reference>SCA CP8, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus energy slope parameter")]
        [Units("MJ/kg")]
        public double ConceptusEnergyContent_CP8 { get; set; } = 4.11; // sheep 4.33

        /// <summary>
        /// Gets or sets the conceptus energy coefficient #1.
        /// </summary>
        /// <reference>SCA CP9, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus energy coefficient #1")]
        public double ConceptusEnergyParameter_CP9 { get; set; } = 343.5; // sheep 4.37

        /// <summary>
        /// Gets or sets the conceptus energy coefficient #2.
        /// </summary>
        /// <reference>SCA CP10, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus energy coefficient #2")]
        public double ConceptusEnergyParameter2_CP10 { get; set; } = 0.0164; // sheep 0.965

        /// <summary>
        /// Gets or sets the conceptus protein content slope.
        /// </summary>
        /// <reference>SCA CP11, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus protein content slope")]
        [Units("kg/kg")]
        public double ConceptusProteinContent_CP11 { get; set; } = 0.134; // sheep 0.145

        /// <summary>
        /// Gets or sets the conceptus protein coefficient #1.
        /// </summary>
        /// <reference>SCA CP12, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus protein coefficient #1")]
        public double ConceptusProteinParameter_CP12 { get; set; } = 6.22; // sheep? 4.56

        /// <summary>
        /// Gets or sets the conceptus protein coefficient #2.
        /// </summary>
        /// <reference>SCA CP13, Table 8.</reference>
        [Category("Breed", "Pregnancy")]
        [Description("Conceptus protein coefficient #2")]
        public double ConceptusProteinParameter2_CP13 { get; set; } = 0.747; // sheep 0.9

        /// <summary>
        /// Gets or sets the efect of 1,2,3,... fetuses on fetal growth in poor condition.
        /// </summary>
        /// <reference>SCA CP14, Table 8.</reference>
        [Category("Breed", "Breeding")]
        [Description("Effect on fetal growth [1,2,3,...] fetuses")]
        [Required, MinLength(1)]
        public double[] FetalGrowthPoorCondition_CP14 { get; set; } = [1.0, 1.15];  // sheep 1.5, 1.75, 2.0

        // CP15 relative size birth weight (see Parameters.General.BirthScalar) 

        /// <summary>
        /// Gets or sets the pregnancy toxaemia coefficients for sheep [5% bound, 95% bound].
        /// </summary>
        /// <reference>SCA CD4, CD%, Table 11.</reference>
        [Category("Breed", "Breeding")]
        [Description("Probability of toxaemia during late pregnancy coefficients")]
        [Required]
        public double[] ToxaemiaCoefficients { get; set; } = [0.0, 0.0];  

        /// <summary>
        /// Creates a copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrowPFCP clonedParameters = new()
            {
                FetalNormWeightParameter_CP2 = FetalNormWeightParameter_CP2,
                FetalNormWeightParameter2_CP3 = FetalNormWeightParameter2_CP3,
                EffectFetalRelativeSizeOnBirthWeight_CP4 = EffectFetalRelativeSizeOnBirthWeight_CP4,
                ConceptusWeightRatio_CP5 = ConceptusWeightRatio_CP5,
                ConceptusWeightParameter_CP6 = ConceptusWeightParameter_CP6,
                ConceptusWeightParameter2_CP7 = ConceptusWeightParameter2_CP7,
                ConceptusEnergyContent_CP8 = ConceptusEnergyContent_CP8,
                ConceptusEnergyParameter_CP9 = ConceptusEnergyParameter_CP9,
                ConceptusEnergyParameter2_CP10 = ConceptusEnergyParameter2_CP10,
                ConceptusProteinContent_CP11 = ConceptusProteinContent_CP11,
                ConceptusProteinParameter_CP12 = ConceptusProteinParameter_CP12,
                ConceptusProteinParameter2_CP13 = ConceptusProteinParameter2_CP13,
                FetalGrowthPoorCondition_CP14 = FetalGrowthPoorCondition_CP14
            };
            return clonedParameters;
        }
    }
}
