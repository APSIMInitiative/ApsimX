using Models.CLEM.Extras;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="LabourType"/> instances representing people
    /// providing labour available on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all labour types (people) in the simulation")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Labour/Labour.htm")]
    public class Labour : ResourceBaseWithTransactions, IValidatableObject, IHandlesActivityCompanionModels
    {
        /// <summary>A link to the <c>CLEMEvents</c> component.</summary>
        [Link]
        private readonly CLEMEvents events = null;

        /// <summary>A list of warnings for multiple entries.</summary>
        private readonly List<string> warningsMultipleEntry = [];
        
        /// <summary>A list of warnings for not found entries.</summary>
        private readonly List<string> warningsNotFound = [];
        
        /// <summary>A relationship representing the adult equivalent value.</summary>
        private Relationship adultEquivalentRelationship = null;
        
        /// <summary>A list of labour availability.</summary>
        private LabourAvailabilityList availabilityList;

        /// <summary>
        /// Gets or sets the <see cref="LabourType"/> instances currently available.
        /// </summary>
        [JsonIgnore]
        public List<LabourType> Items { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to use cohorts for all analysis or use individuals.
        /// </summary>
        [Description("Maintain cohorts")]
        [System.ComponentModel.DefaultValueAttribute(false)]
        [Required]
        public bool UseCohorts { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether allows individuals to age.
        /// </summary>
        [Description("Allow individuals to age")]
        [Required]
        public bool AllowAgeing { get; set; }

        /// <summary>
        /// A link to a <c href="LabourPricing">LabourPricing</c> component representing the current pay rate for
        /// labour.
        /// </summary>
        [JsonIgnore]
        public LabourPricing PayList;

        /// <summary>
        /// Gets a value indicating whether a price schedule has been provided.
        /// </summary>
        /// <returns>True if a price schedule is available, otherwise false.</returns>
        public bool PricingAvailable { get { return (PayList != null); } }


        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            availabilityList = Structure.FindChildren<LabourAvailabilityList>().FirstOrDefault();
        }

        /// <summary>
        /// Calculates the total dietary intake by metric.
        /// </summary>
        /// <param name="metric">Metric to use.</param>
        /// <param name="includeHiredLabour">A value specifying whether to include hired labour in calculations.</param>
        /// <param name="reportPerAE">A value specifying whether to report result as per Adult Equivalent.</param>
        /// <returns>Amount eaten.</returns>
        public double GetDietaryValue(string metric, bool includeHiredLabour, bool reportPerAE)
        {
            double value = 0;
            foreach (LabourType ind in Items.Where(a => includeHiredLabour | (a.IsHired == false)))
            {
                value += ind.GetDietDetails(metric);
            }
            return value / (reportPerAE ? AdultEquivalents(includeHiredLabour) : 1);
        }

        /// <summary>
        /// Calculates the daily total dietary intake by metric.
        /// </summary>
        /// <param name="metric">Metric to use.</param>
        /// <param name="includeHiredLabour">A value specifying whether to include hired labour in calculations.</param>
        /// <param name="reportPerAE">A value specifying whether to report result as per Adult Equivalent.</param>
        /// <returns>Amount eaten per day.</returns>
        public double GetDailyDietaryValue(string metric, bool includeHiredLabour, bool reportPerAE)
        {
            //ToDo: check updates for time-steps less than monthy
            return GetDietaryValue(metric, includeHiredLabour, reportPerAE) / events.Interval;
        }

        /// <inheritdoc/>
        public LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "Relationship" => new LabelsForCompanionModels(
                                        identifiers: ["Adult equivalent"],
                                        measures: []
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Add warning if no individuals defined
            if (Structure.FindChildren<LabourType>().Any() && Structure.FindChildren<LabourType>().Cast<LabourType>().Sum(a => a.Individuals) == 0)
            {
                string warningString = "No individuals have been set in any [r=LabourType]\r\nAdd individuals or consider removing or disabling [r=Labour]";
                if (!warningsNotFound.Contains(warningString))
                {
                    warningsNotFound.Add(warningString);
                    Summary.WriteMessage(this, warningString, MessageType.Warning);
                }
            }
            return null;
        }

        #endregion

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        private new void OnSimulationCommencing(object sender, EventArgs e)
        {
            // locate AE relationship
            adultEquivalentRelationship = Structure.FindChildren<Relationship>().FirstOrDefault(a => a.Identifier == "Adult equivalent");

            Items = [];
            foreach (LabourType labourChildModel in Structure.FindChildren<LabourType>())
            {
                //IndividualAttribute att = new() { StoredValue = labourChildModel.Name };
                if (UseCohorts | labourChildModel.Individuals <= 1)
                {
                    Items.Add(CreateNewLabour(labourChildModel));
                }
                else
                {
                    for (int i = 1; i <= labourChildModel.Individuals; i++)
                    {
                        Items.Add(CreateNewLabour(labourChildModel, i));
                    }
                }
            }
            // clone pricelist so model can modify if needed and not affect initial parameterisation
            if (Structure.FindChildren<LabourPricing>().Any())
            {
                PayList = Apsim.Clone(Structure.FindChildren<LabourPricing>().FirstOrDefault());
                foreach (LabourPriceGroup item in Structure.FindChildren<LabourPriceGroup>(relativeTo: PayList))
                {
                    item.InitialiseFilters();
                }
            }
        }

        /// <summary>Provides a clone of a child labour type.</summary>
        /// <param name="labourType">The labour type to use.</param>
        /// <param name="individualIndex">Optional individual index to specify multiple individual.</param>
        /// <returns>The <see cref="LabourType"/> value.</returns>
        private LabourType CreateNewLabour(LabourType labourType, int? individualIndex = null)
        {
            IndividualAttribute att = new() { StoredValue = labourType.Name };
            LabourType newLabourType = labourType.Clone() as LabourType;
            if (individualIndex is not null)
            {
                newLabourType.Individuals = 1;
                newLabourType.Name = $"{labourType.Name}_{individualIndex}";
            }
            newLabourType.Parent = this;
            newLabourType.SetParentResourceBaseWithTransactions(this);
            newLabourType.Attributes.Add("Cohort", att);
            newLabourType.TransactionOccurred += Resource_TransactionOccurred;
            return newLabourType;
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Completed")]
        private new void OnSimulationCompleted(object sender, EventArgs e)
        {
            foreach (LabourType childModel in Structure.FindChildren<LabourType>())
            {
                childModel.TransactionOccurred -= Resource_TransactionOccurred;
            }

            Items?.Clear();
            Items = null;
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
        {
            foreach (LabourType item in Items)
            {
                // ToDo: refactor aging now that age is tracked in days for custom time steps.
                //if (AllowAgeing)
                //{
                //    if (adultEquivalentRelationship != null)
                //    {
                //        item.SetAdultEquivalent(adultEquivalentRelationship);
                //    }
                //}

                item.AvailabilityLimiter = 1.0;
                CheckAssignLabourAvailability(item);
                item.DietaryComponentList?.Clear();

                // reset check and take labour trackers for last activity to avoid between month carryover
                for (int i = 0; i < 2; i++)
                {
                    item.LastActivityLabour[i] = 0;
                    item.LastActivityRequestID[i] = new Guid();
                }
            }
            // A LabourActivityPayHired may take place after this in CLEMStartOfTimeStep to limit availability
        }

        /// <summary>An event handler responding to <c>CLEMUpdateLabourAvailability</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMUpdateLabourAvailability")]
        private void OnCLEMUpdateLabourAvailability(object sender, EventArgs e)
        {
            foreach (LabourType item in Items)
            {
                // set available days from availability item
                item.SetAvailableDays(Math.Min(events.Interval, events.Interval));
            }
        }

        /// <summary>Undertakes the checking and assigning of labour availability.</summary>
        /// <param name="labour">The labour type to consider.</param>
        private void CheckAssignLabourAvailability(LabourType labour)
        {
            List<LabourType> checkList = [labour];
            if (labour.LabourAvailability != null)
            {
                // check labour availability still ok
                if (!(labour.LabourAvailability as IFilterGroup).Filter(checkList).Any())
                {
                    labour.LabourAvailability = null;
                }
            }

            // if not assign new value
            if (labour.LabourAvailability == null)
            {
                foreach (var availItem in Structure.FindChildren<ILabourSpecificationItem>(relativeTo: availabilityList))
                {
                    if (availItem is IFilterGroup group && group.Filter(checkList).Any())
                    {
                        labour.LabourAvailability = availItem;
                        break;
                    }
                }
                // if still null report error
                if (labour.LabourAvailability == null)
                {
                    string msg = $"Unable to find labour availability suitable for labour type" +
                        $" [f=Name:{labour.Name}] [f=Gender:{labour.Sex}] [f=Age:{labour.Age}]" +
                        $"\r\nAdd additional labour availability item to " +
                        $"[r={availabilityList.Name}] under [r={Name}]";

                    throw new ApsimXException(this, msg);
                }
            }
        }

        /// <summary>An event handler responding to <c>CLEMAgeResources</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAgeResources")]
        private void ONCLEMAgeResources(object sender, EventArgs e)
        {
            // ToDo: refactor aging now that age is tracked in days for custom time steps.

            if (AllowAgeing)
            {
                foreach (LabourType item in Items)
                {
                    if (!item.IsHired)
                        item.AgeInMonths++;

                    //Update labour available if needed.
                    CheckAssignLabourAvailability(item);

                }
            }
        }

        /// <summary>
        /// Determines the Adult Equivalent (AE) of an individual based on the provided relationship.
        /// </summary>
        /// <param name="ageInMonths">The age in months.</param>
        /// <returns>Adult equivalent.</returns>
        public double? CalculateAE(double ageInMonths)
        {
            if (adultEquivalentRelationship != null)
                return adultEquivalentRelationship.SolveY(ageInMonths);
            else
                // no AE relationship provided.
                return null;
        }

        /// <summary>
        /// Provides the number of Adult Equivalents on the farm.
        /// </summary>
        /// <param name="includeHired">Include hired labour in the calculation.</param>
        /// <returns>The total Adult Equivalents.</returns>
        public double AdultEquivalents(bool includeHired)
        {
            return Items.Where(p => !p.IsHired | includeHired).Sum(p => p.AdultEquivalent * Convert.ToDouble(p.Individuals, System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Determines the current pay rate of a specific individual.
        /// </summary>
        /// <param name="ind">The individual.</param>
        /// <param name="reportWarningIfNoPrice">A value indicating whether to report a warning if no price is found.</param>
        /// <returns>The pay rate.</returns>
        public double PayRate(LabourType ind, bool reportWarningIfNoPrice = false)
        {
            if (PricingAvailable)
            {
                // search through RuminantPriceGroups for first match with desired purchase or sale flag
                foreach (LabourPriceGroup item in Structure.FindChildren<LabourPriceGroup>(relativeTo: PayList))
                {
                    if (item.Filter(ind))
                    {
                        return item.Value;
                    }
                }

                if (reportWarningIfNoPrice)
                {
                    // no price match found.
                    string warningString = $"No [Pay] price entry was found for individual [r={ind.Name}] with details [f=age: {Convert.ToInt32(ind.Age)}] [f=sex: {ind.Sex}]";
                    if (!warningsNotFound.Contains(warningString))
                    {
                        warningsNotFound.Add(warningString);
                        Summary.WriteMessage(this, warningString, MessageType.Warning);
                    }
                }
            }
            return 0;
        }

        /// <summary>
        /// Determines the pay rate of a specific individual based on the value of a <c href="LabourType"/> property.
        /// </summary>
        /// <param name="ind">The ind.</param>
        /// <param name="property">The <c href="PropertyInfo"/> object for the property.</param>
        /// <param name="value">The value to filter.</param>
        /// <returns>The pay rate.</returns>
        public double PayRate(LabourType ind, PropertyInfo property, string value)
        {
            double price = 0;
            if (PricingAvailable)
            {
                string criteria = property.Name.ToUpper() + ":" + value.ToUpper();

                //find first pricing entry matching specific criteria
                LabourPriceGroup matchIndividual = null;
                LabourPriceGroup matchCriteria = null;
                foreach (LabourPriceGroup priceGroup in Structure.FindChildren<LabourPriceGroup>(relativeTo: PayList))
                {
                    if (priceGroup.Filter(ind) && matchIndividual == null)
                    {
                        matchIndividual = priceGroup;
                    }

                    // check that pricing item meets the specified criteria.
                    var items = Structure.FindChildren<FilterByProperty>(relativeTo: priceGroup)
                        .Where(f => priceGroup.GetProperty(f.PropertyOfIndividual).First() == property)
                        .Where(f => f.Value.ToString().Equals(value, StringComparison.CurrentCultureIgnoreCase));

                    var suitableFilters = Structure.FindChildren<FilterByProperty>(relativeTo: priceGroup)
                        .Where(a => (priceGroup.GetProperty(a.PropertyOfIndividual).First() == property) &
                        (
                            (a.Operator == System.Linq.Expressions.ExpressionType.Equal && a.Value.ToString().Equals(value, StringComparison.CurrentCultureIgnoreCase)) |
                            (a.Operator == System.Linq.Expressions.ExpressionType.NotEqual && !a.Value.ToString().Equals(value, StringComparison.CurrentCultureIgnoreCase)) |
                            (a.Operator == System.Linq.Expressions.ExpressionType.IsTrue && value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase)) |
                            (a.Operator == System.Linq.Expressions.ExpressionType.IsFalse && value.Equals("FALSE", StringComparison.CurrentCultureIgnoreCase))
                        )
                        ).Any();

                    if (suitableFilters)
                    {
                        if (matchCriteria == null)
                        {
                            matchCriteria = priceGroup;
                        }
                        else
                        {
                            // multiple price entries were found. using first. value = xxx.
                            if (!warningsMultipleEntry.Contains(criteria))
                            {
                                warningsMultipleEntry.Add(criteria);
                                Summary.WriteMessage(this, $"Multiple specific pay rate entries were found where [{property}]{(!value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase) ? " = [" + value + "]." : ".")}\r\nOnly the first entry will be used. Pay [{matchCriteria.Value:#,##0.##}].", MessageType.Warning);
                            }
                        }
                    }
                }

                if (matchCriteria == null)
                {
                    // report specific criteria not found in price list
                    string warningString = $"No [Pay] rate entry was found meeting the required criteria [{property.Name}]{(!value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase) ? " = [" + value + "]." : ".")}";

                    if (matchIndividual != null)
                    {
                        // add using the best pricing available for [][] purchases of xx per head
                        warningString += $"\r\nThe best available pay rate [{matchIndividual.Value:#,##0.##}] will be used.";
                        price = matchIndividual.Value;
                    }
                    else
                    {
                        Summary.WriteMessage(this, "\r\nNo alternate pay rate for individuals could be found for the individuals. Add a new [r=LabourPriceGroup] entry in the [r=LabourPricing]", MessageType.Warning);
                    }

                    if (!warningsNotFound.Contains(criteria))
                    {
                        warningsNotFound.Add(criteria);
                        Summary.WriteMessage(this, warningString, MessageType.Warning);
                    }
                }
                else
                    price = matchCriteria.Value;
            }
            return price;
        }

        /// <summary>
        /// Provides the current availability for an individual in the labour list.
        /// </summary>
        /// <param name="index">The index.</param>
        /// <returns>The days available.</returns>
        public double GetAvailabilityForEntry(int index)
        {
            if (index < Items.Count)
            {
                return Items[index].AvailableDays;
            }
            else
            {
                return 0;
            }
        }
    }
}



