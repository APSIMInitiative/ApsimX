using Models.Core;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using System.IO;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides resource transmutation to automatically convert the current resource (A) from any other resource (B)
    /// when in deficit.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(IResourceType))]
    [Description("Define a Transmutation to automatically convert the current resource (A) from any other resource (B) when in deficit")]
    [Version(2, 0, 1, "Full reworking of transmute resource (B) to shortfall resource (A)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Transmutation/Transmutation.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class Transmutation: CLEMModel, IValidatableObject
    {
        /// <summary>
        /// Gets the resource in shortfall (A).
        /// </summary>
        [Description("Resource in shortfall (A)")]
        [Core.Display(Type = DisplayType.FieldName)]
        public string ResourceInShortfall { get { return (Parent as CLEMModel).NameWithParent; } private set {; } }

        /// <summary>
        /// Gets or sets the amount of resource in shortfall per transmutation packet.
        /// </summary>
        [Description("Transmutation packet size (amount of A)")]
        [Required, GreaterThanValue(0)]
        public double TransmutationPacketSize { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether enforce transmutation in whole packets.
        /// </summary>
        [Description("Use whole packets")]
        public bool UseWholePackets { get; set; }

        /// <summary>
        /// Gets or sets the label to assign each transaction created by this activity in ledgers.
        /// </summary>
        [Description("Category for transactions")]
        [Category("Simulation", "Reporting")]
        [Models.Core.Display(Order = 500)]
        public string TransactionCategory { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="Transmutation"/> class with the specified parameters.
        /// </summary>
        public Transmutation()
        {
            TransactionCategory = "Transmutation";
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Structure.FindChildren<ITransmute>().Where(a => (a as IModel).Enabled).Any())
            {
                yield return new ValidationResult("No transmute components provided under this transmutation", ["Transmutes"]);
            }
        }
        #endregion
    }
}
