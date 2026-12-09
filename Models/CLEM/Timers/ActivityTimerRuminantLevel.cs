using Models.CLEM.Extras;
using MathNet.Numerics.Statistics;
using Models.CLEM.Activities;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Provides a timer based on the number of, or summarised value of a property, for selected ruminants.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMRuminantActivityBase))]
    [Description("This activity timer is is based on whether the size or value of individual property is within a specified range for the herd.")]
    [HelpUri(@"Content/Features/Timers/HerdLevel.htm")]
    [Version(1, 0, 1, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ActivityTimerRuminantLevel : CLEMModel, IActivityTimer, IActivityPerformedNotifier
    {
        /// <summary>
        /// Clock used to access the current simulation date.
        /// </summary>
        [Link] readonly IClock clock = null;

        /// <summary>
        /// Ruminant amount at first check.
        /// </summary>
        double amountAtFirstCheck;

        /// <summary>
        /// Last date checked by the timer.
        /// </summary>
        DateTime checkDate = DateTime.Now;

        /// <summary>Unique ruminant individuals included in checks.</summary>
        private IEnumerable<Ruminant> uniqueIndividuals;

        /// <summary>Ruminant filter groups applied to the timer.</summary>
        private IEnumerable<RuminantGroup> filterGroups = [];

        /// <summary>Parent ruminant activity.</summary>
        private CLEMRuminantActivityBase parentRuminantBase = null;

        /// <summary>Property metadata used for timer calculations.</summary>
        [NonSerialized]
        private PropertyInfo propertyInfo = null;

        /// <summary>
        /// Gets or sets a value specifying the style of this ruminant timer.
        /// </summary>
        [Description("Style of timer")]
        [Required]
        public ActivityTimerRuminantLevelStyle TimerStyle { get; set; }

        /// <summary>
        /// Gets or sets the name of the property to use.
        /// </summary>
        [Description("Ruminant property to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetParameters), VisibleCallback = nameof(PropertyNameNeeded))]
        public string RuminantProperty { get; set; }

        /// <summary>
        /// Gets or sets a value indicating the operator to filter with.
        /// </summary>
        [Description("Operator to use for filtering")]
        [Required]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetOperators))]
        public ExpressionType Operator { get; set; }

        /// <summary>Gets the operators available for filtering.</summary>
        /// <returns>The available comparison operators.</returns>
        private static object[] GetOperators() =>
        [
            ExpressionType.Equal,
            ExpressionType.NotEqual,
            ExpressionType.LessThan,
            ExpressionType.LessThanOrEqual,
            ExpressionType.GreaterThan,
            ExpressionType.GreaterThanOrEqual
        ];

        /// <summary>
        /// Gets or sets the amount.
        /// </summary>
        [Description("Amount")]
        public double Amount { get; set; }

        /// <summary>
        /// Determines whether a property name is needed from the user.
        /// </summary>
        /// <returns>True if a property name is needed, otherwise false.</returns>
        public bool PropertyNameNeeded() => TimerStyle != ActivityTimerRuminantLevelStyle.NumberOfIndividuals;

        /// <summary>Provides the available ruminant numeric property names for timer selection.</summary>
        /// <returns>The ordered set of ruminant property names that can be used by this timer.</returns>
        private static IEnumerable<string> GetParameters() => typeof(Ruminant).GetProperties().Where(a => a.PropertyType == typeof(double) || a.PropertyType == typeof(int)).Select(a => a.Name).OrderBy(k => k);

        /// <summary>
        /// Notify CLEM that this activity was performed.
        /// </summary>
        public event EventHandler ActivityPerformed;

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for initialising timer resource links and evaluation state.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            parentRuminantBase = Parent as CLEMRuminantActivityBase;
            if (parentRuminantBase is null)
            {
                string warn = $"The timer [a={NameWithParent}] must be placed below an activity that supports ruminant handling [CLEMRuminantActivityBase]";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
            }

            // get list of filters
            filterGroups = Structure.FindChildren<RuminantGroup>();
            if (!filterGroups.Any())
            {
                string warn = $"The timer [a={NameWithParent}] requires at least one [f=RuminantGroup] placed below to identify individuals to consider";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
            }

            // get property method if required
            if (TimerStyle != ActivityTimerRuminantLevelStyle.NumberOfIndividuals)
            {
                if ((RuminantProperty ?? "") != "")
                {
                    propertyInfo = typeof(Ruminant).GetProperty(RuminantProperty);
                }

                if ((RuminantProperty ?? "") == "" || propertyInfo is null)
                {
                    string warn = $"A Ruminant property must be provided in [a={NameWithParent}] for style [{TimerStyle}]";
                    Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                }
            }
        }

        /// <inheritdoc/>
        public bool ActivityDue
        {
            get
            {
                if (clock.Today != checkDate)
                {
                    // filter based on all filter groups
                    uniqueIndividuals = CLEMRuminantActivityBase.GetUniqueIndividuals<Ruminant>(filterGroups, parentRuminantBase.CurrentHerd(), Structure);

                    if (TimerStyle == ActivityTimerRuminantLevelStyle.NumberOfIndividuals)
                    {
                        amountAtFirstCheck = uniqueIndividuals.Count();
                    }
                    else
                    {
                        var individualProperty = uniqueIndividuals.Select(a => Convert.ToDouble(propertyInfo.GetValue(a)));
                        amountAtFirstCheck = TimerStyle switch
                        {
                            ActivityTimerRuminantLevelStyle.SumOfProperty => individualProperty.Sum(),
                            ActivityTimerRuminantLevelStyle.MeanOfProperty => individualProperty.Mean(),
                            ActivityTimerRuminantLevelStyle.MinimumOfProperty => individualProperty.Min(),
                            ActivityTimerRuminantLevelStyle.MaximumOfProperty => individualProperty.Max(),
                            _ => 0,
                        };
                    }
                    checkDate = clock.Today;
                }

                bool due = false;
                switch (Operator)
                {
                    case ExpressionType.Equal:
                        due = (amountAtFirstCheck == Amount);
                        break;
                    case ExpressionType.NotEqual:
                        due = (amountAtFirstCheck != Amount);
                        break;
                    case ExpressionType.LessThan:
                        due = (amountAtFirstCheck < Amount);
                        break;
                    case ExpressionType.LessThanOrEqual:
                        due = (amountAtFirstCheck <= Amount);
                        break;
                    case ExpressionType.GreaterThan:
                        due = (amountAtFirstCheck > Amount);
                        break;
                    case ExpressionType.GreaterThanOrEqual:
                        due = (amountAtFirstCheck >= Amount);
                        break;
                    default:
                        break;
                }

                return due;
            }
        }

        ///<inheritdoc/>
        public string StatusMessage { get; set; }

        /// <inheritdoc/>
        public bool Check(DateTime dateToCheck)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual void OnActivityPerformed(EventArgs e)
        {
            ActivityPerformed?.Invoke(this, e);
        }
    }
}


