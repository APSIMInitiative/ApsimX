using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using Display = Models.Core.DisplayAttribute;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Provides sorting of individuals based on the value of a property or method.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(IFilterGroup))]
    [Description("Defines a sort order using the value of a property or method of the individual")]
    [Version(1, 0, 0, "")]
    [HelpUri(@"Content/Features/Filters/SortByProperty.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SortByProperty : CLEMModel, ISort
    {
        /// <summary>Provides the property names available from the parent filter group.</summary>
        /// <returns>Provides the available property names.</returns>
        private IEnumerable<string> GetParameters() => Parent?.GetParameterNames().OrderBy(k => k);

        /// <inheritdoc/>
        [JsonIgnore]
        public new IFilterGroup Parent
        {
            get => base.Parent as IFilterGroup;
            set => base.Parent = value;
        }

        /// <summary>
        /// Gets or sets the name of the property to sort by.
        /// </summary>
        [Description("Property or method to use")]
        [Required]
        [Display(Type = DisplayType.DropDown, Values = nameof(GetParameters))]
        public string PropertyOfIndividual { get; set; }

        /// <inheritdoc/>
        [Description("Sort direction")]
        public System.ComponentModel.ListSortDirection SortDirection { get; set; } = System.ComponentModel.ListSortDirection.Ascending;

        /// <inheritdoc/>
        public object OrderRule<T>(T t) => Parent.GetPropertyValue(PropertyOfIndividual, t);
    }
}
