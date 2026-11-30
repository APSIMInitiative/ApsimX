using Models.Core;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models.Core.Attributes;
using System.IO;
using Models.CLEM.Interfaces;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Perform off-farm work.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manages labour supplied and income derived from an off-farm task")]
    [HelpUri(@"Content/Features/Activities/Labour/OffFarmWork.htm")]
    [Version(1, 0, 2, "Labour required and pricing now implement in LabourRequirement component and LabourPricing from Resources used.")]
    [Version(1, 0, 1, "")]
    public class LabourActivityOffFarm: CLEMActivityBase, IValidatableObject, IHandlesActivityCompanionModels
    {
        private FinanceType bankType;

        /// <summary>
        /// Gets or sets the account to pay into.
        /// </summary>
        [Description("Bank account to pay to")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(Finance) } })]
        public string BankAccountName { get; set; }

        /// <inheritdoc/>
        /// <param name="type">Provides the type value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            bankType = Resources.FindResourceType<Finance, FinanceType>(this, BankAccountName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }
            return null;
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            // days provided from labour set in the requests in the resourceRequestList
            // receive payment for labour if bank type exists
            if (bankType != null)
            {
                bankType.AddToResource(ResourceRequestList.Sum(a => a.Value), this, null, TransactionCategory);
                SetStatusSuccessOrPartial(ResourceRequestList.Where(a => a.ActivityModel is LabourRequirement).Where(a => a.Available < a.Provided).Any());
            }
        }

        #region validation
        /// <inheritdoc/>
        /// <param name="validationContext">Provides the validationContext value.</param>
        /// <returns>Provides the resulting value.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (bankType == null && Resources.FindResource<Finance>() != null)
            {
                Summary.WriteMessage(this, $"No bank account has been specified for [a={Name}]. No funds will be earned!", MessageType.Warning);
            }

            var labour = Structure.FindChildren<LabourRequirement>();
            // get check labour required
            if (labour == null)
            {
                yield return new ValidationResult($"[a={Name}] requires a [r=LabourRequirement] component to set the labour needed.\r\nThis activity will be ignored without this component.", ["Labour requirement"]);
            }

            // check pricing
            if (!Resources.FindResourceGroup<Labour>().PricingAvailable)
            {
                yield return new ValidationResult($"[a={Name}] requires a [r=LabourPricing] component to set the labour rates.\r\nThis activity will be ignored without this component.", ["Labour pricing"]);
            }
        }
        #endregion
    }
}
