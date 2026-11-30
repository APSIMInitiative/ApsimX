using APSIM.Numerics;
using Models.CLEM.Extras;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Activities
{
    /// <summary>Performs payment of income.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Define an income source and arrange payment")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Finances/Income.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class FinanceActivityIncome : CLEMActivityBase
    {
        private FinanceType bankAccount;

        /// <summary>
        /// Gets or sets the amount earned.
        /// </summary>
        [Description("Amount earned")]
        [Required, GreaterThanValue(0)]
        public double Amount { get; set; }

        /// <summary>
        /// Gets or sets the account to pay into.
        /// </summary>
        [Description("Account to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(Finance) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Account to use required")]
        public string AccountName { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            bankAccount = Resources.FindResourceType<Finance, FinanceType>(this, AccountName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.ReportErrorAndStop);
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (MathUtilities.IsPositive(Amount))
            {
                bankAccount.AddToResource(Amount, this, null, TransactionCategory);
                SetStatusSuccessOrPartial();
            }
        }
    }
}
