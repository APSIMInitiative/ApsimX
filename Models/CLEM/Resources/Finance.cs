using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="FinanceType"/> instances available on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all finance types (bank accounts) in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Finance/Finance.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class Finance : ResourceBaseWithTransactions
    {
        /// <summary>
        /// A link to the Clock component.
        /// </summary>
        [Link]
        readonly IClock Clock = null;

        /// <summary>
        /// Gets or sets the name of the currency used.
        /// </summary>
        [Description("Name of currency")]
        public string CurrencyName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the month of the start of financial year.
        /// </summary>
        [Description("Start of financial year")]
        [System.ComponentModel.DefaultValueAttribute(7)]
        [Required, Month]
        public MonthsOfYear FirstMonthOfFinancialYear { get; set; }

        /// <summary>
        /// Gets the financial year from current date.
        /// </summary>
        /// <returns>The financial year.</returns>
        public int FinancialYear
        {
            get
            {
                if (Clock.Today.Month < (int)FirstMonthOfFinancialYear)
                {
                    return Clock.Today.Year - 1;
                }
                else
                {
                    return Clock.Today.Year;
                }
            }
        }
    }
}
