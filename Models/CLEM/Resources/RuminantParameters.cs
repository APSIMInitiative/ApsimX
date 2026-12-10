using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents all groups of ruminant parameters for a ruminant type.
    /// </summary>
    [Serializable]
    public class RuminantParameters
    {
        /// <summary>Tracks which parameters have been modified.</summary>
        private readonly Dictionary<string, bool> modified = [];

        /// <summary>
        /// Gets or sets the link to the ruminant type details of the individual.
        /// </summary>
        public RuminantType Details { get; set; }

        /// <summary>
        /// Gets or sets the parameters relatng to breeding.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersBreeding Breeding { get; set; }

        /// <summary>
        /// Gets or sets the general parameters.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGeneral General { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to grazing.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrazing Grazing { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to growth.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrow Grow { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPF GrowPF { get; set; }

        /// <summary>
        /// Gets or sets the intake parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCI GrowPF_CI { get; set; }

        /// <summary>
        /// Gets or sets the growth parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCG GrowPF_CG { get; set; }

        /// <summary>
        /// Gets or sets the death parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCD GrowPF_CD { get; set; }

        /// <summary>
        /// Gets or sets the pregnancy parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCP GrowPF_CP { get; set; }

        /// <summary>
        /// Gets or sets the metabolism parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCM GrowPF_CM { get; set; }

        /// <summary>
        /// Gets or sets the rumen digestibility and efficiency parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCACRD GrowPF_CACRD { get; set; }

        /// <summary>
        /// Gets or sets the efficiency and lactation parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCKCL GrowPF_CKCL { get; set; }

        /// <summary>
        /// Gets or sets the wool parameters for the GrowPF activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowPFCW GrowPF_CW { get; set; }

        /// <summary>
        /// Gets or sets the parameters for the Charmley enteric methane calculation.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersMethaneCharmley EntericMethaneCharmley { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to lactation.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersLactation Lactation { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to ruminant mortality for the Grow activity.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowMortality GrowMortality { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to the SCA07 ruminant growth model.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowSCA07 GrowSCA07 { get; set; }

        /// <summary>
        /// Gets or sets the parameters relating to the Oddy ruminant growth model.
        /// </summary>
        [JsonIgnore]
        public RuminantParametersGrowOddy GrowOddy { get; set; }


        /// <summary>
        /// Provides initialisation by finding the parameter components provided.
        /// </summary>
        /// <param name="ruminantType">The ruminant type.</param>
        public void Initialise(RuminantType ruminantType)
        {
            Details = ruminantType;

            foreach (var property in GetType().GetProperties())
            {
                if (property.PropertyType.GetInterfaces().Contains(typeof(ISubParameters)))
                {
                    var subParameterModel = ruminantType.Structure.FindChildren<CLEMModel>(recurse: true).Where(a => a.GetType() == property.PropertyType).FirstOrDefault();
                    property.SetValue(this, subParameterModel);
                }
            }
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantParameters"/> class.
        /// </summary>
        public RuminantParameters()
        {
            
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantParameters"/> class with the specified parameters.
        /// </summary>
        /// <param name="parent">The RuminantParameters object from the parent.</param>
        /// <param name="createCopy">A value specifying whether to perform a deep copy of structure as values provided.</param>
        public RuminantParameters(RuminantParameters parent, bool createCopy = false)
        {
            Details = parent.Details;

            // loop over all properties of this class and set to parent if not null
            foreach (var property in GetType().GetProperties().Where(a => a.CanWrite))
            {
                var parentValue = property.GetValue(parent);
                if (parentValue is not null)
                {
                    if(createCopy)
                    {
                        // Check if the property value is not null and implements ICloneable
                        if (parentValue is ICloneable cloneable)
                        {
                            var clonedValue = cloneable.Clone();
                            property.SetValue(this, clonedValue);
                        }
                    }
                    else
                    {
                        property.SetValue(this, parentValue);
                    }
                }
                modified.Add(property.Name, false);
            }
        }

        /// <summary>
        /// Updates a property in Ruminant parameters and creates a deep copy to separate from shared parent values if
        /// needed.
        /// </summary>
        /// <param name="key">A label specifying the property.</param>
        /// <param name="propertyInfo">The PropertyInfo object.</param>
        /// <param name="value">The value to apply.</param>
        public void Update(string key, PropertyInfo propertyInfo, object value)
        {
            // find local property with the same type as PropertyInfo
            var localPropertyInfo = GetType().GetProperties().Where(a => a.PropertyType == propertyInfo.DeclaringType).FirstOrDefault();
            var localProperty = localPropertyInfo?.GetValue(this);
            if (localPropertyInfo is not null && localProperty is not null)
            {
                if (!modified.GetValueOrDefault(localPropertyInfo.Name) && localProperty is ICloneable cloneable)
                {
                    var clonedValue = cloneable.Clone();
                    localPropertyInfo.SetValue(localProperty, clonedValue);
                    modified[localPropertyInfo.Name] = true;
                }
                else
                {
                    throw new Exception($"Unable to update property {key} in RuminantParameters. ");
                }
                propertyInfo.SetValue(localProperty, value);
            }
        }

        /// <summary>
        /// Gets the daily base mortality rate from parameters.
        /// </summary>
        public double FindBaseMortalityRate
        {
            get
            {
                return Grow?.MortalityBase ?? (GrowPF_CD?.BasalMortalityRate_CD1 ?? 0 * 365);
            }
        }
    }
}
