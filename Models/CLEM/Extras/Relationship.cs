using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using System.IO;
using System.Xml.Serialization;
using Models.CLEM.Resources;
using APSIM.Numerics;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides a relationship.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityPurchase))]
    [ValidParent(ParentType = typeof(RuminantActivityPredictiveStockingENSO))]
    [ValidParent(ParentType = typeof(PastureActivityManage))]
    [ValidParent(ParentType = typeof(Labour))]
    [ValidParent(ParentType = typeof(OtherAnimalsType))]
    [Description("Specifies a relationship to be used by supplying a series of x and y values.")]
    [Version(1, 0, 4, "Default 0,0 now applies")]
    [Version(1, 0, 3, "Graph of relationship displayed in Summary")]
    [Version(1, 0, 2, "Added RelationshipCalculationMethod to allow user to define fixed or linear solver")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Relationships/Relationship.htm")]
    public class Relationship : CLEMModel, IValidatableObject, IActivityCompanionModel
    {
        /// <summary>
        /// Gets or sets an identifier for this Relationship based on parent requirements.
        /// </summary>
        [Description("Relationship identifier")]
        [Core.Display(Type = DisplayType.DropDown, Values = "ParentSuppliedIdentifiers", VisibleCallback = "ParentSuppliedIdentifiersPresent")]
        public string Identifier { get; set; }

        /// <inheritdoc/>
        [XmlIgnore]
        public string Measure
        {
            get { return ""; }
            set {; }
        }

        /// <summary>
        /// Gets or sets the X values of the relationship.
        /// </summary>
        [Description("X values of relationship")]
        [Required]
        [System.ComponentModel.DefaultValue(new double[] { 0 })]
        public double[] XValues { get; set; }

        /// <summary>
        /// Gets or sets the Y values of the relationship.
        /// </summary>
        [Description("Y values of relationship")]
        [Required]
        [System.ComponentModel.DefaultValue(new double[] { 0 })]
        public double[] YValues { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the how to solve the relationship.
        /// </summary>
        [Description("Method for solving relationship")]
        [Required]
        public RelationshipCalculationMethod CalculationMethod { get; set; }

        /// <summary>
        /// Gets or sets the name of the X variable.
        /// </summary>
        [Description("Label for X variable")]
        public string NameOfXVariable { get; set; }

        /// <summary>
        /// Gets or sets the name of the Y variable.
        /// </summary>
        [Description("Label for Y variable")]
        public string NameOfYVariable { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public string TransactionCategory { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        /// <summary>
        /// Provides solve equation for Y given X.
        /// </summary>
        /// <param name="xValue">X value to solve Y.</param>
        /// <returns>Y value for given X.</returns>
        public double SolveY(double xValue)
        {
            if (MathUtilities.IsLessThanOrEqual(xValue, XValues[0]))
            {
                return YValues[0];
            }

            if (MathUtilities.IsGreaterThanOrEqual(xValue, XValues[^1]))
            {
                return YValues[^1];
            }

            int k = 0;
            for (int i = 0; i < XValues.Length; i++)
            {
                if (MathUtilities.IsLessThanOrEqual(xValue, XValues[i + 1]))
                {
                    k = i;
                    break;
                }
            }

            if (CalculationMethod == RelationshipCalculationMethod.Interpolation)
            {
                return YValues[k] + (YValues[k + 1] - YValues[k]) * (xValue - XValues[k]) / (XValues[k + 1] - XValues[k]);
            }
            else
            {
                return YValues[k + 1];
            }
        }

        /// <inheritdoc/>
        public void PrepareForTimestep()
        {
            return;
        }

        /// <inheritdoc/>
        public List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            return null;
        }

        /// <inheritdoc/>
        public void PerformTasksForTimestep(double argument = 0)
        {
            return;
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (XValues == null)
            {
                string[] memberNames = ["XValues"];
                yield return new ValidationResult("X values are required for relationship", memberNames);
            }
            if (YValues == null)
            {
                string[] memberNames = ["YValues"];
                yield return new ValidationResult("Y values are required for relationship", memberNames);
            }
            if (XValues.Length != YValues.Length)
            {
                string[] memberNames = ["XValues and YValues"];
                yield return new ValidationResult("The same number of X and Y values are required for relationship", memberNames);
            }
            if (XValues.Length == 0)
            {
                string[] memberNames = ["XValues"];
                yield return new ValidationResult("No data points were provided for relationship", memberNames);
            }
            if (XValues.Length < 2)
            {
                string[] memberNames = ["XValues"];
                yield return new ValidationResult("At least two data points are required for relationship", memberNames);
            }
        }
        #endregion
    }
}
