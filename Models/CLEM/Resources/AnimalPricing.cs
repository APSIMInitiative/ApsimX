using Models.CLEM.Extras;
using BruTile.Wms;
using Models.CLEM.Groupings;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a list of animal pricing components.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyMultiModelView")]
    [PresenterName("UserInterface.Presenters.PropertyMultiModelPresenter")]
    [ValidParent(ParentType = typeof(RuminantType))]
    [ValidParent(ParentType = typeof(OtherAnimalsType))]
    [Description("Holds all animal price entries defining the value of individual ruminants")]
    [Version(1, 0, 1, "Beta build")]
    [Version(1, 0, 2, "Custom grouping with filtering")]
    [Version(1, 0, 3, "Purchase and sales identifier used")]
    [HelpUri(@"Content/Features/Resources/Ruminants/AnimalPricing.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class AnimalPricing : CLEMModel, IValidatableObject
    {
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {

            if (!Structure.FindChildren<AnimalPriceGroup>().Any())
            {
                yield return new ValidationResult("No [AnimalPriceGroups] have been provided for [r=" + this.Name + "].\r\nAdd [AnimalPriceGroups] to include animal pricing.", ["Animal pricing"]);
            }
            else if (Structure.FindChildren<AnimalPriceGroup>().Cast<AnimalPriceGroup>().Any(a => a.Value == 0))
            {
                string warn = $"No price [Value] has been set for some of the [AnimalPriceGroups] in [r={this.Name}]{Environment.NewLine}These will not result in price calculations and can be deleted unless this is intended.";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
            }
        }
    }
}
