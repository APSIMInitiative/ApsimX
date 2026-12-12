using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Models.Storage;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using APSIM.Core;

namespace Models.CLEM
{
    /// <summary>
    /// Represents a CLEM Zone component acting as a Market.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Simulation))]
    [Description("A shared market place for CLEM farms")]
    [HelpUri(@"Content/Features/Market.htm")]
    [Version(1, 0, 2, "Tested and functioning for targeted feeding including transmutations but still needs movement of goods to market.")]
    [Version(1, 0, 1, "Early implementation of market place for multi-farm simulations. This is a major addition and is not checked for full functionality.")]
    public class Market : Zone, IValidatableObject, ICLEMUI, IScopedModel, IStructureDependency
    {
        /// <summary>Gets or sets the structure instance supplied by APSIM.core.</summary>
        [field: NonSerialized]
        [JsonIgnore]
        public new IStructure Structure { get; set; }

        /// <summary>Represents the Summary component.</summary>
        [Link]
        private readonly Summary summary = null;
        
        /// <summary>Represents the Simulation component.</summary>
        [Link]
        private readonly Simulation simulation = null;
        
        /// <summary>Represents the DataStore component.</summary>
        [Link]
        private readonly DataStore dataStore = null;

        /// <summary>Cached value used for resources.</summary>
        private ResourcesHolder resources;

        /// <summary>Gets or sets the area of the zone.</summary>
        /// <value>The area.</value>
        [JsonIgnore]
        public new double Area { get; set; }

        /// <summary>Gets or sets the slope.</summary>
        /// <value>The slope.</value>
        [JsonIgnore]
        public new double Slope { get; set; }

        /// <summary>
        /// Gets or sets the aspect angle not used in CLEM.
        /// </summary>
        [JsonIgnore]
        public new double AspectAngle { get; set; }

        /// <summary>Gets or sets the local altitude (meters above sea level).</summary>
        [JsonIgnore]
        public new double Altitude { get; set; } = 50;

        /// <inheritdoc/>
        [JsonIgnore]
        public string SelectedTab { get; set; }

        /// <summary>
        /// Gets the resourceHolder for the market.
        /// </summary>
        public ResourcesHolder Resources
        {
            get
            {
                if (resources == null)
                {
                    resources = Structure.FindChildren<ResourcesHolder>().FirstOrDefault();
                }

                return resources;
            }
        }

        /// <summary>Cached value used for bank account.</summary>
        private FinanceType bankAccount;
        
        /// <summary>
        /// Gets the default (first) bank account for the market.
        /// </summary>
        public FinanceType BankAccount
        {
            get
            {
                if (bankAccount == null)
                {
                    var finance = Resources.FindResourceGroup<Finance>();
                    if (finance != null)
                    {
                        bankAccount = Structure.FindChildren<FinanceType>(relativeTo: finance).FirstOrDefault();
                    }
                }
                return bankAccount;
            }
        }

        /// <summary>An event handler responding to <c>CLEMValidate</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMValidate")]
        private void OnCLEMValidate(object sender, EventArgs e)
        {
            // validation is performed here
            // see ZoneCLEM OnCLEMValidate for more details
            CLEMEvents events = Structure.Find<CLEMEvents>();

            if (!ZoneCLEM.Validate(this, "", this, summary, events))
            {
                ZoneCLEM.ReportInvalidParameters(this, dataStore, summary, simulation.Name);
            }
        }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnCLEMInitialise(object sender, EventArgs e)
        {
            // The tests of model associations (Attribute) now fire in Commencing and this section is designed to fire errors if issues found prior to any resource or activity initialisation.
            ZoneCLEM.ReportInvalidParameters(this, dataStore, summary, simulation.Name);
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // check that one resources and on activities are present.
            int holderCount = Structure.FindChildren<ResourcesHolder>().Count();
            if (holderCount == 0)
            {
                string[] memberNames = ["CLEM.Resources"];
                yield return new ValidationResult("A market place must contain a Resources Holder to manage resources", memberNames);
            }
            if (holderCount > 1)
            {
                string[] memberNames = ["CLEM.Resources"];
                yield return new ValidationResult("A market place must contain only one (1) Resources Holder to manage resources", memberNames);
            }
            holderCount = Structure.FindChildren<ActivitiesHolder>().Count();
            if (holderCount > 1)
            {
                string[] memberNames = ["CLEM.Activities"];
                yield return new ValidationResult("A market place must contain only one (1) Activities Holder to manage activities", memberNames);
            }
            // only one market
            holderCount = Structure.FindChildren<Market>(relativeTo: Structure.FindParent<Simulation>(recurse: true)).Count();
            if (holderCount > 1)
            {
                string[] memberNames = ["CLEM.Markets"];
                yield return new ValidationResult("Only one [m=Market] place is allowed in a CLEM [Simulation]", memberNames);
            }
        }
        #endregion
    }
}


