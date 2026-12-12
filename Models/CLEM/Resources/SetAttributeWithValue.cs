using Models.CLEM.Activities;
using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a component to set an attribute with a value for individuals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.GridView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantInitialCohorts))]
    [ValidParent(ParentType = typeof(RuminantTypeCohort))]
    [ValidParent(ParentType = typeof(RuminantActivityControlledMating))]
    [Description("Specify an attribute for the individual with associated value")]
    [HelpUri(@"Content/Features/Resources/SetAttributeWithValue.htm")]
    [Version(1, 0, 1, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SetAttributeWithValue : CLEMModel, ISetAttribute
    {
        /// <summary>Store of last instance of the individual attribute defined.</summary>
        private IndividualAttribute lastInstance = null;

        /// <summary>
        /// Gets or sets the name of attribute.
        /// </summary>
        [Description("Name of attribute")]
        [Required(AllowEmptyStrings = false)]
        public string AttributeName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the special category type to allow other functionality.
        /// </summary>
        [Description("Special category")]
        [Required]
        public RuminantAttributeCategoryTypes Category { get; set; } = RuminantAttributeCategoryTypes.None;

        /// <summary>
        /// Gets or sets the attribute value.
        /// </summary>
        [Description("Value of attribute")]
        [GreaterThanEqual("Value", ErrorMessage = "Value must be greater than or equal to minimum value")]
        [Required]
        public float Value { get; set; }

        /// <summary>
        /// Gets or sets the minimum of value.
        /// </summary>
        [Description("Minimum value")]
        [Required]
        public float MinimumValue { get; set; }

        /// <summary>
        /// Gets or sets the minumum of value.
        /// </summary>
        [Description("Maximum value")]
        [Required]
        [GreaterThanEqual("Value", ErrorMessage = "Maximum value must be greater than or equal to value")]
        public float MaximumValue { get; set; } = 100;

        /// <summary>
        /// Gets or sets the standard deviation as spread when applied to population.
        /// </summary>
        [Description("Standard deviation of individuals")]
        [Required]
        public float StandardDeviation { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to select from the tail of the normal distribution based on the sign (+ve, -ve) of the standard deviation provided.
        /// </summary>
        [Description("Use s.d. sign to specify distribution tail to use")]
        [Required]
        public bool UseStandardDeviationSign { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying the inheritance style.
        /// </summary>
        [Description("Style of inheritance")]
        [Required]
        public AttributeInheritanceStyle InheritanceStyle { get; set; } = AttributeInheritanceStyle.None;

        /// <summary>
        /// Gets or sets the genotype variability (s.d.).
        /// </summary>
        [Description("Genotype expression variability (s.d.)")]
        [Required]
        public float GenotypeStandardDeviation { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether the attribute is mandatory.
        /// </summary>
        [Description("Mandatory attribute")]
        [Required]
        public bool Mandatory { get; set; }

        /// <inheritdoc/>
        public IndividualAttribute GetAttribute(bool createNewInstance = true)
        {
            if (createNewInstance || lastInstance is null)
            {
                lastInstance = new IndividualAttribute()
                {
                    InheritanceStyle = InheritanceStyle,
                    StoredValue = ApplyVariabilityToAttributeValue(Value, false, UseStandardDeviationSign),
                    SetAttributeSettings = this
                };
            }
            return lastInstance;
        }

        /// <summary>
        /// Provides a modified value of the attribute based on the variability of the attribute.
        /// </summary>
        /// <param name="value">The value of the attribute.</param>
        /// <param name="useGenotypeSD">
        /// A value specifying whether to use genotype s.d. rather than population s.d.
        /// </param>
        /// <param name="allowOneTailedIfSpecfied">
        /// A value specifying whether the one tailed selection from normal distribution is permitted when specified.
        /// </param>
        /// <returns>A new value obeying the minimum and maximum limits.</returns>
        public float ApplyVariabilityToAttributeValue(float value, bool useGenotypeSD = false, bool allowOneTailedIfSpecfied = false)
        {
            double randStdNormal = 0;
            float sd = (useGenotypeSD) ? GenotypeStandardDeviation : StandardDeviation;

            if (sd != 0)
            {
                double u1 = RandomNumberGenerator.Generator.NextDouble();
                double u2 = RandomNumberGenerator.Generator.NextDouble();
                randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                                Math.Sin(2.0 * Math.PI * u2);
                if (!useGenotypeSD & allowOneTailedIfSpecfied & UseStandardDeviationSign)
                {
                    randStdNormal = Math.Abs(randStdNormal);
                }
            }
            return Convert.ToSingle(Math.Min(MaximumValue, Math.Max(MinimumValue, Convert.ToDouble(value) + sd * randStdNormal)));
        }
    }
}
