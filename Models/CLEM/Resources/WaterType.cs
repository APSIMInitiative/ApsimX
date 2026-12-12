using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a type of water store or provider.
    /// </summary>
    /// <remarks>
    ///
    /// <para>This could represent water stores e.g. tap, bore, tank, dam.</para>
    ///
    /// <para>/// NOTE: The use of water is not currently implemented in CLEM. While the resources is provided, no
    /// Activities currently manage and work with water sources. This will be implemented in future versions of
    /// CLEM as projects require this functionality.</para>
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(WaterStore))]
    [Description("This resource represents a water store (e.g. dam, bore, tank)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Water/WaterStoreType.htm")]
    public class WaterType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType
    {
        /// <summary>
        /// Gets or sets the unit type.
        /// </summary>
        [Description("Units (nominal)")]
        public string Units { get; set; }

        /// <summary>
        /// Gets or sets the starting amount.
        /// </summary>
        [Description("Starting amount")]
        [Required]
        public double StartingAmount { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            if (StartingAmount > 0)
                AddToResource(StartingAmount, null, null, "Starting value");
        }
    }
}

