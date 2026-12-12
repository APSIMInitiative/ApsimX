using Models.Core;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Models.Core.Attributes;
using System.Globalization;
using Newtonsoft.Json;
using Models.CLEM.Interfaces;
using Models.CLEM.Reporting;
using Models.CLEM.Groupings;
using APSIM.Numerics;
using DocumentFormat.OpenXml.Bibliography;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Performs breeding in ruminants.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manages the breeding of ruminants based on the current herd filtering")]
    [Version(1, 1, 1, "Implements oestrus cycling to define conception dates")]
    [Version(1, 1, 0, "Allows daily time-step and tested for GrowPF")]
    [Version(1, 0, 8, "Include passing inherited attributes from mating to newborn")]
    [Version(1, 0, 7, "Removed UseAI to a new ControlledMating add-on activity")]
    [Version(1, 0, 6, "Fixed period considered in infering pre simulation conceptions and spread of uncontrolled matings.")]
    [Version(1, 0, 5, "Fixed issue defining breeders who's weight fell below critical limit.\r\nThis change requires all simulations to be performed again.")]
    [Version(1, 0, 4, "Implemented conception status reporting.")]
    [Version(1, 0, 3, "Removed the inter-parturition calculation and influence on uncontrolled mating\r\nIt is assumed that the individual based model will track conception timing based on the individual's body condition.")]
    [Version(1, 0, 2, "Added calculation for proportion offspring male parameter")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantBreed.htm")]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersBreeding), typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType, ModelAssociationStyle.DescendentOfRuminantType])]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantActivityBreed : CLEMRuminantActivityBase
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>Cached value used for controlled mating.</summary>
        private RuminantActivityControlledMating controlledMating = null;
        
        /// <summary>Provides the <c>conceptionArgs</c> operation.</summary>
        private readonly ConceptionStatusChangedEventArgs conceptionArgs = new();

        /// <summary>Gets a value indicating whether a value indicating if Controlled Mating is in use.</summary>
        private bool UseControlledMating { get { return (controlledMating != null && controlledMating.ActivityEnabled); } }

        /// <summary>
        /// Gets the number of individuals that conceived in the time step.
        /// </summary>
        public int NumberConceived { get; private set; }

        /// <summary>
        /// Gets or sets a value specifying whether to infer pregnancy status at startup.
        /// </summary>
        [Description("Infer pregnancy status at startup")]
        [Required]
        public bool InferStartupPregnancy { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            Status = ActivityStatus.NoTask;
            AllocationStyle = ResourceAllocationStyle.Manual;

            controlledMating = Structure.FindChildren<RuminantActivityControlledMating>().FirstOrDefault();

            // Assignment of mothers was moved to RuminantHerd resource to ensure this is done even if no breeding activity is included
            InitialiseHerd(false, true);

            if (!UseControlledMating & TimingExists)
            {
                Summary.WriteMessage(this, $"Uncontrolled/natural breeding should occur every month. The timer associated with [a={Name}] may restrict uncontrolled mating regardless of whether males and females of breeding condition are located together.\r\nYou can also seperate genders by moving to different paddocks to manage the timing of natural mating or add a [a=RuminantActivityControlledMating] component to define controlled mating", MessageType.Warning);
            }

            // set up pre start conception status of breeders
            IEnumerable<Ruminant> herd = CurrentHerd(true);

            if (!herd.Any())
            {
                return;
            }

            // report sucklings birth and conception for startup mothers.
            foreach (RuminantFemale female in herd.OfType<RuminantFemale>().Where(a => a.SucklingOffspringList.Count > 0))
            {
                // report conception status changed from those identified suckling at startup
                conceptionArgs.Update(ConceptionStatus.Conceived, female, female.DateOfLastConception);
                female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
                conceptionArgs.Update(ConceptionStatus.Birth, female, female.DateOfLastBirth);
                female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
            }

            // report previous pregnancies as conceptions
            foreach (RuminantFemale female in herd.OfType<RuminantFemale>().Where(a => a.IsPregnant))
            {
                // report conception status changed from those identified pregnant at startup
                // ToDo: spread over gestation period. Currently all in one month... doesn't really matter
                conceptionArgs.Update(ConceptionStatus.Conceived, female, female.DateOfLastConception);
                female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
            }

            if (!InferStartupPregnancy)
            {
                return;
            }

            // work out pregnancy status of initial herd
            // this won't include those individuals due to give birth on day 1.

            // get all time steps over gestation length that are allowed based on controlled mating timing.
            // randomly assign pregnancies to this list
            List<DateTime> timeList = [];
            DateTime dateTime = events.Clock.Today.AddDays(-herd.FirstOrDefault().Parameters.General.GestationLength.InDays);
            while(dateTime < events.Clock.Today)
            {
                if (!UseControlledMating || controlledMating.TimingCheck(dateTime))
                {
                    timeList.Add(new DateTime(dateTime.Year, dateTime.Month, dateTime.Day));
                }
                if (events.TimeStep == TimeStepTypes.Monthly)
                {
                    dateTime = dateTime.AddMonths(1);
                }
                else
                {
                    dateTime = dateTime.AddDays(events.Interval);
                }
            }

            // get females and males
            // for each location
            var breeders = from ind in herd
                            where
                            (!ind.IsSterilised && ind.IsMature && ((ind is RuminantMale) |
                            (ind is RuminantFemale rf && !rf.IsPregnant))) 
                            group ind by ind.Location into grp
                            select grp;

            // for each location where parts of this herd are located
            foreach (var location in breeders)
            {
                foreach (RuminantFemale female in location.OfType<RuminantFemale>())
                {
                    // find any suitable times and randomly pick one
                    var datesAvailable = timeList.Where(a => (female.DateOfBirth - a).TotalDays >= female.Parameters.Details.EstimatedAgeAtMaturityFemale).ToList();
                    List<RuminantMale> maleBreeders = [];
                    DateTime conceiveDate = default;
                    if (datesAvailable.Count > 0)
                    {
                        conceiveDate = datesAvailable[RandomNumberGenerator.Generator.Next(datesAvailable.Count) - 1];
                        maleBreeders = [.. location.OfType<RuminantMale>().Where(a => a.IsAbleToBreed && (conceiveDate - a.DateOfBirth).TotalDays >= a.Parameters.Details.EstimatedAgeAtMaturityMale)];
                    }

                    // ToDo: check if this is needed
                    // pick a male to mate
                    //if (useControlledMating)
                    //{
                    //    // may need to get the breeder for controlled mating.
                    //}
                    //else
                    //{
                    //    // select a male from herd
                    //}

                    bool conceptionSet = false;
                    if(datesAvailable.Count != 0 && maleBreeders.Count != 0)
                    {
                        // calculate conception
                        ConceptionStatus status = ConceptionStatus.NotMated;
                        double conceptionRate = ConceptionRate(female, out status);
                        if (MathUtilities.IsLessThanOrEqual(RandomNumberGenerator.Generator.NextDouble(), conceptionRate))
                        {
                            female.UpdateConceptionDetails(female.CalulateNumberOfOffspringThisPregnancy(), conceptionRate, 0, conceiveDate);
                            female.LastMatingStyle = MatingStyle.PreSimulation;

                            // if mandatory attributes are present in the herd, save male value with female details.
                            if (female.Parameters.Details.IncludedAttributeInheritanceWhenMating)
                            {
                                // randomly select male as father
                                AddMalesAttributeDetails(female, maleBreeders[RandomNumberGenerator.Generator.Next(0, maleBreeders.Count - 1)]);
                            }

                            // report conception status changed
                            conceptionArgs.Status = ConceptionStatus.Conceived;
                            conceptionArgs.Female = female;

                            conceptionArgs.Update(ConceptionStatus.Conceived, female, conceiveDate, null);
                            female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);

                            conceptionSet = true;
                        }
                    }
                    if (conceptionSet)
                    {
                        Status = ActivityStatus.Success;
                        AddStatusMessage($"Initial pregnancy for {location}");
                    }
                }
            }
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
        {
            // Reset all activity determined conception rates
            if (UseControlledMating)
            {
                _ = GetIndividuals<RuminantFemale>(GetRuminantHerdSelectionStyle.AllOnFarm).Where(a => a.IsBreeder).Select(a => a.ActivityDeterminedConceptionRate == null);
            }
        }

        /// <summary>An event handler responding to <c>CLEMAnimalBreeding</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalBreeding")]
        private void OnCLEMAnimalBreeding(object sender, EventArgs e)
        {
            NumberConceived = 0;

            // get list of all pregnant females
            // determine all fetus and newborn mortality of all pregnant females.
            bool pregnancyLost = false;
            bool birthOccurred = false;

            // todo: Prenatal mortality based on time step was previously performed here.
            // THIS HAS BEEN TURNED OFF AS NOT SURE THIS FUNCTIONALITY FROM IAT/NABSA IS CORRECT (JD)
            // Use to calculate fetus and newborn mortality from total mortality / (gestation months + 1) to get monthly mortality
            // done here before births to account for post birth mortality as well..
            // needs to be calculated for each offspring carried and set PregnancyLost to true.

            // give birth if needed.
            foreach (RuminantFemale female in CurrentHerd(true).OfType<RuminantFemale>().Where(a => a.IsBirthDue).ToList())
            {
                if (female.GiveBirth(HerdResource, conceptionArgs, this))
                {
                    birthOccurred = true;
                }
            }

            if (pregnancyLost)
            {
                AddStatusMessage("Lost pregnancy");
                Status = ActivityStatus.Success;
            }
            if (birthOccurred)
            {
                AddStatusMessage("Births occurred");
                Status = ActivityStatus.Success;
            }

            var filters = GetCompanionModelsByIdentifier<RuminantGroup>(false, true, "SelectBreedersAvailable");

            // Perform breeding
            IEnumerable<Ruminant> herd = null;
            if (UseControlledMating && controlledMating.TimingOK)
            {
                // determined by controlled mating and subsequent timer (e.g. smart milking)
                herd = controlledMating.BreedersToMate();
            }
            else if (!UseControlledMating && TimingOK)
            {
                // whole herd for activity including males
                herd = CurrentHerd(true);
            }

            if (herd == null || herd.Any() == false)
            {
                return;
            }

            // step through each date of the time step to handle "in heat" status for conception
            // track male energy use from mating
            // limit males to maximum number of matings per day
            bool breedOccurred = false;
            for (int day = 0; day < events.Interval; day++)
            {
                // group by location
                var breeders = from ind in herd
                               where ind.IsAbleToBreed
                               group ind by ind.Location into grp
                               select grp;

                int numberPossible = 0;
                int numberServiced = 1;
                List<Ruminant> maleBreeders = [];

                // for each location where parts of this herd are located
                foreach (var location in breeders)
                {
                    numberPossible = -1;
                    if (UseControlledMating)
                    {
                        numberPossible = Convert.ToInt32(location.OfType<RuminantFemale>().Count(), CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        numberPossible = 0;
                        // uncontrolled conception
                        if (location.GroupBy(a => a.Sex).Count() == 2)
                        {
                            int maleCount = location.OfType<RuminantMale>().Count();
                            // get a list of males to provide attributes when in controlled mating.
                            if (maleCount > 0 && location.FirstOrDefault().Parameters.Details.IncludedAttributeInheritanceWhenMating)
                            {
                                maleBreeders = [.. location.Where(a => a.Sex == Sex.Male)];
                            }

                            int femaleCount = location.Where(a => a.Sex == Sex.Female).Count();
                            numberPossible = Convert.ToInt32(Math.Ceiling(maleCount * location.FirstOrDefault().Parameters.Breeding.MaximumMaleMatingsPerDay), CultureInfo.InvariantCulture);
                        }
                    }

                    lastJoinIndex = -1;
                    // try mate all females in heat on the date
                    DateTime timeStepDate = events.TimeStepStart.AddDays(day);
                    var inHeatFemales = location.OfType<RuminantFemale>().Where(a => a.InHeatDetails.Where(b => b.inHeatDate == timeStepDate).Any()).OrderBy(a => RandomNumberGenerator.Generator.Next()).ToList();
                    int totalToBreed = inHeatFemales.Count;

                    numberServiced = 0;
                    int cnt = 0;
                    while (cnt < totalToBreed)
                    {
                        RuminantFemale female = inHeatFemales.ElementAt(cnt);
                        ConceptionStatus status = ConceptionStatus.NotMated;
                        if (numberServiced < numberPossible)
                        {
                            double conceptionRate = 0;

                            if (female.ActivityDeterminedConceptionRate != null)
                            {
                                // If an activity controlled mating has previously determined conception rate and saved it (it will not be null if mated)
                                // This conception rate can be used instead of determining conception here.
                                conceptionRate = female.ActivityDeterminedConceptionRate ?? 0;
                            }
                            else
                            {
                                // calculate conception
                                conceptionRate = ConceptionRate(female, out status);
                            }

                            // if mandatory attributes are present in the herd, save male value with female details.
                            // update male for both successful and failed matings (next if statement
                            if (female.Parameters.Details.IncludedAttributeInheritanceWhenMating)
                            {
                                object male = null;
                                if (UseControlledMating)
                                {
                                    bool newJoining = NeedsNewJoiningMale(controlledMating.JoiningsPerMale, numberServiced);
                                    // save all male attributes
                                    AddMalesAttributeDetails(female, controlledMating.SireAttributes, newJoining);
                                }
                                else
                                {
                                    male = maleBreeders[RandomNumberGenerator.Generator.Next(0, maleBreeders.Count - 1)];
                                    female.LastMatingStyle = ((male as RuminantMale).IsWildBreeder ? MatingStyle.WildBreeder : MatingStyle.Natural);

                                    // randomly select male
                                    AddMalesAttributeDetails(female, male as Ruminant);
                                }
                            }

                            // conception rate will be -ve for unsuccessful matings from controlled mating. a value of 0 still represents not mated
                            if (Math.Abs(conceptionRate) > 0)
                            {
                                // if controlled mating (ActivityConceptionRate not null and rate > 0 then successful mating), otherwise compare with random and conception rate for natural mating.
                                // ActivityDeterminedConception rate > 0, otherwise rate calculated above versus the random number approach
                                if ((female.ActivityDeterminedConceptionRate != null) ? conceptionRate > 0 : RandomNumberGenerator.Generator.NextDouble() <= conceptionRate)
                                {
                                    female.UpdateConceptionDetails(female.CalulateNumberOfOffspringThisPregnancy(), conceptionRate, 0, events.TimeStepStart);
                                    conceptionArgs.Update(ConceptionStatus.Conceived, female, events.TimeStepStart);
                                    female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);

                                    if (UseControlledMating)
                                    {
                                        female.LastMatingStyle = MatingStyle.Controlled;
                                    }

                                    status = ConceptionStatus.Conceived;
                                    NumberConceived++;
                                }
                                else
                                {
                                    status = ConceptionStatus.Unsuccessful;
                                    // remove all on heat for the current cycle as it failed. Can have another chance in the time step if long enough and other oestrus
                                    DateTime oestrusDate = female.InHeatDetails.Where(a => a.inHeatDate == timeStepDate).Select(a => a.OestrusDate).FirstOrDefault();
                                    female.InHeatDetails.RemoveAll(a => a.OestrusDate == oestrusDate);
                                }
                            }
                            else
                            {
                                numberServiced++;
                            }
                            breedOccurred = true;
                        }

                        // report change in breeding status
                        // do not report for -1 (controlled mating outside timing)
                        if (numberPossible >= 0 && status != ConceptionStatus.Conceived && status != ConceptionStatus.NotMated)
                        {
                            conceptionArgs.Update(status, female, events.TimeStepStart, null); 
                            female.Parameters.Details.OnConceptionStatusChanged(conceptionArgs);
                        }
                        cnt++;
                    }

                }

            }
            if (breedOccurred)
            {
                Status = ActivityStatus.Success;
                AddStatusMessage("Breeding occurred");
            }
        }

        /// <summary>Current last join index value.</summary>
        private int lastJoinIndex = 0;

        /// <summary>Determines whether a new joining male is needed based on servicing count.</summary>
        /// <param name="joiningsPerMale">Number of joinings permitted for each male.</param>
        /// <param name="numberServiced">Number of females already serviced.</param>
        /// <returns>True if a different joining male is required for the current servicing index, otherwise false.</returns>
        private bool NeedsNewJoiningMale(int joiningsPerMale, int numberServiced)
        {
            var index = Convert.ToInt32(Math.Floor(numberServiced/((joiningsPerMale==0)?1: joiningsPerMale) * 1.0));
            if (index == lastJoinIndex)
            {
                return false;
            }
            else
            {
                lastJoinIndex = index;
                return true;
            }
        }

        /// <summary>Provides add the available male attributes to the female store at mating using attributes supplied by controlled mating.</summary>
        /// <param name="female">The female breeder successfully mated.</param>
        /// <param name="maleAttributes">A list of available male attributes setters.</param>
        /// <param name="newMale">Create new instance (T) or use last created (F).</param>
        private void AddMalesAttributeDetails(RuminantFemale female, List<ISetAttribute> maleAttributes, bool newMale = true)
        {
            foreach (var attribute in female.Attributes.Items)
            {
                var maleAttribute = maleAttributes.FirstOrDefault(a => a.AttributeName == attribute.Key);
                SetFemaleMateAttributes(female, attribute, maleAttribute?.GetAttribute(newMale));
            }
        }

        /// <summary>Provides add the male attributes to the female attribute store at mating.</summary>
        /// <param name="female">The female breeder successfully mated.</param>
        /// <param name="male">The mated male.</param>
        private void AddMalesAttributeDetails(RuminantFemale female, Ruminant male)
        {
            if (male is null) return;

            foreach (var attribute in female.Attributes.Items)
            {
                var maleAttribute = male.Attributes.GetValue(attribute.Key);
                SetFemaleMateAttributes(female, attribute, maleAttribute);
            }
        }

        /// <summary>Provides set female attributes.</summary>
        /// <param name="female">The female individual ruminant.</param>
        /// <param name="femaleAttribute">The attribute from female.</param>
        /// <param name="maleAttribute">The attribute from male.</param>
        /// <exception cref="ApsimXException">Invalid attribute settings or conflict.</exception>
        private void SetFemaleMateAttributes(RuminantFemale female, KeyValuePair<string, IIndividualAttribute> femaleAttribute, IIndividualAttribute maleAttribute)
        {
            if (maleAttribute != null)
            {
                if (femaleAttribute.Value != null && femaleAttribute.Value.InheritanceStyle != maleAttribute.InheritanceStyle)
                {
                    string errorMsg;
                    if (UseControlledMating)
                    {
                        errorMsg = $"provided from [a={controlledMating.NameWithParent}]";
                    }
                    else
                    {
                        errorMsg = $"from the herd in [a={NameWithParent}]";
                    }

                    throw new ApsimXException(this, $"The inheritance style for attribute [{femaleAttribute.Key}] differs between the breeder [{femaleAttribute.Value.InheritanceStyle}] and breeding male [{maleAttribute.InheritanceStyle}] {errorMsg}");
                }

                femaleAttribute.Value?.StoredMateValue = maleAttribute.StoredValue;
            }
            else
            {
                femaleAttribute.Value?.StoredMateValue = null;

                if (female.Parameters.Details.IsMandatoryAttribute(femaleAttribute.Key))
                {
                    string errorMsg;
                    if (UseControlledMating)
                    {
                        errorMsg = $"Cannot locate the mandatory attribute [{femaleAttribute.Key}] in [a={controlledMating.NameWithParent}]{Environment.NewLine}Add a [SetAttribute] component below the [a=RuminantActivityControlledMating]";
                    }
                    else
                    {
                        errorMsg = $"Cannot locate the mandatory attribute [{femaleAttribute.Key}] in from the breeding male selected from the herd in [a={NameWithParent}]{Environment.NewLine}Ensure all sires in initial herd or purchased provide the appropriate [SetAttribute] component";
                    }

                    throw new ApsimXException(this, errorMsg);
                }
            }
        }

        /// <summary>Provides determine the conception rate for a female.</summary>
        /// <param name="female">The individual female ruminant.</param>
        /// <param name="status">Returns conception status.</param>
        /// <returns>Conception rate.</returns>
        private double ConceptionRate(RuminantFemale female, out ConceptionStatus status)
        {
            status = ConceptionStatus.NotAvailable;
            if (female.IsPregnant)
                return 0;

            status = ConceptionStatus.NotReady;
            if (!female.IsOestrusCycling)
                return 0;

            status = ConceptionStatus.Unsuccessful;

            // Get conception rate from conception model associated with the Ruminant Type parameters
            if (female.Parameters.Details.ConceptionModel == null)
            {
                throw new ApsimXException(this, String.Format("No conception details were found for [r={0}]\r\nPlease add a conception component below the [r=RuminantType]", female.Parameters.Details.Name));
            }

            double rate = female.Parameters.Details.ConceptionModel.ConceptionRate(female);
            // functionality to handle breeds (e.g. Bos indicus) not conceiving while lactating as reported by Ca_C7 property in CN30 project.
            if (female.IsLactating)
            {
                rate *= female.Parameters.Breeding.ConceptionDuringLactationProbability;
            }

            return rate;
        }

        /// <inheritdoc/>
        public override bool TimingOK
        {
            get
            {
                return (UseControlledMating) ? controlledMating.TimingOK:  base.TimingOK;
            }
        }
    }
}


