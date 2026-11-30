using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides a multiplier applied for an external resources managed by a resource reader.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourceActivityManageExternal))]
    [Description("Multiply a resource when managed from external sources")]
    [HelpUri(@"Content/Features/Activities/All resources/ManageExternalResourceMultiplier.htm")]
    [Version(1, 0, 1, "")]
    public class ResourceActivityExternalMultiplier : CLEMActivityBase, IValidatableObject
    {
        /// <summary>
        /// Gets or sets the name of the resource to be multiplied.
        /// </summary>
        [Description("Name of resource")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Resource Type required")]
        [Models.Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(AnimalFoodStore), typeof(HumanFoodStore), typeof(ProductStore), typeof(Equipment), typeof(Finance), typeof(GreenhouseGases), typeof(WaterStore) } })]
        public string ResourceTypeName { get; set; }

        /// <summary>
        /// Gets or sets the multiplier to apply.
        /// </summary>
        [Description("Multiplier")]
        [GreaterThanEqualValue(0)]
        public double Multiplier { get; set; }

        #region validation
        /// <inheritdoc/>
        /// <param name="validationContext">Provides the validationContext value.</param>
        /// <returns>Provides the resulting value.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            var selectedResourceType = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ResourceTypeName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);

            if (selectedResourceType is null)
            {
                string[] memberNames = ["Selected resource"];
                results.Add(new ValidationResult($"Unable to find the resource selected [r={ResourceTypeName}]", memberNames));
            }
            return results;
        }

        #endregion
    }
}
