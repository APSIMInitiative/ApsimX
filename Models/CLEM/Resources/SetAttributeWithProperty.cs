using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Groupings;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Reflection;
using Display = Models.Core.DisplayAttribute;
using System.Linq;
using Models.CLEM.Extras;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a component to set an attribute with the value relating to a Ruminant property for
    /// individuals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.GridView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantInitialCohorts))]
    [ValidParent(ParentType = typeof(RuminantTypeCohort))]
    [ValidParent(ParentType = typeof(RuminantActivityControlledMating))]
    [Description("Specify an attribute for the individual with associated ruminant property value")]
    [HelpUri(@"Content/Features/Resources/SetAttributeWithProperty.htm")]
    [Version(1, 0, 1, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SetAttributeWithProperty : CLEMModel, ISetAttribute
    {
        /// <summary>The PropertyInfo object representing the property or method.</summary>
        [NonSerialized]
        private readonly PropertyInfo propertyInfo;

        /// <summary>Provides the parameter names available.</summary>
        /// <returns>The resulting value.</returns>
        private static IEnumerable<string> GetParameters() => (new RuminantGroup()).GetParameterNames().OrderBy(k => k);

        /// <summary>Store of last instance of the individual attribute defined.</summary>
        private IndividualAttribute lastInstance = null;

        /// <summary>
        /// Gets or sets the name of the attribute.
        /// </summary>
        [Description("Name of attribute")]
        [Required(AllowEmptyStrings = false)]
        public string AttributeName { get; set; }

        /// <summary>
        /// Gets or sets the name of the property or method to use.
        /// </summary>
        [Description("Property or method")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Property or method to filter by required")]
        [Display(Type = DisplayType.DropDown, Values = nameof(GetParameters), Order = 1)]
        public string PropertyOfIndividual { get; set; }

        /// <summary>
        /// Gets or sets the initial property value.
        /// </summary>
        [Description("Initial value")]
        [Required]
        public float Value { get; set; }

        /// <summary>
        /// Gets or sets the minimum property value allowed.
        /// </summary>
        [Description("Minimum value")]
        [Required]
        public float MinimumValue { get; set; }

        /// <summary>
        /// Gets or sets the maximum property value allowed.
        /// </summary>
        [Description("Maximum value")]
        [Required]
        [GreaterThanEqual("Value", ErrorMessage = "Maximum value must be greater than or equal to value")]
        public float MaximumValue { get; set; } = 100;

        /// <summary>
        /// Gets or sets the standard deviation as spread of values when applied to population.
        /// </summary>
        [Description("Standard deviation of individuals")]
        [Required]
        public float StandardDeviation { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to select from tail of normal distribution based on the sign (+ve, -ve) of the standard deviation provided.
        /// </summary>
        [Description("Use s.d. sign to specify distribution tail to use")]
        [Required]
        public bool UseStandardDeviationSign { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying the inheritance style.
        /// </summary>
        [Description("Style of inheritance")]
        [Required]
        public AttributeInheritanceStyle InheritanceStyle { get; set; }

        /// <summary>
        /// Gets or sets the genotype standard deviation for variability.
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

        /// <summary>
        /// Gets the current property info object for accessing and setting values.
        /// </summary>
        public PropertyInfo RuminantPropertyInfo { get { return propertyInfo; }  }

        /// <inheritdoc/>
        public IndividualAttribute GetAttribute(bool createNewInstance = true)
        {
            if (createNewInstance || lastInstance is null)
            {
                //double value = Value;
                //double randStdNormal = 0;

                //if (StandardDeviation != 0)
                //{
                //    double u1 = RandomNumberGenerator.Generator.NextDouble();
                //    double u2 = RandomNumberGenerator.Generator.NextDouble();
                //    randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                //                    Math.Sin(2.0 * Math.PI * u2);
                //    if (UseStandardDeviationSign)
                //    {
                //        randStdNormal = Math.Abs(randStdNormal);
                //    }
                //}
                //value = Math.Min(MaximumValue, Math.Max(MinimumValue, value + StandardDeviation * randStdNormal));

                //Single valuef = Convert.ToSingle(value);

                lastInstance = new IndividualAttribute()
                {
                    InheritanceStyle = InheritanceStyle,
                    StoredValue = ApplyVariabilityToAttributeValue(Value, false, UseStandardDeviationSign),
                    SetAttributeSettings = this
                };

                //switch(typeof(Indiv))
            }
            return lastInstance;
        }

        /// <summary>
        /// Provides a modified value of the attribute based on the variability of the attribute.
        /// </summary>
        /// <param name="value">The value of the attribute.</param>
        /// <param name="useGenotypeSD">
        /// A value to indicate to Switch to use genotype s.d. rather than population s.d.
        /// </param>
        /// <param name="allowOneTailedIfSpecfied">
        /// A value specifying whether the one tailed selection from normal distribution is permitted when
        /// specified.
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

        /// <summary>
        /// Initialises a new instance of the <see cref="SetAttributeWithProperty"/> class with the specified parameters.
        /// </summary>
        public SetAttributeWithProperty()
        {
            propertyInfo = typeof(RuminantType).GetProperty(PropertyOfIndividual);
        }
    }
}
