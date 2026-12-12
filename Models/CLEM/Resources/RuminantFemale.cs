using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.Core;
using APSIM.Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Models.CLEM.Extras;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents individual female ruminant.
    /// </summary>
    [Serializable]
    public class RuminantFemale : Ruminant
    {
        /// <summary>A list of all dates the female is in heat for the current time step.</summary>
        private readonly List<(DateTime InHeatDate, DateTime OestrusDate)> inHeatDetails = [];
        
        /// <summary>The next oestrus date.</summary>
        private DateTime nextOestrusDate = default;
        
        /// <summary>The days in time step pregnant.</summary>
        private int daysInTimeStepPregnant = 0;
        
        /// <summary>The days in time step lactating.</summary>
        private int daysInTimeStepLactating = 0;

        /// <summary>
        /// Gets or sets the number of days lactating in the time step.
        /// </summary>
        public int DaysLactatingInTimeStep { get { return daysInTimeStepLactating; } set { daysInTimeStepLactating = value; } }

        /// <summary>
        /// Gets the number of days pregnant in the time step.
        /// </summary>
        [FilterByProperty]
        public int DaysPregnantInTimeStep { get { return daysInTimeStepPregnant; } }

        /// <summary>
        /// Gets a value indicating whether is female mature and cycling?.
        /// </summary>
        public bool IsOestrusCycling { get { return nextOestrusDate != default; } }

        /// <summary>
        /// Gets the next Oestrus date.
        /// </summary>
        public DateTime NextOestrusDate { get { return nextOestrusDate; } }

        /// <summary>
        /// A list of all dates the female is in heat for the current time step.
        /// </summary>
        public List<(DateTime inHeatDate, DateTime OestrusDate)> InHeatDetails { get { return inHeatDetails; } }

        /// <inheritdoc/>
        public override Sex Sex { get { return Sex.Female; } }

        /// <inheritdoc/>
        public override string ClassStatus
        {
            get
            {
                if (IsSterilised == false)
                {
                    return "";
                }

                // report type of sterilized
                if (IsSpayed)
                {
                    return "Sterile_Spayed";
                }
                if (Attributes.Exists("Freemartin"))
                {
                    return "Sterile_Freemartin";
                }
                return "Sterile_Webbed";
            }
        }

        /// <inheritdoc/>
        [FilterByProperty]
        public override string BreedingStatus
        {
            get
            {
                if (IsLactating)
                {
                    if (IsPregnant)
                    {
                        return "Pregnant:Lactating";
                    }
                    return "Lactating";
                }
                else if (IsPregnant)
                {
                    return "Pregnant";
                }
                else if (IsBreeder)
                {
                    if (IsAbleToBreed)
                    {
                        switch (LastConceptionStatus)
                        {
                            case ConceptionStatus.Failed:
                            case ConceptionStatus.Unsuccessful:
                            case ConceptionStatus.NotMated:
                            case ConceptionStatus.NotAvailable:
                            case ConceptionStatus.NotReady:
                                return LastConceptionStatus.ToString();
                            case ConceptionStatus.Weaned:
                            case ConceptionStatus.NoBreeding:
                                return "Unmated";
                            default:
                                break;
                        }
                    }
                }
                return "NotReady";
            }
        }

        /// <summary>
        /// Gets a value indicating whether the female has been webbed.
        /// </summary>
        [FilterByProperty]
        public bool IsWebbed { get { return IsSterilised && Attributes.Exists("Webbed"); } }

        /// <summary>
        /// Gets a value indicating whether the female has been spayed.
        /// </summary>
        [FilterByProperty]
        public bool IsSpayed { get { return IsSterilised && Attributes.Exists("Spayed"); } }

        /// <summary>
        /// Gets a value indicating whether the female is weaned, of minimum breeding age and weight, and not sterilised.
        /// </summary>
        [FilterByProperty]
        public bool IsBreeder
        {
            get
            {
                return IsWeaned && !IsSterilised && IsMature;
            }
        }

        /// <inheritdoc/>
        public override bool IsAbleToBreed
        {
            get
            {
                return (IsOestrusCycling && InHeatDetails.Count > 0);
            }
        }

        /// <summary>
        /// Gets a value indicating whether this female is a heifer (i.e. less than min breed age and no offspring).
        /// </summary>
        [FilterByProperty]
        public bool IsHeifer
        {
            get
            {
                // wiki - weaned, no calf, <3 years. We use the ageAtFirstMating
                // AL updated 28/10/2020. Removed ( && Age < MinimumAge1stMating ) as a heifer can be more than this age if first preganancy failed or missed.
                // this was a misunderstanding on my part.
                return (IsWeaned && NumberOfBirths == 0);
            }
        }

        /// <summary>
        /// Gets a value indicating whether if this female is a weaned but less than age at first mating.
        /// </summary>
        [FilterByProperty]
        public bool IsPreBreeder
        {
            get
            {
                return (IsWeaned && !IsMature);
            }
        }

        /// <summary>The date of last birth.</summary>
        private DateTime dateOfLastBirth = default;
        
        /// <summary>The date of last conception.</summary>
        private DateTime dateOfLastConception = default;

        /// <summary>
        /// Gets the date of last birth.
        /// </summary>
        public DateTime DateOfLastBirth { get { return dateOfLastBirth; } }

        /// <summary>
        /// Sets the date of last birth.
        /// </summary>
        /// <param name="date">The date.</param>
        public void SetDateOfLastBirth(DateTime date)
        {
            dateOfLastBirth = date;
        }

        /// <summary>
        /// Gets the date of last conception.
        /// </summary>
        public DateTime DateOfLastConception { get { return dateOfLastConception; } }

        /// <summary>
        /// Sets the date of last conception.
        /// </summary>
        /// <param name="date">The date.</param>
        public void SetDateOfLastConception(DateTime date)
        {
            dateOfLastConception = date;
        }

        /// <summary>
        /// Gets or sets the number of births for the female (twins = 1 birth).
        /// </summary>
        [FilterByProperty]
        public int NumberOfBirths { get; set; }

        /// <summary>
        /// Gets or sets the number of fetuses conceived in last conception.
        /// </summary>
        [FilterByProperty]
        public int NumberOfFetuses { get; set; }

        /// <summary>
        /// Gets the number of current sucklings.
        /// </summary>
        [FilterByProperty]
        public int NumberOfSucklings { get { return SucklingOffspringList.Count; } }

        /// <summary>
        /// Gets or sets the number of offspring for the female.
        /// </summary>
        [FilterByProperty]
        public int NumberOfOffspring { get; set; }

        /// <summary>
        /// Gets or sets the number of weaned offspring for the female.
        /// </summary>
        [FilterByProperty]
        public int NumberOfWeaned { get; set; }

        /// <summary>
        /// Gets or sets the number of conceptions for the female.
        /// </summary>
        [FilterByProperty]
        public int NumberOfConceptions { get; set; }

        /// <summary>
        /// Gets or sets the number of births this time step.
        /// </summary>
        public int NumberOfBirthsThisTimestep { get; set; }

        /// <summary>
        /// Gets or sets the weight at time of conception.
        /// </summary>
        public double WeightAtConception { get; set; }

        /// <summary>
        /// Gets or sets the live weight at parturition.
        /// </summary>
        public double WeightAtParturition { get; set; }

        /// <summary>
        /// Gets the highest weight achieved when not pregnant.
        /// </summary>
        public double HighWeightWhenNotPregnant { get; private set; }

        /// <summary>
        /// Gets or sets the empty Body Mass at 70% of pregnancy.
        /// </summary>
        public double EBMAt70PctPregnant { get; set; }

        /// <summary>
        /// Gets or sets the previous conception rate.
        /// </summary>
        public double PreviousConceptionRate { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style of last mating.
        /// </summary>
        [FilterByProperty]
        public MatingStyle LastMatingStyle { get; set; } = MatingStyle.NotMated;

        /// <summary>
        /// Gets or sets a value specifying the last conception status.
        /// </summary>
        [FilterByProperty]
        public ConceptionStatus LastConceptionStatus { get; set; } = ConceptionStatus.NotReady;

        /// <summary>
        /// Gets the number of days from conception to the start of the current time step.
        /// </summary>
        public double DaysPregnant
        {
            get
            {
                if (IsPregnant)
                    return DaysSince(RuminantTimeSpanTypes.Conceived, 0.0);
                else
                    return 0;
            }
        }

        /// <summary>
        /// Gets a value indicating whether birth is due this time step.
        /// </summary>
        /// <remarks>
        /// Knows whether the fetus(es) have survived.
        /// </remarks>
        public bool IsBirthDue { get; private set; }

        /// <summary>
        /// Gets the date births are due or Default(Date) if not pregnant.
        /// </summary>
        public DateTime BirthDueDate { get; private set; } = default;

        /// <summary>
        /// Gets the difference in days between expected birth due date and the start of the time step when due.
        /// </summary>
        public int LastBirthOffsetDays { get; private set; } = 0;

        /// <summary>
        /// Provides proportion of pregnancy achieved.
        /// </summary>
        /// <param name="offset">The offset.</param>
        /// <returns>Last birth offset.</returns>
        public double ProportionOfPregnancy(double offset = 0)
        {
            if (IsPregnant)
                return Math.Min(1.0, (DaysSince(RuminantTimeSpanTypes.Conceived, 0.0) + offset) / Parameters.General.GestationLength.InDays);
            return 0;
        }

        /// <summary>
        /// Gets the days since last birth.
        /// </summary>
        [FilterByProperty]
        public double DaysSinceLastBirth
        {
            get
            {
                return DaysSince(RuminantTimeSpanTypes.GaveBirth, double.PositiveInfinity);
            }
        }

        /// <summary>
        /// Gets the days since last conceived.
        /// </summary>
        [FilterByProperty]
        public double DaysSinceLastConceived
        {
            get
            {
                return DaysSince(RuminantTimeSpanTypes.Conceived, 0);
            }
        }

        /// <summary>
        /// Gets or sets an activity pre-calculated conception rate.
        /// </summary>
        public double? ActivityDeterminedConceptionRate { get; set; }

        /// <summary>
        /// Gets a value indicating whether the individual is pregnant.
        /// </summary>
        [FilterByProperty]
        public bool IsPregnant
        {
            get
            {
                return daysInTimeStepPregnant > 0 || CarryingCount > 0;
            }
        }

        /// <summary>
        /// Gets the current birth scalar based on number of fetus carried.
        /// </summary>
        [FilterByProperty]
        public double CurrentBirthScalar
        {
            get
            {
                if (NumberOfFetuses > 0)
                    return Parameters.General.BirthScalar[NumberOfFetuses - 1];
                return 0;
            }
        }

        /// <summary>Gets or sets the sex of each fetus.</summary>
        private List<Sex> Fetuses { get; set; } = [];

        /// <summary>
        /// Adds a fetus to female conception.
        /// </summary>
        /// <param name="sex">A value specifying the sex of the fetus.</param>
        public void AddFetus(Sex sex)
        {
            Fetuses.Add(sex);
            if (Fetuses.Count == 1)
            {
                NumberOfFetuses = 1;
                MixedSexMultipleFetuses = false;
                return;
            }
            MixedSexMultipleFetuses = Fetuses.Distinct().Count() > 1;
            NumberOfFetuses = Fetuses.Count;
        }

        /// <summary>
        /// Gets a value indicating whether the fetuses of a multiple birth mixed sex.
        /// </summary>
        public bool MixedSexMultipleFetuses { get; private set; }

        /// <summary>
        /// Gets the number of fetuses being carried.
        /// </summary>
        public int CarryingCount { get { return Fetuses.Count; } }

        /// <summary>
        /// Gets a value indicating whether the last pregnancy was successful.
        /// </summary>
        public bool SuccessfulPregnancy
        {
            get
            {
                return TimeSince(RuminantTimeSpanTypes.Conceived, DateOfLastBirth).Days == Parameters.General.GestationLength.InDays;
            }
        }

        /// <summary>
        /// Gets the predicted birth weight of offspring scaled by mother's relative weight.
        /// </summary>
        public double ScaledBirthWeight
        {
            get
            {
                if (NumberOfFetuses > 0)
                    return (1 - Parameters.General.EffectRelativeSizeBirthWeight_CP4 + (Parameters.General.EffectRelativeSizeBirthWeight_CP4 * Weight.RelativeSize)) * CurrentBirthScalar * Weight.StandardReferenceWeight;
                return 0;
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is lactating.
        /// </summary>
        [FilterByProperty]
        public bool IsLactating
        {
            get
            {
                // daysInTimeStepLactating is determined in UpdateBreedingDetails calculated as an individual ages
                // sucklings, milking and total milking days are accounted for in UpdateBreedingDetails
                // Births occur before lactation is calculated so there should not be any occasion where lactation days are > 0 with no sucklings present.

                return daysInTimeStepLactating > 0;
            }
        }

        /// <summary>
        /// Gets or sets the lactation details.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public RuminantInfoLactation Milk { get; set; } = new RuminantInfoLactation();

        /// <summary>
        /// Gets or sets the relative condition at birth.
        /// </summary>
        public double RelativeConditionAtParturition { get; set; }

        /// <summary>
        /// Gets or sets a list of individuals currently suckling this female.
        /// </summary>
        public List<Ruminant> SucklingOffspringList { get; set; }

        /// <summary>
        /// Clears all breeding details.
        /// </summary>
        public void DisableBreeding()
        {
            nextOestrusDate = default;
            daysInTimeStepPregnant = 0;
            daysInTimeStepLactating = 0;
        }

        /// <summary>
        /// Clears details after a failed mating.
        /// </summary>
        public void MatingFailed()
        {
            daysInTimeStepLactating = 0;
        }

        /// <inheritdoc/>
        public override void UpdateBreedingDetails()
        {
            // This method is called on any update to age
            // This will occur at the start of each time step called by the RuminantType resource before any activities.
            // Mothers will always be processed before offspring due to the order of creation in the herd, so we can be assured mother's details are known when considering sucklings.

            if (IsSterilised || Parameters.Details.CurrentTimeStep is null)
            {
                return;
            }

            IsBirthDue = false;
            int daysAgo;

            // check for re-start of oestrus cycle after pregnancy
            if (IsMature)
            {
                // reset partial timestep trackers that will be applied when a birth occurs
                daysInTimeStepLactating = 0;

                // calculate number of days in time-step pregnant
                if (BirthDueDate != default && BirthDueDate >= Parameters.Details.CurrentTimeStep.TimeStepStart)
                {
                    daysInTimeStepPregnant = Parameters.Details.CurrentTimeStep.Interval;
                    if (BirthDueDate <= Parameters.Details.CurrentTimeStep.TimeStepEnd)
                    {
                        // births are now trimmed to the start of the time step 
                        // TimeStepForcedBirthOffsetDays provides the difference between the expected birth date and the start of the time step
                        LastBirthOffsetDays = (int)((Parameters.Details.CurrentTimeStep.TimeStepStart - BirthDueDate).TotalDays);
                        BirthDueDate = Parameters.Details.CurrentTimeStep.TimeStepStart;
                        daysInTimeStepPregnant = 0;
                        daysInTimeStepLactating = Parameters.Details.CurrentTimeStep.Interval;
                        IsBirthDue = true;
                    }
                }
                else
                {
                    daysInTimeStepPregnant = 0;
                }
                // check if birth due and use BirthDueDate otherwise date of last birth
                // this is not called if birth is due this month as caclulated in if statement above
                if (NumberOfSucklings > 0 || Milk.MilkingPerformed)
                {
                    daysInTimeStepLactating = 0;
                    DateTime endOfMilking = DateOfLastBirth.AddDays(Parameters.Lactation.MilkingDays);

                    if (endOfMilking >= Parameters.Details.CurrentTimeStep.TimeStepEnd)
                    {
                        daysInTimeStepLactating = Parameters.Details.CurrentTimeStep.Interval;
                    }
                    else if (endOfMilking >= Parameters.Details.CurrentTimeStep.TimeStepStart)
                    {
                        daysInTimeStepLactating = (int)(endOfMilking - Parameters.Details.CurrentTimeStep.TimeStepStart).TotalDays + 1;
                    }
                }

                // check for start of oestrus cycling after births
                if (nextOestrusDate == default && !IsBirthDue && !IsPregnant)
                {
                    int offset = Parameters.Breeding.DaysLastBirthToStartOestrus - (Parameters.Breeding.OestrusCycleLength - Parameters.Breeding.DaysInHeat);
                    daysAgo = DaysSince(RuminantTimeSpanTypes.GaveBirth, offset) - offset;
                    if (daysAgo >= 0)
                    {
                        nextOestrusDate = Parameters.Details.CurrentTimeStep.TimeStepStart.AddDays(daysAgo);
                    }
                }

                if (IsOestrusCycling)
                {
                    UpdateInHeatDetailsForTimeStep();
                }
                else
                {
                    if (InHeatDetails.Count > 0 && Parameters.Details.CurrentTimeStep.TimeStepStart > DateOfLastConception)
                    {
                        InHeatDetails.Clear();
                    }
                }
                return;
            }

            // check if natural weaning occurs and update suckling days and mother's lactation days accordingly.
            CheckWeanedStatus();

            // check for maturity conditions being met and start oestrus cycle
            daysAgo = 0;
            // check size
            if (IsWeaned && Weight.Live >= Parameters.General.MinimumSizeForMaturityFemale * Weight.StandardReferenceWeight)
            {
                // calculate days ago for weight attained
                // calculate proportion of timestep where weight was below minimum size
                if (Weight.Previous > 0 && Weight.Previous < Parameters.General.MinimumSizeForMaturityFemale * Weight.StandardReferenceWeight)
                {
                    daysAgo = Math.Max(daysAgo, (int)Math.Floor((Weight.Live - (Parameters.General.MinimumSizeForMaturityFemale * Weight.StandardReferenceWeight)) / (Weight.Live - Weight.Previous) * Parameters.Details.CurrentTimeStep.Interval));
                }
                SetMature();
                if (!IsPregnant)
                {
                    nextOestrusDate = Parameters.Details.CurrentTimeStep.TimeStepStart.AddDays((Parameters.Breeding.OestrusCycleLength - 1) - Parameters.Breeding.DaysInHeat - daysAgo);
                }
            }
        }

        /// <summary>
        /// Calculates the dates and cycle id for oestrus cycle within the current time step.
        /// </summary>
        public void UpdateInHeatDetailsForTimeStep()
        {
            // move cycle forward by length across or later than start of current time-step
            while (nextOestrusDate.AddDays(Parameters.Breeding.DaysInHeat - 1) < Parameters.Details.CurrentTimeStep.TimeStepStart)
            {
                nextOestrusDate = nextOestrusDate.AddDays(Parameters.Breeding.OestrusCycleLength);
            }

            // remove entries expired
            inHeatDetails.RemoveAll(x => x.InHeatDate < Parameters.Details.CurrentTimeStep.TimeStepStart);

            // add next entries
            for (int day = 0; day < Parameters.Details.CurrentTimeStep.Interval; day++)
            {
                DateTime timeStepDate = Parameters.Details.CurrentTimeStep.TimeStepStart.AddDays(day);
                if (timeStepDate >= nextOestrusDate & timeStepDate <= nextOestrusDate.AddDays(Parameters.Breeding.DaysInHeat-1))
                {
                    inHeatDetails.Add((timeStepDate, nextOestrusDate));
                }

                if (timeStepDate >= nextOestrusDate.AddDays(Parameters.Breeding.DaysInHeat - 1))
                {
                    nextOestrusDate = nextOestrusDate.AddDays(Parameters.Breeding.OestrusCycleLength);
                }
            }
        }

        /// <summary>
        /// Cancels the current oestrus cycle based on an unsuccessful mating.
        /// </summary>
        public void CancelOestrusCycle()
        {
            DateTime currentCycleDate = InHeatDetails.FirstOrDefault().OestrusDate;
            InHeatDetails.RemoveAll(a => a.OestrusDate == currentCycleDate);
        }


        /// <summary>
        /// Tracks the highest weight of a female when not pregnant.
        /// </summary>
        /// <param name="weight">The weight achieved.</param>
        public void UpdateHighWeightWhenNotPregnant(double weight)
        {
            if(!IsPregnant)
            {
                HighWeightWhenNotPregnant = Math.Max(HighWeightWhenNotPregnant, weight);
            }
        }

        /// <summary>
        /// Calculates the number of offspring this pregnancy given multiple offspring rates.
        /// </summary>
        /// <returns>The number of offspring.</returns>
        public int CalulateNumberOfOffspringThisPregnancy()
        {
            int birthCount = 1;
            if (Parameters.General.MultipleBirthRate != null)
            {
                double rnd = RandomNumberGenerator.Generator.NextDouble();
                double birthProb = 0;
                foreach (double i in Parameters.General.MultipleBirthRate)
                {
                    birthCount++;
                    birthProb += i;
                    if (rnd <= birthProb)
                    {
                        return birthCount;
                    }
                }
                birthCount = 1;
            }
            return birthCount;
        }

        /// <summary>
        /// Predicts how many individuals were in the birth for a random individual.
        /// </summary>
        /// <param name="mutibirthrates">The mutibirthrates.</param>
        /// <returns>Number of individuals from birth.</returns>
        public static int PredictNumberOfSiblingsFromBirthOfIndividual(double[] mutibirthrates)
        {
            int[] number = new int[mutibirthrates.Length + 1];
            number[0] = Convert.ToInt32((1- mutibirthrates.Sum())*1000);
            for (int i = 0; i < mutibirthrates.Length; i++)
                number[i+1] = number[i] + Convert.ToInt32(1000 * mutibirthrates[i]*(i+2));

            int rnd = 0;
            if (RandomNumberGenerator.IsAvailable)
            {
                rnd = RandomNumberGenerator.Generator.Next(1, number.Last());
            }

            int j = 0;
            while (j < number.Length && rnd > number[j])
                j++;
            return j + 1;
        }


        /// <summary>
        /// Removes one offspring that dies between conception and death.
        /// </summary>
        /// <param name="date">The date.</param>
        public void OneFetusDies(DateTime date)
        {
            Fetuses.RemoveAt(0);
            NumberOfFetuses = Fetuses.Count;
            if (Fetuses.Count == 0)
                dateOfLastBirth = date;
        }

        /// <summary>
        /// Handles conception changes.
        /// </summary>
        /// <param name="number">The number of offspring.</param>
        /// <param name="rate">The conception rate.</param>
        /// <param name="ageOffset">The age offset.</param>
        /// <param name="date">The date.</param>
        public void UpdateConceptionDetails(int number, double rate, int ageOffset, DateTime date)
        {
            // if she was dry breeder remove flag as she has become pregnant.
            if (SaleFlag == HerdChangeReason.DryBreederSale)
                SaleFlag = HerdChangeReason.None;

            PreviousConceptionRate = rate;

            for (int i = 0; i < number; i++)
            {
                AddFetus((RandomNumberGenerator.Generator.NextDouble() <= Parameters.Breeding.ProportionOffspringMale) ? Sex.Male : Sex.Female);
                EBMAt70PctPregnant = 0;
            }

            dateOfLastConception = date.AddDays(ageOffset);
            BirthDueDate = DateOfLastConception.AddDays(Parameters.General.GestationLength.InDays);
            // use normalised weight for age if offset provided for pre simulation allocation
            WeightAtConception = (ageOffset < 0) ? CalculateNormalisedWeight(Convert.ToInt32(TimeSince(RuminantTimeSpanTypes.Birth, DateOfLastConception).TotalDays), true, false) : this.Weight.Base.Amount;
            NumberOfConceptions++;
            IsReplacementBreeder = false;
            // turn off oestrus cycle until after births
            nextOestrusDate = default;
        }

        ///// <summary>
        ///// Determine any fetus mortality including new born
        ///// </summary>
        ///// <param name="events">A link to the CLEM event timer model</param>
        ///// <param name="conceptionArgs">A link to standard conception args to use for reporting</param>
        ///// <returns>True if pregnancy is lost</returns>
        //public bool FetusNewBornMortality(CLEMEvents events, ConceptionStatusChangedEventArgs conceptionArgs)
        //{
        //    for (int i = 0; i < CarryingCount; i++)
        //    {
        //        if (MathUtilities.IsLessThan(RandomNumberGenerator.Generator.NextDouble(), Parameters.Breeding.PrenatalMortality / Parameters.General.GestationLength.InDays / ((events.TimeStep == TimeStepTypes.Monthly) ? 30.4 : events.Interval) + 1))  // ToDo: CLOCK adjust prenatal mortality to per time step..... divide timestep by interval..
        //        {
        //            OneFetusDies(events.Clock.Today);
        //            if (CarryingCount == 0)
        //            {
        //                // report conception status changed when last multiple birth dies.
        //                conceptionArgs.Update(ConceptionStatus.Failed, this, events.Clock.Today);
        //                Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
        //                return true;
        //            }
        //        }
        //    }
        //    return false;
        //}

        /// <summary>
        /// Gives birth to all fetuses.
        /// </summary>
        /// <param name="herd">The ruminant herd to place newborn.</param>
        /// <param name="conceptionArgs">The standard conception args to use for reporting.</param>
        /// <param name="activity">The activity model calling this method for reporting.</param>
        /// <returns>True if births occurred, otherwise false.</returns>
        public bool GiveBirth(RuminantHerd herd, ConceptionStatusChangedEventArgs conceptionArgs, IModel activity)
        {
            if (!IsBirthDue)
            {
                return false;
            }

            for (int i = 0; i < CarryingCount; i++)
            {
                // Determine the best birth weight to use. This is now passed to each IRuminantActivityGrow to decide how to set protein and fat at birth
                // RuminantGrow 
                //   * calculate birth weigth (Freer) Parameters.General.BirthScalar[NumberOfFetuses-1] * Weight.StandardReferenceWeight * (1 - 0.33 * (1 - Weight.Live / Weight.StandardReferenceWeight));
                // RuminantGrowPF
                //   * use the weight of fetus at birth as tracked during pregnancy
                // RuminantGrowSCA
                // RuminantGrowOddy
                //   * do not implement breeding and births.

                Ruminant newSuckling = Ruminant.Create(Fetuses[i], herd.NextUniqueID, this, herd.RuminantGrowActivity);

                herd.AddRuminant(newSuckling, activity);

                // add to sucklings
                SucklingOffspringList.Add(newSuckling);

                // this now reports for each individual born not a birth event as individual wean events are reported
                conceptionArgs.Update(ConceptionStatus.Birth, this, BirthDueDate);
                Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
            }
            UpdateBirthDetails(BirthDueDate);
            return true;
        }

        /// <summary>
        /// Updates birth details.
        /// </summary>
        /// <param name="date">The date.</param>
        public void UpdateBirthDetails(DateTime date)
        {
            if (Fetuses.Count != 0)
            {
                NumberOfBirths++;
                NumberOfOffspring += CarryingCount;
                NumberOfBirthsThisTimestep = CarryingCount;
            }
            base.Weight.Conceptus.Set(0);
            base.Weight.Fetus.Reset();
            base.Weight.ConceptusFat.Reset();
            base.Weight.ConceptusProtein.Reset();
            WeightAtParturition = Weight.Live;
            dateOfLastBirth = date;
            Milk.Lag = 1;
            Milk.PotentialRate = 0;
            Milk.ProductionRate = 0;
            Milk.ProductionRatePrevious = 0;
            Milk.MaximumRate = 0;
            Fetuses.Clear();
            Milk.MilkingPerformed = false;
            RelativeConditionAtParturition = Weight.RelativeCondition;
            BirthDueDate = default;
        }

        /// <summary>
        /// Calculates the number of days lactating for the individual.
        /// </summary>
        /// <param name="useTimeStepMidPoint">Calculate days based on mid point of current time step.</param>
        /// <returns>The number of days lactating.</returns>
        public double DaysLactating(bool useTimeStepMidPoint = false)
        {
            if (IsLactating)
            {
                // must be at least 1 to get milk production on day of birth. 
                double milkdays = TimeSince(RuminantTimeSpanTypes.GaveBirth).TotalDays;
                double midprop = (useTimeStepMidPoint) ? 0.5 : 1.0;
                return milkdays + Math.Min(daysInTimeStepLactating, Parameters.Details.CurrentTimeStep.Interval) * midprop;
            }
            return 0;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantFemale"/> class with the specified parameters.
        /// </summary>
        public RuminantFemale(DateTime date, RuminantParameters setParams, int setAge, double setWeight, int? id, RuminantTypeCohort cohortDetails, IEnumerable<ISetAttribute> initialAttributes = null, SetPreviousConception conception = null)
            : base(date, setParams, setAge, setWeight, id, cohortDetails, initialAttributes)
        {
            SucklingOffspringList = [];

            conception?.SetConceptionDetails(this);

            if (cohortDetails.Sire)
            {
                string warn = $"Breeding sire switch is not valid for individual females [r={cohortDetails.NameWithParent}]{Environment.NewLine}These individuals have not been assigned sires. Change Sex to Male to create sires in initial herd.";
                cohortDetails.Warnings.CheckAndWrite(warn, cohortDetails.Summary, cohortDetails, MessageType.Warning);
            }

            if (IsMature)
            {
                LastConceptionStatus = ConceptionStatus.NotAvailable;
                //ToDo: Set conceptus weight if pregnant. Do this where fetus are added
            }

            UpdateBreedingDetails();

            //ToDo: Set conceptus weight if pregnant. Do this where fetus are added
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantFemale"/> class for a new born female ruminant.
        /// </summary>
        public RuminantFemale(int id, RuminantFemale mother, IRuminantActivityGrow growActivity)
            : base(id, mother, growActivity)
        {
            // needed for female specific actions
            SucklingOffspringList = [];
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantFemale"/> class for a blank female ruminant with
        /// specified id.
        /// </summary>
        public RuminantFemale(int id)
            : base(id)
        {
        }
    }
}
