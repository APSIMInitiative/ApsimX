using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.IO;
using APSIM.Numerics;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides the tracking of a value based on an associated <c href="Relationship"/> of change in value
    /// Y for a given X.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Relationship))]
    [Description("Track a bound running value based on a relationship where Y represents the change in this value for a given X")]
    [Version(1, 0, 1, "This component replaces the depreciated RelationshipTracker and is placed below a Relationship")]
    [HelpUri(@"Content/Features/Relationships/RelationshipRunningValue.htm")]
    public class RelationshipRunningValue: CLEMModel, IValidatableObject
    {
        /// <summary>
        /// Gets or sets the current value.
        /// </summary>
        [JsonIgnore]
        public double Value { get; set; }

        /// <summary>
        /// Gets or sets the initial value of Running value that can be modified by this relationship Modify() during the simulation.
        /// </summary>
        [Description("Initial running value")]
        [Required]
        public double StartingValue { get; set; }

        /// <summary>
        /// Gets or sets the minimum value possible.
        /// </summary>
        [Description("Minimum running value possible")]
        [Required]
        public double Minimum { get; set; }

        /// <summary>
        /// Gets or sets the maximum value possible.
        /// </summary>
        [Description("Maximum running value possible")]
        [Required, GreaterThanEqual("Minimum", ErrorMessage = "Maximum value must be greater than or equal to minimum value")]
        public double Maximum { get; set; }

        /// <summary>
        /// Modifies the current value by Y calculated from X.
        /// </summary>
        /// <param name="x">X value.</param>
        public void Modify(double x)
        {
            Value += (this.Parent as Relationship).SolveY(x);
            Value = Math.Min(Value, Maximum);
            Value = Math.Max(Value, Minimum);
        }

        /// <summary>
        /// Calculates a new value using Y calculated from X.
        /// </summary>
        /// <param name="x">X value.</param>
        public void Calculate(double x)
        {
            Value = (this.Parent as Relationship).SolveY(x);
            Value = Math.Min(Value, Maximum);
            Value = Math.Max(Value, Minimum);
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            Value = StartingValue;
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MathUtilities.IsLessThan(Maximum, Minimum))
            {
                yield return new ValidationResult("The maximum running value must be greater than the Minimum value", ["Maximum"]);
            }
        }

        #endregion
    }
}


