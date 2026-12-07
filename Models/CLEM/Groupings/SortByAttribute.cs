using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Groupings
{
    ///<summary>
    /// Provides sorting of individuals provided based on Attribute value.
    ///</summary> 
    [Serializable]
    [ViewName("UserInterface.Views.GridView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(IFilterGroup))]
    [Description("Defines a sort order using the Attribute details of the individual")]
    [Version(1, 0, 0, "")]
    [HelpUri(@"Content/Features/Filters/SortByAttribute.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class SortByAttribute : CLEMModel, ISort
    {
        /// <summary>
        /// Gets or sets the name of the attribute to sort by.
        /// </summary>
        [Description("Attribute tag")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Attribute tag must be provided")]
        public string AttributeTag { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style used to assess the attribute.
        /// </summary>
        [Description("Assessment style")]
        [Required]
        public AttributeFilterStyle FilterStyle { get; set; }

        /// <inheritdoc/>
        [Description("Sort direction")]
        public System.ComponentModel.ListSortDirection SortDirection { get; set; } = System.ComponentModel.ListSortDirection.Ascending;

        /// <summary>
        /// Gets or sets the value to sort by if the attribute is missing.
        /// </summary>
        [Description("Value used when attribute missing")]
        [Required(AllowEmptyStrings = false)]
        public string MissingAttributeValue { get; set; }

        /// <inheritdoc/>
        public object OrderRule<T>(T t)
        {
            if (t is IAttributable attributable)
            {
                if (FilterStyle == AttributeFilterStyle.Exists)
                {
                    bool exists = attributable.Attributes.Exists(AttributeTag);
                    return Convert.ToInt32(exists);
                }
                else
                {
                    IndividualAttributeList indAttList = attributable.Attributes;
                    bool exists = indAttList.AttributesPresent && indAttList.Exists(AttributeTag);
                    if (exists)
                    {
                        return indAttList.GetValue(AttributeTag).StoredValue;
                    }
                    else
                        return indAttList.GetValue(AttributeTag) switch
                        {
                            IndividualAttribute _ => float.Parse(MissingAttributeValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture),
                            _ => null,
                        };
                }
            }
            return 0;
        }
    }
}
