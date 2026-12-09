using Models.CLEM.Interfaces;
using Models.Core;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Display = Models.Core.DisplayAttribute;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Provides the general functionality for all filters.
    /// </summary> 
    [Serializable]
    public abstract class Filter : CLEMModel
    {
        /// <inheritdoc/>
        [JsonIgnore]
        public new IFilterGroup Parent
        {
            get => base.Parent as IFilterGroup;
            set => base.Parent = value;
        }

        /// <summary>
        /// The filter rule.
        /// </summary>
        public Func<IFilterable, bool> Rule { get; protected set; }

        /// <summary>
        /// Clears any rules created.
        /// </summary>
        public void ClearRule() { Rule = null; }

        /// <summary>
        /// Gets or sets a value specifying the filter operator.
        /// </summary>
        [Description("Operator")]
        [Required]
        [Display(Type = DisplayType.DropDown, Values = nameof(GetOperators), Order = 2)]
        [System.ComponentModel.DefaultValueAttribute(ExpressionType.Equal)]
        public ExpressionType Operator { get; set; }
        
        /// <summary>
        /// Provides available operators.
        /// </summary>
        /// <returns>The available filter operators.</returns>
        protected static object[] GetOperators() =>
        [
            ExpressionType.Equal,
            ExpressionType.NotEqual,
            ExpressionType.LessThan,
            ExpressionType.LessThanOrEqual,
            ExpressionType.GreaterThan,
            ExpressionType.GreaterThanOrEqual,
            ExpressionType.IsTrue,
            ExpressionType.IsFalse
        ];

        /// <summary>
        /// Converts the operator to a symbol.
        /// </summary>
        /// <returns>The operator represented as a symbol.</returns>
        public string OperatorToSymbol()
        {
            return Operator switch
            {
                ExpressionType.Equal => "=",
                ExpressionType.GreaterThan => ">",
                ExpressionType.GreaterThanOrEqual => ">=",
                ExpressionType.LessThan => "<",
                ExpressionType.LessThanOrEqual => "<=",
                ExpressionType.NotEqual => "!=",
                ExpressionType.IsTrue => "is",
                ExpressionType.IsFalse => "not",
                _ => Operator.ToString(),
            };
        }

        /// <summary>
        /// Determines whether the operator is a true or false test.
        /// </summary>
        /// <returns>True if the operator is a true or false test, otherwise false.</returns>
        public bool IsOperatorTrueFalseTest()
        {
            return Operator switch
            {
                ExpressionType.Equal or ExpressionType.NotEqual => (Value?.ToString().ToLower() == "true" | Value?.ToString().ToLower() == "false"),
                ExpressionType.IsTrue or ExpressionType.IsFalse => true,
                _ => false,
            };
        }

        /// <summary>
        /// Gets or sets the value to check for the filter.
        /// </summary>
        [Description("Value to compare")]
        [Display(Order = 3)]
        public object Value { get; set; }

        /// <summary>
        /// Gets the modified value to use.
        /// </summary>
        public virtual object ModifiedValueToUse
        {
            get { return Value; }
        }

        /// <summary>
        /// Takes the conditions set by the user and converts them to a logical test as a lambda expression.
        /// </summary>
        public abstract Func<T, bool> Compile<T>() where T:IFilterable;

        /// <summary>
        /// Initialises this filter.
        /// </summary>
        public abstract void Initialise();

        /// <summary>
        /// Builds rules for this filter.
        /// </summary>
        public abstract void BuildRule();
    }
}
