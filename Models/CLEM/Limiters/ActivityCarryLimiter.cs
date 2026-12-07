using Models.CLEM.Extras;
using APSIM.Core;
using Models.CLEM.Activities;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.IO;
using System.Linq;

namespace Models.CLEM.Limiters
{
    /// <summary>
    /// Provides limits to the total that can be carried across a range of activities.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [Description("This carry limiter will limit the amount that can be carried for all activities located at or below the UI level it is placed.")]
    [HelpUri(@"Content/Features/Limiters/CutAndCarryLimiter.htm")]
    [Version(1, 0, 1, "")]
    public class ActivityCarryLimiter : CLEMModel
    {
        /// <summary>Current amount used this month value.</summary>
        private double amountUsedThisMonth = 0;

        /// <summary>
        /// Gets or sets the monthly weight limit (kg/day).
        /// </summary>
        [Description("Monthly weight limit (kg/day)")]
        [ArrayItemCount(12)]
        [Units("kg/day")]
        public double[] WeightLimitPerDay { get; set; }

        /// <summary>
        /// Adds an amount of cut and carry.
        /// </summary>
        /// <param name="weight">The amount carried.</param>
        public void AddWeightCarried(double weight)
        {
            amountUsedThisMonth += weight;
        }

        /// <summary>
        /// Provides the amount still available.
        /// </summary>
        /// <param name="month">Index of the month (1-12).</param>
        /// <returns>The amount still available.</returns>
        public double GetAmountAvailable(int month)
        {
            return (WeightLimitPerDay[month - 1] * 30.4) - amountUsedThisMonth;
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            amountUsedThisMonth = 0;
        }

        /// <summary>
        /// Locates a <c href="ActivityCarryLimiter">ActivityCarryLimiter</c> from a specified component.
        /// </summary>
        /// <param name="model">Model looking for limiter.</param>
        /// <param name="structure">Structure instance.</param>
        /// <returns>The located <see cref="ActivityCarryLimiter"/> instance, or null if not found.</returns>
        public static ActivityCarryLimiter Locate(IModel model, IStructure structure)
        {
            ActivityCarryLimiter limiterFound = structure.FindChildren<ActivityCarryLimiter>(relativeTo: model as INodeModel).Cast<ActivityCarryLimiter>().FirstOrDefault();
            if (limiterFound == null)
            {
                if (model.Parent.GetType().IsSubclassOf(typeof(CLEMActivityBase)) || model.Parent.GetType() == typeof(ActivitiesHolder))
                {
                    limiterFound = ActivityCarryLimiter.Locate(model.Parent, structure);
                }
            }
            return limiterFound;
        }
    }
}


