using Models.CLEM.Extras;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a ruminant Type.
    /// </summary>
    /// <remarks>
    /// A ruminant type is expected to have parameters and covers both type (i.e. cattle, sheep, etc) and breed (e.g
    /// Bos indicus, Bos taurus, Merino, etc.) of the ruminants on the farm.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantHerd))]
    [Description("This resource represents a ruminant type (e.g. Bos indicus breeding herd)")]
    [Version(1, 0, 5, "Parameters moved to individual child models")]
    [Version(1, 0, 4, "Added parameter for overfeed potential intake multiplier")]
    [Version(1, 0, 3, "Added parameter for proportion offspring that are male")]
    [Version(1, 0, 2, "All conception parameters moved to associated conception components")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantType.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersHolder), typeof(RuminantParametersBreeding), typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.Child, ModelAssociationStyle.DescendentOfRuminantType, ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantType : CLEMResourceTypeBase, IValidatableObject, IResourceType
    {
        /// <summary>The CLEMEvents coomponent.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;
        
        /// <summary>The parent component representing the total mixed herd.</summary>
        private RuminantHerd parentHerd = null;
        
        /// <summary>The list of price groups.</summary>
        private List<AnimalPriceGroup> priceGroups = [];
        
        /// <summary>The list of mandatory attributes.</summary>
        private readonly List<string> mandatoryAttributes = [];
        
        /// <summary>The list of warnings for multiple entries.</summary>
        private readonly List<string> warningsMultipleEntry = [];
        
        /// <summary>The list of warnings for not found.</summary>
        private readonly List<string> warningsNotFound = [];
        
        /// <summary>Provides the tracking of mean female maturity age.</summary>
        private readonly MeanTracker meanOfFemaleMaturityAge = new();
        
        /// <summary>Provides the tracking of mean male maturity age.</summary>
        private readonly MeanTracker meanOfMaleMaturityAge = new();

        /// <summary>
        /// Gets the CLEM time step for all ruminants of this Ruminant Type.
        /// </summary>
        public CLEMEvents CurrentTimeStep { get { return events; } }

        /// <summary>
        /// Gets or sets the store of all ruminant parameters.
        /// </summary>
        [JsonIgnore]
        public RuminantParameters Parameters { get; set; } = new RuminantParameters();

        /// <summary>
        /// Gets or sets the conception compponent if present.
        /// </summary>
        [JsonIgnore]
        public IConceptionModel ConceptionModel { get; set; }

        /// <summary>
        /// Gets the unit type.
        /// </summary>
        public string Units { get { return "NA"; } }

        /// <summary>
        /// Provides the current price list for this ruminant type.
        /// </summary>
        [JsonIgnore]
        public AnimalPricing PriceList;

        /// <summary>
        /// Gets the estimated age of a female at maturity based on the minimum size for maturity normalised for age.
        /// </summary>
        public double EstimatedAgeAtMaturityFemale { get { return meanOfFemaleMaturityAge.Mean; }  }

        /// <summary>
        /// Gets the estimated age of a male at maturity based on the minimum size for maturity normalised for age.
        /// </summary>
        public double EstimatedAgeAtMaturityMale { get { return meanOfMaleMaturityAge.Mean; } }

        /// <summary>
        /// Gets the calculated live weight at estimated age at maturity for a female.
        /// </summary>
        public double WeightAtMaturityFemale { get; private set; }

        /// <summary>
        /// Gets the calculated live weight at estimated age at maturity for a male.
        /// </summary>
        public double WeightAtMaturityMale { get; private set; }

        /// <summary>
        /// Gets the parent herd of the ruminant type.
        /// </summary>
        public RuminantHerd ParentHerd { get { return parentHerd; } }

        /// <summary>
        /// Adds a maturity age to the mean age tracker.
        /// </summary>
        /// <param name="sex">The sex of the individual.</param>
        /// <param name="age">The age at maturity.</param>
        public void AddMaturityAge(Sex sex, double age)
        {
            if (sex == Sex.Male)
                meanOfMaleMaturityAge.AddValue(age);
            else
                meanOfFemaleMaturityAge.AddValue(age);
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            parentHerd = this.Parent as RuminantHerd;

            if (Structure.FindChildren<AnimalPricing>().Any())
            {
                PriceList = Structure.FindChildren<AnimalPricing>().FirstOrDefault();
                // Components are not permanently modified during simulation so no need for clone: PriceList = Apsim.Clone(this.FindAllChildren<AnimalPricing>().FirstOrDefault()) as AnimalPricing;
                priceGroups = [.. Structure.FindChildren<AnimalPriceGroup>(relativeTo: PriceList).Cast<AnimalPriceGroup>()];
            }

            // get conception parameters and rate calculation method
            ConceptionModel = Structure.FindChildren<Model>().Where(a => typeof(IConceptionModel).IsAssignableFrom(a.GetType())).Cast<IConceptionModel>().FirstOrDefault();


            if (ParentHerd.RuminantGrowActivity.IncludeFatAndProtein && Structure.FindChildren<RuminantTypeCohort>(recurse: true).Any(a => a.Validate(null).Any()))
            {
                // found issues with setting fat and protein so abort and allow the user to fix.
                return;
            }

            foreach (RuminantInitialCohorts ruminantCohorts in Structure.FindChildren<RuminantInitialCohorts>())
                foreach (var ind in ruminantCohorts.CreateIndividuals(events?.Clock.Start ?? default))
                {
                    ind.SaleFlag = HerdChangeReason.InitialHerd;
                    parentHerd.AddRuminant(ind, this);
                }

            // get list of all sucking individuals
            var sucklingGroups = parentHerd.Herd.Where(a => a.HerdName == Name && a.IsWeaned == false).GroupBy(a => a.AgeInDays).OrderBy(a => a.Key);

            // start mean maturity ages with an estimated age of maturity based on the minsize for maturity as a proportion of the standard reference weight
            meanOfFemaleMaturityAge.AddValue(Ruminant.EstimateAgeFromNormalisedWeight(Parameters.General.MinimumSizeForMaturityFemale * Parameters.General.SRWFemale, Parameters.General.SRWFemale, Parameters.General));
            meanOfMaleMaturityAge.AddValue(Ruminant.EstimateAgeFromNormalisedWeight(Parameters.General.MinimumSizeForMaturityMale * Parameters.General.SRWFemale * Parameters.General.SRWMaleMultiplier, Parameters.General.SRWFemale * Parameters.General.SRWMaleMultiplier, Parameters.General));

            WeightAtMaturityFemale = Parameters.General.MinimumSizeForMaturityFemale * Parameters.General.SRWFemale;
            WeightAtMaturityMale = WeightAtMaturityFemale * Parameters.General.SRWMaleMultiplier;

            // assign any sucklings to available breeders for milk is available at start of simulation
            foreach (IGrouping<int, Ruminant> sucklingList in sucklingGroups)
            {
                // get list of females of breeding age and condition
                List<RuminantFemale> breedFemales = [.. parentHerd.Herd.OfType<RuminantFemale>().Where(a => a.HerdName == Name && a.IsMature && a.AgeInDays > EstimatedAgeAtMaturityFemale + a.Parameters.General.GestationLength.InDays + sucklingList.Key && a.Weight.Live >= (a.Parameters.General.MinimumSizeForMaturityFemale * a.Weight.StandardReferenceWeight)).OrderByDescending(a => a.AgeInDays)];

                int sucklingCount = 0;
                int numberThisPregnancy = breedFemales.First()?.CalulateNumberOfOffspringThisPregnancy() ?? 1;
                int previousRuminantID = -1;
                foreach (var suckling in sucklingList)
                {
                    sucklingCount++;
                    if (breedFemales.Count != 0)
                    {
                        // if next new female set up some details
                        if (breedFemales[0].ID != previousRuminantID)
                        {
                            breedFemales[0].SetDateOfLastBirth(events.GetTimeStepRangeContainingDate(breedFemales[0].DateOfBirth.AddDays(breedFemales[0].AgeInDays - suckling.AgeInDays)).start);
                            breedFemales[0].SetDateOfLastConception(events.GetTimeStepRangeContainingDate(breedFemales[0].DateOfBirth.AddDays(-breedFemales[0].Parameters.General.GestationLength.InDays)).start);
                            breedFemales[0].DateEnteredSimulation = breedFemales[0].DateOfLastConception;
                        }

                        // add this offspring to birth count
                        if (suckling.AgeInDays == 0)
                            breedFemales[0].NumberOfBirthsThisTimestep++;

                        // suckling mother set
                        suckling.Mother = breedFemales[0];
                        // add suckling to suckling offspring of mother.
                        breedFemales[0].SucklingOffspringList.Add(suckling);

                        // add this suckling to mother's offspring count.
                        breedFemales[0].NumberOfOffspring++;

                        // check if a twin and if so apply next individual to same mother.
                        // otherwise remove this mother from the list and change counters
                        if (numberThisPregnancy == 1)
                        {
                            breedFemales[0].NumberOfBirths++;
                            breedFemales[0].NumberOfConceptions = 1;
                            breedFemales.RemoveAt(0);
                        }
                        else
                            numberThisPregnancy--;
                    }
                    else
                    {
                        Summary.WriteMessage(this, $"Insufficient breeding females to assign [{sucklingList.Count() - sucklingCount}] x [{sucklingList.Key}] month old sucklings for herd [r={NameWithParent}].\r\nUnassigned calves will need to graze or be fed and may have reduced growth until weaned.\r\nBreeding females must be at least minimum breeding age + gestation length + age of sucklings at the start of the simulation to provide a suckling.", MessageType.Warning);
                        break;
                    }
                }

            }

            // try and estimate the previous birth and conception date
            // start stepping backward by gestation + wait + oestrus length
            // apply the first conception rate in the list as an idea of failure rate.
            // set details at first successful
            // go right back to maturity to work out number of births.
            // IS THIS NEEDED OR DOES IT CORRUPT THE MODEL OUTCOMES

            var remainingFemales = parentHerd.Herd.OfType<RuminantFemale>().Where(a => a.DateOfLastConception == default && !a.IsLactating && !a.IsPregnant && (a.AgeInDays > a.Parameters.Details.EstimatedAgeAtMaturityFemale + a.Parameters.General.GestationLength.InDays & a.Weight.RelativeSizeByHighWeight >= a.Parameters.General.MinimumSizeForMaturityFemale));
            if (remainingFemales.Any() == false || Structure.FindAll<RuminantParametersBreeding>().Any() == false)
            {
                return;
            }

            // step through all possible conceptions assuming perfect conditions and the first conception rate
            foreach (RuminantFemale female in remainingFemales)
            {
                // start from first conception opportunity
                DateTime conceiveDate = female.DateOfBirth.AddDays(female.Parameters.Details.EstimatedAgeAtMaturityFemale);
                DateTime lastDate = default;
                while (conceiveDate < events.TimeStepStart)
                {
                    if (conceiveDate.AddDays(female.Parameters.General.GestationLength.InDays) < events.TimeStepStart && (ConceptionModel?.ConceptionRate(female) ?? 0) <= RandomNumberGenerator.Generator.NextDouble())
                    {
                        lastDate = new DateTime(conceiveDate.Year, conceiveDate.Month, conceiveDate.Day);
                    }
                    conceiveDate = conceiveDate.AddDays(female.Parameters.General.GestationLength.InDays + female.Parameters.Breeding.DaysLastBirthToStartOestrus + female.Parameters.Breeding.OestrusCycleLength);
                }
                if (lastDate != default)
                {
                    female.SetDateOfLastBirth(lastDate.AddDays(female.Parameters.General.GestationLength.InDays));
                    female.SetDateOfLastConception(lastDate);
                }
            }

            //var firstFemale = remainingFemales.First();
            //    // gestation interval at smallest size generalised curve
            //    double minAnimalWeight = firstFemale.Weight.StandardReferenceWeight - ((1 - firstFemale.Parameters.General.BirthScalar[0]) * firstFemale.Weight.StandardReferenceWeight) * Math.Exp(-(firstFemale.Parameters.General.AgeGrowthRateCoefficient_CN1 * (firstFemale.Parameters.General.EstimatedAgeAtMaturityFemale)) / (Math.Pow(firstFemale.Weight.StandardReferenceWeight, firstFemale.Parameters.General.SRWGrowthScalar_CN2))); ;
            //    double minsizeIPI = Math.Pow(firstFemale.Parameters.Breeding.InterParturitionIntervalIntercept * (minAnimalWeight / firstFemale.Weight.StandardReferenceWeight), firstFemale.Parameters.Breeding.InterParturitionIntervalCoefficient);
            //    // restrict minimum period between births
            //    minsizeIPI = Math.Max(minsizeIPI, firstFemale.Parameters.General.GestationLength.InDays + 2);

            //    // assigning values for the remaining females who haven't just bred.
            //    // i.e met breeding rules and not pregnant or lactating (just assigned suckling), but calculate for underweight individuals not previously provided sucklings.
            //    double ageFirstBirth = firstFemale.Parameters.General.EstimatedAgeAtMaturityFemale + firstFemale.Parameters.General.GestationLength.InDays;
            //    foreach (RuminantFemale female in remainingFemales)
            //    {
            //        // generalised curve
            //        double currentIPI = Math.Pow(female.Parameters.Breeding.InterParturitionIntervalIntercept * (female.Weight.Live / female.Weight.StandardReferenceWeight), female.Parameters.Breeding.InterParturitionIntervalCoefficient);
            //        // restrict minimum period between births (previously +61)
            //        currentIPI = Math.Max(currentIPI, female.Parameters.General.GestationLength.InDays + 60);

            //        // calculate number of births assuming conception at min age first mating
            //        // therefore first birth min age + gestation length

            //        int numberOfBirths = Convert.ToInt32((female.AgeInDays - ageFirstBirth) / ((currentIPI + minsizeIPI) / 2), CultureInfo.InvariantCulture) - 1;
            //        female.SetDateOfLastBirth(events.GetTimeStepRangeContainingDate(female.DateOfBirth.AddDays(ageFirstBirth + (currentIPI * numberOfBirths))).start);
            //        female.SetDateOfLastConception(events.GetTimeStepRangeContainingDate(female.DateOfLastBirth.AddDays(-female.Parameters.General.GestationLength.InDays)).start);
            //    }
        }

        /// <summary>
        /// Gets the value of ruminant type.
        /// </summary>
        public new double? Value
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        /// <summary>
        /// Determines if a price schedule has been provided for this breed.
        /// </summary>
        /// <returns>True if pricing is available for this breed, otherwise false.</returns>
        public bool PricingAvailable() { return (PriceList != null); }

        /// <summary>
        /// Gets a value indicating whether to include attribute inheritance when mating.
        /// </summary>
        public bool IncludedAttributeInheritanceWhenMating { get { return (mandatoryAttributes.Count != 0); } }

        /// <summary>
        /// Adds an attribute name to the list of mandatory attributes for the type.
        /// </summary>
        /// <param name="name">Name of attribute.</param>
        public void AddMandatoryAttribute(string name)
        {
            if (!mandatoryAttributes.Contains(name))
                mandatoryAttributes.Add(name);
        }

        /// <summary>
        /// Determines whether a specified attribute is mandatory.
        /// </summary>
        /// <param name="name">Name of attribute.</param>
        /// <returns>True if the attribute is mandatory, otherwise false.</returns>
        public bool IsMandatoryAttribute(string name)
        {
            return mandatoryAttributes.Contains(name);
        }

        /// <summary>
        /// Checks whether an individual has all mandatory attributes.
        /// </summary>
        /// <param name="ind">Individual ruminant to check.</param>
        /// <param name="model">Model adding individuals.</param>
        public void CheckMandatoryAttributes(Ruminant ind, IModel model)
        {
            foreach (var attribute in mandatoryAttributes)
            {
                if (!ind.Attributes.Exists(attribute))
                {
                    string warningString = $"No mandatory attribute [{attribute.ToUpper()}] present for individual added by [a={model.Name}]";
                    Warnings.CheckAndWrite(warningString, Summary, this, MessageType.Error);
                }
            }
        }

        /// <summary>
        /// Provides the price details for a specific individual.
        /// </summary>
        /// <param name="ind">The individual ruminant.</param>
        /// <param name="purchaseStyle">A value specifying the purchase or sale pricing style.</param>
        /// <param name="warningMessage">The warning message.</param>
        /// <returns>The price group for the individual ruminant.</returns>
        public AnimalPriceGroup GetPriceGroupOfIndividual(Ruminant ind, PurchaseOrSalePricingStyleType purchaseStyle, string warningMessage = "")
        {
            if (PricingAvailable())
            {
                AnimalPriceGroup animalPrice = (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase) ? ind.CurrentPriceGroups.Buy : ind.CurrentPriceGroups.Sell;
                if (animalPrice == null || !animalPrice.Filter(ind))
                {
                    // search through RuminantPriceGroups for first match with desired purchase or sale flag
                    foreach (AnimalPriceGroup priceGroup in priceGroups.Where(a => a.PurchaseOrSale == purchaseStyle || a.PurchaseOrSale == PurchaseOrSalePricingStyleType.Both))
                        if (priceGroup.Filter(ind))
                        {
                            if (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase)
                            {
                                ind.CurrentPriceGroups = (priceGroup, ind.CurrentPriceGroups.Sell);
                                return priceGroup;
                            }
                            else
                            {
                                ind.CurrentPriceGroups = (ind.CurrentPriceGroups.Buy, priceGroup);
                                return priceGroup;
                            }
                        }

                    // no price match found.
                    string warningString = warningMessage;
                    if (warningString == "")
                        warningString = $"No [{purchaseStyle}] price entry was found for [r={ind.Breed}] meeting the required criteria [f=age: {ind.AgeInDays}] [f=sex: {ind.Sex}] [f=weight: {ind.Weight:##0}]";
                    Warnings.CheckAndWrite(warningString, Summary, this, MessageType.Warning);
                }
                return animalPrice;
            }
            return null;
        }

        /// <summary>
        /// Provides the price details for a specific individual with special requirements check (e.g. breeding sire or draught purchase).
        /// </summary>
        /// <param name="ind">The individual ruminant.</param>
        /// <param name="purchaseStyle">A value specifying the purchase or sale pricing style.</param>
        /// <param name="property">The property.</param>
        /// <param name="value">The value.</param>
        /// <param name="warningMessage">The warning message.</param>
        /// <returns>The price group for the individual ruminant.</returns>
        public AnimalPriceGroup GetPriceGroupOfIndividual(Ruminant ind, PurchaseOrSalePricingStyleType purchaseStyle, string property, string value, string warningMessage = "")
        {
            double price = 0;
            if (PricingAvailable())
            {
                AnimalPriceGroup animalPrice = (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase) ? ind.CurrentPriceGroups.Buy : ind.CurrentPriceGroups.Sell;
                if (animalPrice == null || !animalPrice.Filter(ind))
                {
                    string criteria = property.ToUpper() + ":" + value.ToUpper();

                    //find first pricing entry matching specific criteria
                    AnimalPriceGroup matchIndividual = null;
                    AnimalPriceGroup matchCriteria = null;

                    var priceGroups = Structure.FindChildren<AnimalPriceGroup>(relativeTo: PriceList)
                        .Where(a => a.PurchaseOrSale == purchaseStyle || a.PurchaseOrSale == PurchaseOrSalePricingStyleType.Both);

                    foreach (AnimalPriceGroup priceGroup in priceGroups)
                    {
                        if (priceGroup.Filter(ind) && matchIndividual == null)
                            matchIndividual = priceGroup;

                        var suitableFilters = Structure.FindChildren<FilterByProperty>(relativeTo: priceGroup)
                            .Where(a => (a.PropertyOfIndividual == property) &
                            (
                                (a.Operator == System.Linq.Expressions.ExpressionType.Equal && a.Value.ToString().Equals(value, StringComparison.CurrentCultureIgnoreCase)) |
                                (a.Operator == System.Linq.Expressions.ExpressionType.NotEqual && !a.Value.ToString().Equals(value, StringComparison.CurrentCultureIgnoreCase)) |
                                (a.Operator == System.Linq.Expressions.ExpressionType.IsTrue && value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase)) |
                                (a.Operator == System.Linq.Expressions.ExpressionType.IsFalse && value.Equals("FALSE", StringComparison.CurrentCultureIgnoreCase))
                            )
                            ).Any();

                        // check that pricing item meets the specified criteria.
                        if (suitableFilters)
                        {
                            if (matchCriteria == null)
                                matchCriteria = priceGroup;
                            else
                            {
                                // multiple price entries were found. using first. value = xxx.
                                if (!warningsMultipleEntry.Contains(criteria))
                                {
                                    warningsMultipleEntry.Add(criteria);
                                    Summary.WriteMessage(this, "Multiple specific [" + purchaseStyle.ToString() + "] price entries were found for [r=" + ind.Breed + "] where [" + property + "]" + (value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase) ? " = [" + value + "]." : ".") + "\r\nOnly the first entry will be used. Price [" + matchCriteria.Value.ToString("#,##0.##") + "] [" + matchCriteria.PricingStyle.ToString() + "].", MessageType.Warning);
                                }
                            }
                        }
                    }

                    if (matchCriteria == null)
                    {
                        string warningString = warningMessage;
                        if (warningString != "")
                        {
                            // no warning string passed to method so calculate one
                            // report specific criteria not found in price list
                            warningString = "No [" + purchaseStyle.ToString() + "] price entry was found for [r=" + ind.Breed + "] meeting the required criteria [" + property + "]" + (value.Equals("TRUE", StringComparison.CurrentCultureIgnoreCase) ? " = [" + value + "]." : ".");

                            if (matchIndividual != null)
                            {
                                // add using the best pricing available for [][] purchases of xx per head
                                warningString += "\r\nThe best available price [" + matchIndividual.Value.ToString("#,##0.##") + "] [" + matchIndividual.PricingStyle.ToString() + "] will be used.";
                                price = matchIndividual.Value * ((matchIndividual.PricingStyle == PricingStyleType.perKg) ? ind.Weight.Live : 1.0);
                            }
                            else
                                warningString += "\r\nNo alternate price for individuals could be found for the individuals. Add a new [r=AnimalPriceGroup] entry in the [r=AnimalPricing] for [" + ind.Breed + "]";
                        }

                        if (!warningsNotFound.Contains(criteria))
                        {
                            warningsNotFound.Add(criteria);
                            Summary.WriteMessage(this, warningString, MessageType.Warning);
                        }
                    }
                    if (purchaseStyle == PurchaseOrSalePricingStyleType.Purchase)
                    {
                        ind.CurrentPriceGroups = (matchCriteria, ind.CurrentPriceGroups.Sell);
                        return matchCriteria;
                    }
                    else
                    {
                        ind.CurrentPriceGroups = (ind.CurrentPriceGroups.Buy, matchCriteria);
                        return matchCriteria;
                    }
                }
            }
            return null;
        }

        #region transactions

        /// <inheritdoc/>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public new void RemoveFromResource(ResourceRequest request)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public new void Set(double newAmount)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public void Initialise()
        {
            throw new NotImplementedException();
        }

        #endregion

        /// <summary>
        /// Gets the current number of individuals of this type.
        /// </summary>
        public new double AmountTotal
        {
            get
            {
                if (parentHerd != null)
                    return parentHerd.Herd.Where(a => a.HerdName == Name).Count();
                return 0;
            }
        }

        /// <summary>
        /// Gets the current adult equivalent number of individuals of this type.
        /// </summary>
        public double AmountAE
        {
            get
            {
                if (parentHerd != null)
                    return parentHerd.Herd.Where(a => a.HerdName == Name).Sum(a => a.Weight.AdultEquivalent);
                return 0;
            }
        }

        /// <summary>
        /// Gets or sets the arguments for the recent conception status change for OnConceptionStatusChanged.
        /// </summary>
        [JsonIgnore]
        public ConceptionStatusChangedEventArgs LastConceptionStatus { get; set; }

        /// <summary>
        /// The conception status of a female changed for advanced reporting.
        /// </summary>
        public event EventHandler ConceptionStatusChanged;

        /// <summary>
        /// Provides conception status changed.
        /// </summary>
        /// <param name="e">The <see cref="ConceptionStatusChangedEventArgs"/> instance containing the event data.</param>
        public void OnConceptionStatusChanged(ConceptionStatusChangedEventArgs e)
        {
            LastConceptionStatus = e;
            ConceptionStatusChanged?.Invoke(this, e);
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            // ensure at least one conception model is associated
            int conceptionModelCount = Structure.FindChildren<Model>().Where(a => typeof(IConceptionModel).IsAssignableFrom(a.GetType())).Count();
            if (conceptionModelCount > 1)
            {
                string[] memberNames = ["RuminantType.IConceptionModel"];
                yield return new ValidationResult($"Only one Conception component is permitted below the Ruminant Type [r={Name}]", memberNames);
            }

            if (Structure.FindChildren<AnimalPricing>().Count() > 1)
            {
                string[] memberNames = ["RuminantType.Pricing"];
                yield return new ValidationResult($"Only one Animal pricing schedule is permitted within a Ruminant Type [{Name}]", memberNames);
            }
            else if (Structure.FindChildren<AnimalPricing>().Count() == 1)
            {
                AnimalPricing price = Structure.FindChildren<AnimalPricing>().FirstOrDefault() as AnimalPricing;

                if (!Structure.FindChildren<AnimalPriceGroup>(relativeTo: price).Any())
                {
                    string[] memberNames = ["RuminantType.Pricing.RuminantPriceGroup"];
                    yield return new ValidationResult($"At least one Ruminant Price Group is required under an animal pricing within Ruminant Type [{Name}]", memberNames);
                }
            }
        }

        #endregion

    }
}


