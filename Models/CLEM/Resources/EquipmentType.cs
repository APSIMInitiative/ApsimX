using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a piece of equipment used on the farm.
    /// </summary>
    /// <remarks>
    /// NOTE: The use of equipment is not currently implemented in CLEM. While the resources is provided, no activities
    /// currently manage and work with equipment. This will be implemented in future versions of CLEM as projects
    /// require this functionality.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Equipment))]
    [Description("This resource represents a piece of equipment (e.g. Tractor, bore)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Equipment/Equipmenttype.htm")]
    public class EquipmentType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <inheritdoc/>
        [Description("Units (nominal)")]
        public string Units { get; set; } = "Items";

        /// <summary>
        /// Gets or sets the starting amount.
        /// </summary>
        [Description("Starting amount")]
        [Required, GreaterThanEqualValue(0)]
        public double StartingAmount { get; set; }

        /// <summary>
        /// Gets or sets the service interval.
        /// </summary>
        [Description("Servicing interval")]
        [Required, GreaterThanEqualValue(0)]
        public double ServiceInterval { get; set; }

        /// <summary>
        /// Gets or sets the odometer.
        /// </summary>
        [JsonIgnore]
        public double Odometer { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            Initialise();
        }

        /// <summary>
        /// Performs initialisation of the resource type.
        /// </summary>
        public void Initialise()
        {
            if (StartingAmount > 0)
            {
                AddToResource(StartingAmount, null, null, "Starting value");
            }
        }
    }
}

