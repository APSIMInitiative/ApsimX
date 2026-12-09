using APSIM.Numerics;
using APSIM.Shared.Utilities;
using Models.CLEM.Extras;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.Core;
using StdUnits;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents an individual ruminant animal on the farm.
    /// </summary>
    [Serializable]
    public abstract class Ruminant : IFilterable, IAttributable
    {
        /// <summary>The mother ruminant.</summary>
        private RuminantFemale mother;
        
        /// <summary>The age in days.</summary>
        private int age;
        
        /// <summary>A value indicating whether the ruminant is sterilised.</summary>
        private bool sterilised = false;
        
        /// <summary>The number of days in the time step the individual is suckling.</summary>
        private int daysInTimeStepSuckling = 0;

        /// <summary>
        /// Gets the number of days in the time step the individual is suckling.
        /// </summary>
        public int DaysSucklingInTimeStep { get { return daysInTimeStepSuckling; } }

        /// <summary>
        /// Gets a value indicating whether the ruminant is mature.
        /// </summary>
        public bool IsMature { get; private set; } = false;
        
        /// <summary>
        /// Sets the mature status to true.
        /// </summary>
        public void SetMature()
        {
            IsMature = true;
            // only update age at maturity for individuals born in simulation
            if (DateEnteredSimulation == DateOfBirth)
            {
                Parameters.Details.AddMaturityAge(Sex, AgeInDays);
            }
        }

        /// <summary>
        /// Gets the estimated number of days until mature for pre-breeders based on current growth rate.
        /// </summary>
        public int EstimatedDaysToMaturity
        { 
            get 
            {
                if (IsMature) return 0;
                if (Weight.Base.Change <= 0) return int.MaxValue;
                if (Sex == Sex.Female)
                {
                    return Convert.ToInt32((Parameters.Details.WeightAtMaturityFemale - Weight.Live)/ (Weight.LiveChange / Parameters.Details.CurrentTimeStep.Interval));
                }
                return Convert.ToInt32((Parameters.Details.WeightAtMaturityMale - Weight.Live) / (Weight.LiveChange / Parameters.Details.CurrentTimeStep.Interval));
            }
        }

        /// <summary>
        /// Gets or sets the ruminant intake manager.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public RuminantIntake Intake { get; set; } = new();

        /// <summary>
        /// Gets or sets the store for tracking energy relations.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public RuminantInfoEnergy Energy { get; set; }

        /// <summary>
        /// Gets or sets the store for tracking ruminant outputs.
        /// </summary>
        [JsonIgnore]
        public RuminantInfoOutput Output { get; set; } = new RuminantInfoOutput();

        /// <summary>
        /// Gets or sets the store for tracking weight.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public RuminantInfoWeight Weight { get; set; }

        /// <summary>
        /// Gets or sets the current animal price group for this individual.
        /// </summary>
        public (AnimalPriceGroup Buy, AnimalPriceGroup Sell) CurrentPriceGroups { get; set; } = (null, null);

        /// <inheritdoc/>
        public IndividualAttributeList Attributes { get; set; } = new IndividualAttributeList();

        /// <summary>
        /// Gets a string of all custom attributes of the individual.
        /// </summary>
        public string AttributesAsString { get { return Attributes.Items.Select(a => a.Key).Join(","); } }

        /// <summary>
        /// Gets the total intake as a proportion of live weight.
        /// </summary>
        public double IntakeAsProportionLiveWeight 
        {
            get
            {
                return (Intake.SolidsDaily.Actual + Intake.MilkDaily.Actual) / Weight.Live;
            }
        }

        #region General properties

        /// <summary>
        /// The breed parameters for the individual.
        /// </summary>
        public RuminantParameters Parameters;

        /// <summary>
        /// Gets the breed of individual.
        /// </summary>
        [FilterByProperty]
        public string Breed { get { return Parameters.General?.Breed ?? "Unknown"; } }

        /// <summary>
        /// Gets the herd the individual belongs to.
        /// </summary>
        [FilterByProperty]
        public string HerdName { get { return Parameters.Details?.Name ?? "Unknown"; } }

        /// <summary>
        /// Gets or sets the unique ID of the individual.
        /// </summary>
        [FilterByProperty]
        public int ID { get; set; }

        /// <summary>
        /// Gets the link to the individual's mother.
        /// </summary>
        public RuminantFemale Mother
        {
            get
            {
                return mother;
            }
            set
            {
                mother = value;
                if (mother != null)
                    MotherID = value.ID;
            }
        }

        /// <summary>
        /// Gets the ID of the individual's mother.
        /// </summary>
        public int MotherID { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the individual is suckling, still with mother, and not weaned.
        /// </summary>
        public bool IsSucklingWithMother { get { return !IsWeaned && mother is not null; } }

        /// <summary>The date of weaning.</summary>
        private DateTime dateOfWeaning = default;

        /// <summary>
        /// Gets a value indicating whether the individual is weaned.
        /// </summary>
        [FilterByProperty]
        public bool IsWeaned { get { return dateOfWeaning != default; } }

        /// <summary>
        /// Undertakes a check of the weaning status and set the number of days suckling in time step if weaning
        /// occurs to adjust suckling days and mother's lactation days.
        /// </summary>
        public void CheckWeanedStatus()
        {
            if (dateOfWeaning == default || Parameters.Details.CurrentTimeStep is null)  // todo: changed the != to == as I think it should drop out only when default wean weaning
                return;

            if (AgeInDays >= AgeToWeanNaturally)
            {
                int days = Math.Min((AgeInDays + Parameters.Details.CurrentTimeStep.Interval - 1) - AgeToWeanNaturally, Parameters.Details.CurrentTimeStep.Interval);
                days = Math.Min(days, (Mother?.DaysLactatingInTimeStep ?? 0));
                daysInTimeStepSuckling = days;
                mother?.DaysLactatingInTimeStep = days;
            }
            else
            {
                daysInTimeStepSuckling = Math.Min((mother?.DaysLactatingInTimeStep??int.MaxValue), Parameters.Details.CurrentTimeStep.Interval);
            }
        }

        /// <summary>
        /// Gets the number of days since weaned.
        /// </summary>
        [FilterByProperty]
        public int DaysSinceWeaned
        {
            get
            {
                if (IsWeaned)
                    return DaysSince(RuminantTimeSpanTypes.Weaned, 0);
                else
                    return 0;
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is weaned and less than 12 months old.
        /// </summary>
        [FilterByProperty]
        public bool IsWeaner
        {
            get
            {
                return (IsWeaned && age < (DateTime.IsLeapYear(DateOfBirth.Year)?366:365));
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is unweaned and suckling.
        /// </summary>
        [FilterByProperty]
        public bool IsSuckling
        {
            get
            {
                return !IsWeaned;
            }
        }

        /// <summary>
        /// Gets or sets the number in this class (1 if individual model).
        /// </summary>
        public double Number { get; set; } = 1;

        /// <summary>
        /// Gets or sets the unique ID of the managed paddock in which the individual is located.
        /// </summary>
        [FilterByProperty]
        public string Location { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether this individual has died before removal from herd.
        /// </summary>
        [FilterByProperty]
        public bool Died { get; set; }

        #endregion

        #region Breeding properties

        /// <summary>
        /// Gets a value indicating the sex of the individual.
        /// </summary>
        [FilterByProperty]
        public abstract Sex Sex { get; }

        /// <summary>
        /// Sterilises the individual.
        /// </summary>
        /// <param name="castration">A value specifying whether the individual is being castrated.</param>
        public void Sterilise(bool castration = false)
        {
            sterilised = true;
            if (Sex == Sex.Male && castration)
            {
                Weight.SetStandardReferenceWeight();
                CalculateNormalisedWeight(age);
            }
            if (this is RuminantFemale female)
            {
                female.DisableBreeding();
            }
        }

        /// <summary>
        /// Performs all checks and updates breeding details.
        /// </summary>
        public abstract void UpdateBreedingDetails();

        /// <summary>
        /// Gets a state of breeding readiness for reporting.
        /// </summary>
        public abstract string BreedingStatus { get; }

        /// <summary>
        /// Gets a value indicating whether has the individual been sterilised (webbed, spayed or castrated).
        /// </summary>
        [FilterByProperty]
        public bool IsSterilised { get { return sterilised; } }

        /// <summary>
        /// Gets or sets a value specifying whether the individual is marked as a replacement breeder.
        /// </summary>
        [FilterByProperty]
        public bool IsReplacementBreeder { get; set; }

        /// <summary>
        /// Gets a value indicating whether the individual is a valid breeder and in condition.
        /// </summary>
        [FilterByProperty]
        public virtual bool IsAbleToBreed { get { return false; } }

        #endregion

        #region Age properties

        /// <summary>
        /// Gets or sets the date of birth.
        /// </summary>
        public DateTime DateOfBirth { get; init; }

        /// <summary>
        /// Increases the age of the individual in days.
        /// </summary>
        /// <param name="currentDate">The current date.</param>
        public void UpdateAgeInDays(DateTime currentDate)
        {
            AgeInDays = DaysSince(RuminantTimeSpanTypes.Birth, 0, currentDate);
        }

        /// <summary>
        /// Provides the time-span since various occasions in individual's life.
        /// </summary>
        /// <param name="spanType">A value specifying the time span type.</param>
        /// <param name="toDate">Date to calculate to or omit to use date known by individual.</param>
        /// <returns>A TimeSpan since the event.</returns>
        public TimeSpan TimeSince(RuminantTimeSpanTypes spanType, DateTime toDate = default)
        {
            DateTime fromDate = default;
            switch(spanType)
            {
                case RuminantTimeSpanTypes.Birth:
                    fromDate = DateOfBirth;
                    break;
                case RuminantTimeSpanTypes.Weaned:
                    if(IsWeaned)
                        fromDate = dateOfWeaning;
                    break;
                case RuminantTimeSpanTypes.Conceived:
                    if (this is RuminantFemale female)
                        fromDate = female.DateOfLastConception;
                    break;
                case RuminantTimeSpanTypes.GaveBirth:
                    if (this is RuminantFemale femalebirth)
                        fromDate = femalebirth.DateOfLastBirth;
                    break;
                default:
                    break;
            }

            if (Parameters.Details.CurrentTimeStep is null)
            {
                return TimeSpan.Zero;
            }

            toDate = toDate == default ? Parameters.Details.CurrentTimeStep.TimeStepStart : toDate;
            if (toDate == default || fromDate == default || toDate < fromDate)
                return TimeSpan.Zero;
            else
                return toDate - fromDate;
        }

        /// <summary>
        /// Provides the number of days (inc fraction) since a specified occasion in individual's life.
        /// </summary>
        /// <param name="spanType">A value specifying the time span type.</param>
        /// <param name="defaultValue">Value to provide when time span cannot be determined.</param>
        /// <param name="toDate">Date to calculate to or omit to use date known by individual.</param>
        /// <returns>The number of days (double) in the time span.</returns>
        public double DaysSince(RuminantTimeSpanTypes spanType, double defaultValue, DateTime toDate = default)
        {
            TimeSpan result = TimeSince(spanType, toDate);
            if (result == TimeSpan.Zero)
                return defaultValue;
            return result.TotalDays;
        }

        /// <summary>
        /// Provides the number of days since a specified occasion in individual's life.
        /// </summary>
        /// <param name="spanType">A value specifying the time span type.</param>
        /// <param name="defaultValue">Value to provide when time span cannot be determined.</param>
        /// <param name="toDate">Date to calculate to or omit to use date known by individual.</param>
        /// <returns>The number of days (int) in the time span.</returns>
        public int DaysSince(RuminantTimeSpanTypes spanType, int defaultValue, DateTime toDate = default)
        {
            TimeSpan result = TimeSince(spanType, toDate);
            if (result == TimeSpan.Zero)
                return defaultValue;
            return result.Days;
        }

        /// <summary>
        /// Gets the age in years.
        /// </summary>
        /// <remarks>
        /// Estimated using age in days and assuming 365.2425 days per year.
        /// </remarks>
        [FilterByProperty]
        public double AgeInYears
        {
            get
            {
                return AgeInDays / 365.2425;
            }
        }

        /// <summary>
        /// Gets the age (whole years).
        /// </summary>
        /// <remarks>
        /// The floor(AgeInYears).
        /// </remarks>
        [FilterByProperty]
        public int AgeInWholeYears
        {
            get
            {
                return Convert.ToInt32(Math.Floor(AgeInYears));
            }
        }

        /// <summary>
        /// Gets the age in days.
        /// </summary>
        [FilterByProperty]
        public int AgeInDays
        {
            get
            {
                return age;
            }
            private set
            {
                bool initialSet = (age == 0 && value > 0);
                age = value;
                CalculateNormalisedWeight(age);
                // on any change in age check if maturity conditions have been met
                // this sould only happen on the start of each time step in the RuminantType resource managing this breed and avoid initial setting of value.
                if (!initialSet)
                {
                    UpdateBreedingDetails();
                }
            }
        }

        /// <summary>
        /// Gets the number of days the individual was present in the time step to account for births during the time step.
        /// </summary>
        public int DaysInTimeStep
        {
            get
            {
                if (DateOfBirth > Parameters.Details.CurrentTimeStep.TimeStepStart)
                    return (int)(Parameters.Details.CurrentTimeStep.TimeStepEnd - DateOfBirth).TotalDays;
                else
                    return Parameters.Details.CurrentTimeStep.Interval;
            }
        }


        /// <summary>
        /// Gets or sets the date the individual entered simulation.
        /// </summary>
        public DateTime DateEnteredSimulation { get; set; } = default;

        /// <summary>
        /// Gets or sets the date the individual was purchased.
        /// </summary>
        public DateTime DateOfPurchase { get; set; } = default;

        /// <summary>
        /// Gets the age (days) this individual was when it entered the simulation.
        /// </summary>
        [FilterByProperty]
        public double AgeEnteredSimulation 
        {
            get
            {
                return DaysSince(RuminantTimeSpanTypes.Birth, 0, DateEnteredSimulation);
            }
        }

        /// <summary>
        /// Gets the age (days) of this individual was at purchase.
        /// </summary>
        /// <remarks>
        /// Inf value represents individuals that were not purchased.
        /// </remarks>
        [FilterByProperty]
        public double AgeAtPurchase
        {
            get
            {
                if(DateOfPurchase == default) return double.NaN;
                return DaysSince(RuminantTimeSpanTypes.Birth, double.NaN, DateOfPurchase);
            }
        }

        /// <summary>
        /// Gets the number of days since purchased.
        /// </summary>
        [FilterByProperty]
        public double DaysSincePurchase
        {
            get
            {
                if (DateOfPurchase == default) return double.NaN;
                return DaysSince(RuminantTimeSpanTypes.Purchased, double.NaN);
            }
        }

        #endregion

        #region Weight properties

        /// <summary>
        /// Provides calculate normalised weight from age of individual (in days).
        /// </summary>
        /// <param name="age">Age in days.</param>
        /// <param name="forceNormMax">Use the max Norm.</param>
        /// <param name="setForIndividual">Set individuals Normal weight after calculation.</param>
        /// <returns>Normalised weight (kg).</returns>
        public double CalculateNormalisedWeight(int age, bool forceNormMax = false, bool setForIndividual = true)
        {
            // Original CLEM assumes 
            // * single births
            // * normalised weight always equals normalised max of new equations.

            // ========================================================================================================================
            // Equation 1
            // Freer et al. (2012) The GRAZPLAN animal biology model for sheep and cattle and the GrazFeed decision support tool
            // CP15Y is determined at birth based on the number of siblings from the values provided in the params - Table 6 of SCA
            // ========================================================================================================================

            double normMax = Weight.StandardReferenceWeight - (Weight.StandardReferenceWeight - Weight.AtBirth) * Math.Exp(-(Parameters.General.AgeGrowthRateCoefficient_CN1 * age) / Math.Pow(Weight.StandardReferenceWeight, Parameters.General.SRWGrowthScalar_CN2));

            // ToDo: ensure this is appropriate for intervals greater than 1 day as cumulative effect should be considered.
            // ToDo: check that this needs to use Previous weight and not weight before modified

            // ========================================================================================================================
            // Equation 1a. 
            // Freer et al. (2012) The GRAZPLAN animal biology model for sheep and cattle and the GrazFeed decision support tool
            // ========================================================================================================================
            double normWeight = normMax;
            if (!forceNormMax && Weight.Base.Amount < normMax) // was weight previous but zero at start
                normWeight = Parameters.General.SlowGrowthFactor_CN3 * normMax + (1 - Parameters.General.SlowGrowthFactor_CN3) * Weight.Base.Amount;
            if (setForIndividual)
                Weight.SetNormalWeightForAge(normWeight, normMax);
            return normWeight;
        }

        /// <summary>
        /// Provides estimate the age (in days) from a given normalised weight using the growth equation.
        /// </summary>
        /// <param name="weight">The normalised weight (kg).</param>
        /// <param name="SRW">Standard reference weight of individuals.</param>
        /// <param name="parametersGeneral">Access to the general ruminant parameter set.</param>
        /// <returns>Estimated age in days.</returns>
        public static int EstimateAgeFromNormalisedWeight(double weight, double SRW, RuminantParametersGeneral parametersGeneral)
        {
            if (parametersGeneral == null)
                return 0;

            if (parametersGeneral.BirthScalar is null || parametersGeneral.BirthScalar.Length == 0 || parametersGeneral.BirthScalar[0] <= 0)
                return 0; // or throw, or return max age?

            if (weight >= SRW)
                return 0; // or throw, or return max age?

            double ratio = (SRW - weight) / (SRW - (parametersGeneral.BirthScalar[0] * parametersGeneral.SRWFemale));
            if (ratio <= 0)
                return 0; // or throw, or return max age?

            double age = -Math.Log(ratio) * Math.Pow(SRW, parametersGeneral.SRWGrowthScalar_CN2) / parametersGeneral.AgeGrowthRateCoefficient_CN1;
            return Convert.ToInt32(age);
        }

        /// <summary>
        /// Gets the body condition score.
        /// </summary>
        [FilterByProperty]
        public double BodyConditionScore
        {
            get
            {
                double bCScore = Parameters.General.BCScoreRange[1] + (Weight.RelativeCondition - 1) / Parameters.General.RelBCToScoreRate;
                return Math.Max(Parameters.General.BCScoreRange[0], Math.Min(bCScore, Parameters.General.BCScoreRange[2]));
            }
        }

        /// <summary>
        /// Gets the current fleece weight as proportion of fleece weight expected for age.
        /// </summary>
        public double ProportionFleeceAttained 
        {
            get
            {
                return Weight.FleeceWeightAsProportionOfSFW(Parameters);
            }
        }

        #endregion

        #region Classification properties

        // Ruminant classification provides a means of understanding the state of individuals in the model.
        // The various Ruminant.Class properties are used primarily for reporting at the end of the time step and are based on the underlying properties to determine status.
        // The class is calculated for every call as the status may have changed during the time step. 
        // A flag is set if the status (broad ruminant class) changes in a time step which permits the tracking of individuals moving between classes.
        // The classification now involves two parts
        // 1. The broad class of the individual (Suckling, Weaner, PreBreeder, Breeder)
        // 2. The status within the class (e.g. Sire, Sterile etc)
        // Class can be reported alone, with the status, and including sex at the start

        /// <summary>
        /// Gets the additional status provided along with a ruminant class to provide more information about the individual.
        /// </summary>
        public abstract string ClassStatus { get; }

        /// <summary>
        /// Gets a value indicating whether the value of the class changed (e.g. individual matured) in the current time step.
        /// </summary>
        public bool ClassChanged { get { return ruminantClassLastChanged == Parameters.Details.CurrentTimeStep.IntervalIndex; } }

        /// <summary>The index of the time step where the class last changed.</summary>
        private int ruminantClassLastChanged = 0;

        /// <summary>
        /// The class details.
        /// </summary>
        public (RuminantClass Name, string Status) ClassDetails { get; private set; } = new (RuminantClass.Suckling, "");

        /// <summary>
        /// Determines the current class and status of the individual prior to any reporting.
        /// </summary>
        public void SetClass()
        {
            // suckling
            // weaner
            // prebreeder
            // breeder
            RuminantClass name;
            if (IsSuckling)
                name = RuminantClass.Suckling;
            else if (IsWeaner)
                name = RuminantClass.Weaner;
            else if (IsMature)
                name = RuminantClass.Breeder;
            else
                name = RuminantClass.PreBreeder;

            string status = ClassStatus;
            if (name != ClassDetails.Name && ruminantClassLastChanged != Parameters.Details.CurrentTimeStep.IntervalIndex )
            {
                ruminantClassLastChanged = Parameters.Details.CurrentTimeStep.IntervalIndex;
            }
            if (name != ClassDetails.Name || status != ClassDetails.Status)
            {
                ClassDetails = new(name, ClassStatus);
            }
        }

        /// <summary>
        /// Gets the Ruminant class of this individual as a string.
        /// </summary>
        [FilterByProperty]
        public string Class
        {
            get
            {
                SetClass();
                return ClassDetails.Name.ToString();
            }
        }

        /// <summary>
        /// Gets the Ruminant class and additional status of this individual as a string.
        /// </summary>
        [FilterByProperty]
        public string FullClass
        {
            get
            {
                SetClass();
                if (ClassDetails.Status != "")
                    return $"{ClassDetails.Name}_{ClassDetails.Status}";
                else
                    return ClassDetails.Name.ToString();
            }
        }

        /// <summary>
        /// Gets a label combining sex and class for reporting.
        /// </summary>
        [FilterByProperty]
        public string SexAndClass
        {
            get
            {
                return $"{Sex}_{Class}";
            }
        }

        /// <summary>
        /// Gets a label combining sex and the full class details for reporting.
        /// </summary>
        [FilterByProperty]
        public string SexAndFullClass
        {
            get
            {
                return $"{Sex}_{FullClass}";
            }
        }

        /// <summary>
        /// Provides the transaction category.
        /// </summary>
        /// <param name="transactionStyle">A value specifying the style of transaction grouping.</param>
        /// <param name="pricingStyle">A value specifying the style of pricing if necessary.</param>
        /// <returns>Label to group by.</returns>
        public string GetTransactionCategory(RuminantTransactionsGroupingStyle transactionStyle, PurchaseOrSalePricingStyleType pricingStyle = PurchaseOrSalePricingStyleType.Both)
        {
            string result = "N/A";
            switch (transactionStyle)
            {
                case RuminantTransactionsGroupingStyle.Combined:
                    return "All";
                case RuminantTransactionsGroupingStyle.ByPriceGroup:
                    return Parameters.Details.GetPriceGroupOfIndividual(this, pricingStyle)?.Name ?? $"{pricingStyle}NotSet";
                case RuminantTransactionsGroupingStyle.ByClass:
                    return this.Class;
                case RuminantTransactionsGroupingStyle.ByFullClass:
                    return this.FullClass;
                case RuminantTransactionsGroupingStyle.BySexAndClass:
                    return this.SexAndClass;
                case RuminantTransactionsGroupingStyle.BySexAndFullClass:
                    return this.SexAndFullClass;
                default:
                    break;
            }
            return result;
        }

        #endregion

        /// <summary>
        /// Gets the intake as a proportion of the potential intake This includes milk for sucklings.
        /// </summary>
        [FilterByProperty]
        public double ProportionOfPotentialIntakeObtained
        {
            get
            {
                return Intake.ProportionOfPotentialIntakeObtained;
            }
        }

        // to do: remove this old Grow property and replace with ind.Intake.Solids.Actual
        /// <summary>
        /// Gets or sets the current monthly metabolic intake after crude protein adjustment (Grow v1).
        /// </summary>
        /// <units>kg/month</units>
        public double MetabolicIntake { get; set; }

        /// <summary>
        /// Gets or sets a value specifying a value to indicate if the individual is ready for sale.
        /// </summary>
        [FilterByProperty]
        public HerdChangeReason SaleFlag { get; set; } = HerdChangeReason.None;

        /// <summary>
        /// Gets an integer indicating the population change direction based on the sale flag.
        /// </summary>
        public int PopulationChangeDirection
        {
            get
            {
                return SaleFlag switch
                {
                    HerdChangeReason.None => 0,
                    HerdChangeReason.DiedUnderweight or
                    HerdChangeReason.DiedMortality or
                    HerdChangeReason.TradeSale or
                    HerdChangeReason.DryBreederSale or
                    HerdChangeReason.ExcessBreederSale or
                    HerdChangeReason.ExcessSireSale or
                    HerdChangeReason.MaxAgeSale or
                    HerdChangeReason.AgeWeightSale or
                    HerdChangeReason.ExcessPreBreederSale or
                    HerdChangeReason.Consumed or
                    HerdChangeReason.DestockSale or
                    HerdChangeReason.ReduceInitialHerd or
                    HerdChangeReason.MarkedSale or
                    HerdChangeReason.WeanerSale or
                    HerdChangeReason.DiedDystocia or
                    HerdChangeReason.DiedToxaemia => -1,
                    HerdChangeReason.Born or
                    HerdChangeReason.TradePurchase or
                    HerdChangeReason.BreederPurchase or
                    HerdChangeReason.SirePurchase or
                    HerdChangeReason.RestockPurchase or
                    HerdChangeReason.InitialHerd or
                    HerdChangeReason.FillInitialHerd => 1,
                    _ => 0,
                };
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is currently marked for sale.
        /// </summary>
        [FilterByProperty]
        public bool IsReadyForSale { get { return SaleFlag != HerdChangeReason.None; } }

        /// <summary>
        /// Provides method called on offspring when mother is lost (e.g. dies or sold).
        /// </summary>
        public void MotherLost()
        {
            Mother?.SucklingOffspringList.Remove(this);
            Mother = null;
        }

        /// <summary>
        /// Weans this individual.
        /// </summary>
        /// <param name="report">A value indicating whether to report the weaning event.</param>
        /// <param name="reason">The reason for weaning.</param>
        /// <param name="date">The date.</param>
        public void Wean(bool report, string reason, DateTime date)
        {
            dateOfWeaning = date;
            daysInTimeStepSuckling = 0;
            if (Mother != null)
            {
                Mother.SucklingOffspringList.Remove(this);
                Mother.NumberOfWeaned++;
                if (Mother.NumberOfSucklings == 0)
                {
                    Mother.DaysLactatingInTimeStep = 0;
                }
            }

            if (report)
            {
                RuminantReportItemEventArgs args = new()
                {
                    RumObj = this,
                    Category = reason
                };
                (this.Parameters.Details.Parent as RuminantHerd).OnWeanOccurred(args);
            }
        }

        /// <summary>
        /// Gets the age when individual must be weaned (natural weaning).
        /// </summary>
        public int AgeToWeanNaturally
        {
            get
            {
                return MathUtilities.FloatsAreEqual(Parameters.General.NaturalWeaningAge.InDays, 0) ? Parameters.General.GestationLength.InDays : Parameters.General.NaturalWeaningAge.InDays;
            }
        }

        /// <summary>
        /// Gets the milk production currently available for each offspring from mother (MJ day-1).
        /// </summary>
        public double MothersMilkProductionAvailable
        {
            get
            {
                double milk = 0;
                if (this.Mother != null)
                {
                    // same location as mother and not isolated
                    if (this.Location == this.Mother.Location)
                    {
                        // distribute milk between offspring
                        int offspring = (this.Mother.SucklingOffspringList.Count <= 1) ? 1 : this.Mother.SucklingOffspringList.Count;
                        milk = this.Mother.Milk.ProductionRate / offspring;
                    }
                }
                return milk;
            }
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="Ruminant"/> class with the specified parameters.
        /// </summary>
        /// <remarks>
        /// This represents creating individual ruminants at the start of the simulation or from purchases.
        /// </remarks>
        /// <param name="date">The date of creation.</param>
        /// <param name="setParams">The breed parameters for the individual.</param>
        /// <param name="setAge">The age (days) of the individual.</param>
        /// <param name="setWeight">The weight of the individual at creation.</param>
        /// <param name="id">Unique id for individual (null if id not required e.g. purchases).</param>
        /// <param name="cohort">The cohort details for the individual.</param>
        /// <param name="initialAttributes">The initial attributes specified for the individual.</param>
        public Ruminant(DateTime date, RuminantParameters setParams, int setAge, double setWeight, int? id, RuminantTypeCohort cohort, IEnumerable<ISetAttribute> initialAttributes = null)
        {
            if (setParams is null)
                throw new Exception("Attempted to create a ruminant with no breed parameters provided");

            ID = id ?? 0;

            Parameters = setParams;
            double birthScalar = Parameters.General?.BirthScalar[RuminantFemale.PredictNumberOfSiblingsFromBirthOfIndividual((Parameters.General?.MultipleBirthRate ?? null)) - 1] ?? 0.07;

            if (birthScalar <= 0 || birthScalar > 1)
            {
                throw new Exception($"Attempted to create a ruminant from [r={cohort.NameWithParent}] with invalid birth scalar [{birthScalar}].{Environment.NewLine}Expected 0 > birth scalar <= 1. Check BirthScalar property of [r={cohort.Parent.Parent.Name}] ");
            }
            
            // create weight info object and set birth weight
            Weight = new(this, birthScalar * Parameters.General.SRWFemale);

            Weight.SetStandardReferenceWeight();

            Energy = new RuminantInfoEnergy(this);

            DateOfBirth = date.AddDays(-1 * setAge);
            DateEnteredSimulation = date;

            int weanAge = AgeToWeanNaturally;
            if ((date - DateOfBirth).TotalDays > weanAge)
            {
                dateOfWeaning = DateOfBirth.AddDays(weanAge);
            }

            // if setWeight is zero we need to set weight to normalised weight.
            if (setWeight <= 0)
            {
                setWeight = CalculateNormalisedWeight(setAge, true);
            }

            // This assumes set weight is the fleece free body weight
            // Empty body weight to live weight assumes 1.09 conversion factor when no GrowPF parameters provided.
            // must be before AgeInDays is set to ensure normalised weight is calculated correctly
            Weight.SetInitialBaseWeight(setWeight);

            // can we update age here after weight and setMature?
            AgeInDays = setAge;

            // determine fat and protein are required and adjust weight if needed
            cohort?.AssociatedHerd?.RuminantGrowActivity?.SetInitialFatProtein(this, cohort, setWeight);

            Weight.SetProteinMassAtSRW();

            // add fleece if required, may need weight to be set first so done here
            if (Parameters.General.IncludeWool && cohort.ProportionFleecePresent > 0)
            {
                Weight.WoolClean.Set(Weight.RelativeSize * Parameters.GrowPF_CW.StandardFleeceWeight * cohort.ProportionFleecePresent);
                Weight.Wool.Set(Weight.WoolClean.Amount / Parameters.GrowPF_CW.CleanToGreasyCRatio_CW3);
                Weight.UpdateLiveWeight();

                // TODO: this adds fleece onto the specified weight, rather than including the specified fleece weight in the supplied weight.
                // this should be called base weight (no fleece) in cohort.
            }

            // need to determine if this initial individual is mature before age is set and Ruminant.UpdateBreedingDetails is called to define oestrus, pregnancy and lactation
            if (IsWeaned && Weight.Live >= Parameters.General.MinimumSizeForMaturityFemale * Weight.StandardReferenceWeight)
            {
                SetMature();
            }

            Attributes = new IndividualAttributeList();

            if (cohort?.Suckling??false)
            {
                if (AgeInDays >= ((setParams.General.NaturalWeaningAge.InDays == 0) ? setParams.General.GestationLength.InDays : setParams.General.NaturalWeaningAge.InDays))
                {
                    string limitString = (setParams.General.NaturalWeaningAge.InDays == 0) ? $"gestation length [{setParams.General?.GestationLength ?? "Unknown"}]" : $"natural weaning age [{setParams.General.NaturalWeaningAge.InDays}]";
                    string warn = $"Individuals older than {limitString} cannot be assigned as suckling [r={cohort.NameWithParent}]{Environment.NewLine}These individuals have not been assigned suckling.";
                    cohort.Warnings.CheckAndWrite(warn, cohort.Summary, cohort, MessageType.Warning);
                }
            }
            else
            {
                // the user has specified that this individual is not suckling, but it is younger than the weaning age, so wean today with no reporting.
                if (!IsWeaned)
                    Wean(false, string.Empty, date);
            }

            // initialise attributes
            if (initialAttributes is null) return;

            foreach (ISetAttribute item in initialAttributes)
                this.AddNewAttribute(item);

        }

        /// <summary>
        /// Initialises a new instance of the <see cref="Ruminant"/> class assuming a birth with details provided by the
        /// mother.
        /// </summary>
        /// <param name="id">Unique id for individual.</param>
        /// <param name="mother">The mother of newborn.</param>
        /// <param name="growActivity">
        /// Ruminant Grow Activity to provide fat and protein allocation if needed.
        /// </param>
        public Ruminant(int id, RuminantFemale mother, IRuminantActivityGrow growActivity)
        {
            // GrowPF Activity will have the weight.fetus.amount set before births
            // Grow will not have any fetus or conceptus weight set so needs to use expected weight

            double weight = mother.Weight.Fetus?.Amount??0;
            double expectedWeight = mother.ScaledBirthWeight;
            if (weight == 0)
                weight = expectedWeight;
            
            // previous calculation of expected weight, updated code will alter the birthweight calculation for CLEM.Grow
            ID = id;
            Parameters = new RuminantParameters(mother.Parameters);
            Location = mother.Location;
            Mother = mother;
            SaleFlag = HerdChangeReason.Born;

            Weight = new(this, weight);

            Energy = new RuminantInfoEnergy(this);

            // pass to ruminant grow activity to determine how to set protein and fat at birth where the newborn has access to mother's properties
            Weight.SetStandardReferenceWeight();
            growActivity?.SetProteinAndFatAtBirth(this, weight);

            if (growActivity.IncludeFatAndProtein)
            {
                Weight.Adjust();
            }
            else
            {
                // Empty body weight to live weight assumes 1.09 conversion factor when no GrowPF parameters provided.
                Weight.SetInitialBaseWeight(weight);
            }

            // must get set after weight and birth weight are assigned in order to calculate normalised weight correctly
            AgeInDays = 0;
            DateOfBirth = mother.BirthDueDate;
            DateEnteredSimulation = DateOfBirth;
            daysInTimeStepSuckling = Convert.ToInt32((Parameters.Details.CurrentTimeStep.TimeStepEnd - DateOfBirth).TotalDays) + 1;

            // add attributes inherited from mother
            foreach (var attribute in mother.Attributes.Items.Where(a => a.Value is not null))
                AddInheritedAttribute(attribute);

            // create freemartin if needed (not allowed if no breeding params provided)
            if (Sex == Sex.Female && (Parameters.Breeding?.AllowFreemartins ?? false) && mother.MixedSexMultipleFetuses)
                AddNewAttribute(new SetAttributeWithValue() { AttributeName = "Freemartin", Category = RuminantAttributeCategoryTypes.Sterilise_Freemartin });

            // probability of dystocia (mortality flag for newborn based on birth difficulties)
            double dystociaRate = 0;
            if (Parameters.Breeding.DystociaCoefficients.Sum() != 0)
            {
                dystociaRate = StdMath.SIG(weight / expectedWeight *
                                       Math.Max(Weight.RelativeCondition, 1.0), Parameters.Breeding.DystociaCoefficients);
            }
            if (MathUtilities.IsLessThan(RandomNumberGenerator.Generator.NextDouble(), dystociaRate))
            {
                Died = true;
                SaleFlag = HerdChangeReason.DiedDystocia;
                AddNewAttribute(new SetAttributeWithValue() { AttributeName = "Dystocia", Category = RuminantAttributeCategoryTypes.None });
            }

            // add fleece expected from 1 day old individual if required
            if (Parameters.General.IncludeWool)
            {
                Weight.WoolClean.Set(Weight.FleeceWeightExpectedByAge());
                Weight.Wool.Set(Weight.WoolClean.Amount / Parameters.GrowPF_CW.CleanToGreasyCRatio_CW3);
            }
            // need to include wool
            Weight.UpdateLiveWeight();
        }

        /// <summary>
        /// Constructor to create an empty ruminant with a specified id for reporting once dead.
        /// </summary>
        /// <param name="id">Unique id for individual.</param>
        public Ruminant(int id)
        {
            ID = id;
        }

        /// <summary>
        /// Provides factory for creating a Ruminant based on values provided from a ruminant cohort.
        /// </summary>
        /// <param name="sex">A value in the <see cref="Sex"/> enumeration representing the sex.</param>
        /// <param name="date">The date.</param>
        /// <param name="parameters">The parameters component to use.</param>
        /// <param name="age">The age.</param>
        /// <param name="weight">The weight.</param>
        /// <param name="id">The unique id.</param>
        /// <param name="cohortDetails">The cohortDetails.</param>
        /// <param name="initialAttributes">The initialAttributes.</param>
        /// <param name="previousConception">The previousConception.</param>
        /// <returns>The new ruminant.</returns>
        public static Ruminant Create(Sex sex, DateTime date, RuminantParameters parameters, int age, double weight = 0, int? id = null, RuminantTypeCohort cohortDetails = null, IEnumerable<ISetAttribute> initialAttributes = null, SetPreviousConception previousConception = null)
        {
            if (sex == Sex.Male)
                return new RuminantMale(date, parameters, age, weight, id, cohortDetails, initialAttributes);
            else
                return new RuminantFemale(date, parameters, age, weight, id, cohortDetails, initialAttributes, previousConception);
        }

        /// <summary>
        /// Provides factory for creating a new born Ruminant based on details obtained from mother.
        /// </summary>
        /// <param name="sex">The sex.</param>
        /// <param name="id">The id.</param>
        /// <param name="mother">The mother.</param>
        /// <param name="growthActivity">
        /// Ruminant Grow Activity to provide fat and protein allocation if needed..
        /// </param>
        /// <returns>The new individual.</returns>
        public static Ruminant Create(Sex sex, int id, RuminantFemale mother, IRuminantActivityGrow growthActivity)
        {
            if (sex == Sex.Male)
                return new RuminantMale(id, mother, growthActivity);
            else
                return new RuminantFemale(id, mother, growthActivity);
        }

        /// <summary>
        /// Adds an inherited attribute to an individual with ability to modify properties associated with the genotype.
        /// </summary>
        /// <param name="attribute">Base attribute from mother.</param>
        public void AddInheritedAttribute(KeyValuePair<string, IIndividualAttribute> attribute)
        {
            // get inherited value
            IIndividualAttribute indAttribute = attribute.Value.GetInheritedAttribute() as IIndividualAttribute;

            // is this a property attribute that may modify the individuals parameter set?
            if(indAttribute?.SetAttributeSettings is SetAttributeWithProperty)
            {
                // has the value changed from that in the breed params provided to the individual?
                if (indAttribute.StoredValue != (attribute.Value.SetAttributeSettings as SetAttributeWithProperty).RuminantPropertyInfo.GetValue(this))
                {
                    // is this still the shared breed params with the mother
                    if(Parameters.Details != Mother.Parameters.Details)
                    {
                        // create deep copy of BreedParams


                    }
                    // update breedparams property to the new value
                    (attribute.Value.SetAttributeSettings as SetAttributeWithProperty).RuminantPropertyInfo.SetValue(this, indAttribute.StoredValue);
                }
            }
            Attributes.Add(attribute.Key, indAttribute);
        }

        /// <summary>
        /// Adds a new attribute to an individual with ability to modify properties associated with the genotype.
        /// </summary>
        /// <param name="attribute">Base attribute from mother.</param>
        public void AddNewAttribute(ISetAttribute attribute)
        {
            if (attribute is SetAttributeWithValue att)
                Sterilise(att.Category);

            // get inherited value
            IIndividualAttribute indAttribute = attribute.GetAttribute(true);

            // if it requires a property modifier then create new modified breed parameters

            // if breed parameters equals mother's create deep copy

            // update breed parameters

            // save breed params to individual

            Attributes.Add(attribute.AttributeName, indAttribute); 
        }

        /// <summary>
        /// Adds a new attribute to this individual's list.
        /// </summary>
        /// <param name="tag">Attribute label.</param>
        /// <param name="category">A value indicating the attribute category type.</param>
        /// <param name="value">Value to set or change.</param>
        public void AddNewAttribute(string tag, RuminantAttributeCategoryTypes category, IIndividualAttribute value = null)
        {
            Sterilise(category);
            Attributes.Add(tag, value);
        }

        /// <summary>Sterilises the individual based on category type.</summary>
        /// <param name="category">A value indicating the attribute category type.</param>
        private void Sterilise(RuminantAttributeCategoryTypes category)
        {
            switch (category)
            {
                case RuminantAttributeCategoryTypes.None:
                    break;
                case RuminantAttributeCategoryTypes.Sterilise_Castrate:
                    if (Sex == Sex.Male)
                        Sterilise(true);
                    break;
                case RuminantAttributeCategoryTypes.Sterilise_Freemartin:
                case RuminantAttributeCategoryTypes.Sterilise_Spay:
                case RuminantAttributeCategoryTypes.Sterilise_Webb:
                    if (Sex == Sex.Female)
                        Sterilise(false);
                    break;
                default:
                    break;
            }
        }
    }

    /// <summary>
    /// Represents the sex of individuals.
    /// </summary>
    public enum Sex
    {
        /// <summary>
        /// Female.
        /// </summary>
        Female,
        /// <summary>
        /// Male.
        /// </summary>
        Male
    };

}

