using Models.CLEM.Extras;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Represents specifies the restricted intake as a proportion of intake each month for individuals based on a list of filters.
    /// </summary> 
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Version(1, 0, 1, "")]
    public class FodderLimitsFilterGroup : FilterGroup<Ruminant>
    {
        /// <summary>
        /// Gets or sets the monthly values to supply selected individuals.
        /// </summary>
        [Description("Monthly proportion of intake that can come from each pool")]
        [ArrayItemCount(12)]
        public double[] PoolValues { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="FodderLimitsFilterGroup"/> class.
        /// </summary>
        public FodderLimitsFilterGroup()
        {
            PoolValues = new double[12];
        }

        /// <summary>
        /// Gets or sets a value specifying whether strict limits are set, or an individual can continue eating if food is available.
        /// </summary>
        public bool StrictLimits { get; set; }
    }
}
