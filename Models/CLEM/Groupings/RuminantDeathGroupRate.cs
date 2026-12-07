using Models.CLEM.Activities;
using Models.Core;
using System;
using System.Collections.Generic;
using Models.CLEM.Resources;
using System.ComponentModel.DataAnnotations;
using APSIM.Numerics;
using DocumentFormat.OpenXml.Wordprocessing;
using Models.CLEM.Interfaces;
using System.IO;
using System.Linq;
using Models.CLEM.Extras;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents contains a group of filters to identify individual ruminants for determining death by a specified rate.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityDeath))]
    [Description("Manages the death of specified ruminants based on annual mortality rate.")]
    [HelpUri(@"Content/Features/Filters/Groups/RuminantDeathGroupRate.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantDeathGroupRate : RuminantDeathGroup, IRuminantDeathGroup, IValidatableObject
    {
        /// <summary>Cached value used for events.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>
        /// Gets or sets a value specifying the determine whether parameters are specified or taken from other simulation parameters.
        /// </summary>
        [Description("Values to use")]
        [Required]
        public ParameterStyle Style { get; set; } = ParameterStyle.GetFromParameters;

        /// <summary>
        /// Gets or sets the annual mortality rate.
        /// </summary>
        [Description("Annual mortality rate")]
        [Required, GreaterThanValue(0), Proportion]
        [Core.Display(VisibleCallback = "VisibleCustomProperties")]
        public double Rate { get; set; } = 0.03;

        /// <summary>
        /// Provides determine if custom properties should be displayed to the user.
        /// </summary>
        /// <returns>True if the condition is met, otherwise false.</returns>
        public bool VisibleCustomProperties() => Style == ParameterStyle.Specify;
    
        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            Rate /= 365.0;
        }

        /// <inheritdoc/>
        public override List<Ruminant> DetermineDeaths(IEnumerable<Ruminant> individuals)
        {
            // convert mortality from annual to time-step.
            double mortalityRate = Rate * events.Interval;
            List<Ruminant> deaths = [];

            foreach (var ind in individuals)
            {
                if (Style == ParameterStyle.GetFromParameters)
                {
                    mortalityRate = ind.Parameters.FindBaseMortalityRate  * events.Interval;
                }

                //ToDo: fix so this is calculated to daily once elsewhere.
                //ToDo: check CD1 is daily rate

                if (MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), mortalityRate))
                {
                    ind.Died = true;
                    ind.SaleFlag = HerdChangeReason.DiedMortality;
                    deaths.Add(ind);
                }
            }
            return deaths;
        }

        #region validation

        /// <inheritdoc/>
        public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            if(Style == ParameterStyle.GetFromParameters)
            {
                // ensure parameters are available for all ruminant types
                foreach (var rumtype in Structure.FindAll<RuminantType>())
                {
                    if(rumtype.Parameters.GrowPF is null && rumtype.Parameters.Grow is null)
                    {
                        string[] memberNames = ["Cannot find mortality parameters"];
                        results.Add(new ValidationResult($"The [GetFromParameters] setting requires a [Parameters.GrowPF] or [Parameters.Grow] provided in [r={rumtype.Name}] for [a={Name}].{Environment.NewLine}Provide required breed parameters or use the [Specify] style", memberNames));
                    }
                }
            }
            return results;
        }
        #endregion
    }

    /// <summary>
    /// Represents method of providing parameters.
    /// </summary>
    public enum ParameterStyle
    {
        /// <summary>
        /// Get from current parameters.
        /// </summary>
        GetFromParameters,
        /// <summary>
        /// Specify the parameters needed.
        /// </summary>
        Specify
    }

}

