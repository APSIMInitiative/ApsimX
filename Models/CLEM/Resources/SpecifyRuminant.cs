using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a component to specify the details of a ruminant to be used for actions such as purchasing.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityPredictiveStockingENSO))]
    [ValidParent(ParentType = typeof(RuminantActivityPurchase))]
    [ValidParent(ParentType = typeof(RuminantActivityManage))]
    [Description("Specify the details of a individual ruminant to be used by an activity")]
    [HelpUri(@"Content/Resources/Ruminanta/SpecifyRuminant.htm")]
    [Version(1, 0, 1, "Includes attribute specification")]
    public class SpecifyRuminant : CLEMModel, IValidatableObject
    {
        /// <summary>The resources holder component.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>The CLEMEvents component.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>The ruminant type component being used.</summary>
        private RuminantType ruminantType;

        /// <summary>
        /// Gets or sets the name of the ruminant type for this specification.
        /// </summary>
        [Description("Type of Ruminant")]
        [Models.Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(RuminantHerd) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Ruminant type required")]
        public string RuminantTypeName { get; set; }

        /// <summary>
        /// Gets or sets the proportion of individuals of this type.
        /// </summary>
        [System.ComponentModel.DefaultValueAttribute(1)]
        [Description("Proportion of this specification")]
        [Required, GreaterThanValue(0), Proportion]
        public double Proportion { get; set; }

        /// <summary>
        /// Gets the first type Cohort provided as child of this component.
        /// </summary>
        [JsonIgnore]
        public RuminantTypeCohort Details { get; private set; }

        /// <summary>
        /// Gets an example individual for checking against filters.
        /// </summary>
        [JsonIgnore]
        public Ruminant ExampleIndividual { get; private set; }

        /// <summary>
        /// Gets the ruminant type for this specified ruminant.
        /// </summary>
        public RuminantType BreedType { get { return ruminantType; } }

        /// <summary>
        /// Gets a value indicating whether a warning about set weight occurred.
        /// </summary>
        [JsonIgnore]
        public bool WeightWarningOccurred { get; private set; } = false;

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            Details = Structure.FindChildren<RuminantTypeCohort>().FirstOrDefault();
            ruminantType = resources.FindResourceType<RuminantHerd, RuminantType>(Parent as CLEMModel, RuminantTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

            if (Details is not null && ruminantType.Parameters.General is not null)
            {
                // create example ruminant
                Details.Number = 1;
                ExampleIndividual = Details.CreateIndividuals(1, null, events.Clock.Today, BreedType, false).FirstOrDefault();
            }
        }

        #region validation
        /// <inheritdoc/>>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // check that this model contains children RuminantDestockGroups with filters
            // check that this activity contains at least one RuminantGroup with Destock reason (filters optional as someone might want to include entire herd)
            if (ruminantType is null)
            {
                yield return new ValidationResult("An invalid [r=RuminantType] was specified", ["Ruminant type"]);
            }

            if (Structure.FindChildren<RuminantTypeCohort>().Count() != 1)
            {
                yield return new ValidationResult("A single [r=RuminantTypeCohort] must be present under each [f=SpecifyRuminant] component", ["Specify ruminant"]);
            }

            // bubble through to check status of any cohorts as children of in SepcifyRuminant
            foreach (RuminantTypeCohort cohort in Structure.FindChildren<RuminantTypeCohort>())
            {
                foreach (var val in cohort.Validate(validationContext))
                {
                    yield return val;
                }
            }


        }
        #endregion

    }
}

