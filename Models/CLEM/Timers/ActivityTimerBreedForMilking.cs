using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Models.CLEM.Timers
{
    /// <summary>
    /// Provides a timer for herd breeding to maintain best milk production.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityControlledMating))]
    [Description("This timer controls breeding and female selection for best continuous milk production")]
    [HelpUri(@"Content/Features/Timers/ActivityTimerBreedForMilking.htm")]
    [Version(1, 0, 1, "")]
    public class ActivityTimerBreedForMilking : CLEMModel, IActivityTimer, IActivityPerformedNotifier, IValidatableObject
    {
        /// <summary>Resource holder used to access resource pools.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <summary>Number of months to shorten lactation.</summary>
        private int shortenLactationMonths;

        /// <summary>Milking count in each conception cycle.</summary>
        private double milkingsPerConceptionsCycle;

        /// <summary>Minimum interval between conceptions.</summary>
        private int minConceiveInterval;

        /// <summary>Gestation offset at the start of the breeding cycle.</summary>
        private int startBreedCycleGestationOffsett;

        /// <summary>Duration of pregnancy in months.</summary>
        private int pregnancyDuration;

        /// <summary>Ruminant parameter values for the selected breed.</summary>
        private RuminantParameters parameters;

        /// <summary>Parent breeding activity.</summary>
        private RuminantActivityBreed breedParent = null;

        /// <summary>Parent controlled mating activity.</summary>
        private RuminantActivityControlledMating controlledMatingParent = null;

        /// <summary>
        /// Gets or sets the months to rest after lactation.
        /// </summary>
        [Description("Months to rest after lactation")]
        public int RestMonths { get; set; }

        /// <summary>
        /// Gets or sets the months to shorten lactation before next conception.
        /// </summary>
        [Description("Months to shorten lactation")]
        public int ShortenLactationMonths { get; set; }

        /// <summary>
        /// Notify CLEM that timer was ok.
        /// </summary>
        public event EventHandler ActivityPerformed;

        /// <summary>
        /// Gets or sets the list of individuals to breed this time step.
        /// </summary>
        [JsonIgnore]
        public IEnumerable<RuminantFemale> IndividualsToBreed { get; set; } = null;

        ///<inheritdoc/>
        public string StatusMessage { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            // get details from parent breeding activity
            controlledMatingParent = this.Parent as RuminantActivityControlledMating ?? 
                throw new ApsimXException(this, $"Invalid parent component of [a={this.Name}]. Expecting [a=RuminantActivityControlledMating].[f=ActivityTimerBreedForMilking]");

            breedParent = controlledMatingParent.Parent as RuminantActivityBreed;
            parameters = resources.FindResourceType<RuminantHerd, RuminantType>(this, breedParent.PredictedHerdBreed, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop).Parameters;

            int monthsOfMilking = Convert.ToInt32(Math.Ceiling(parameters.Lactation.MilkingDays / 30.4), CultureInfo.InvariantCulture);
            shortenLactationMonths = Math.Max(0, monthsOfMilking - ShortenLactationMonths);

            pregnancyDuration = Convert.ToInt32(parameters.General.GestationLength, CultureInfo.InvariantCulture);

            // determine min time between conceptions with full milk production minus cut short and resting
            minConceiveInterval = Math.Max(0, pregnancyDuration + shortenLactationMonths + RestMonths);

            startBreedCycleGestationOffsett = shortenLactationMonths - pregnancyDuration;
            if (startBreedCycleGestationOffsett < pregnancyDuration * -1)
            {
                throw new Exception("Cannot handle condition where milking cycle starts before pregnancy");
            }

            // get the milking period
            milkingsPerConceptionsCycle = Math.Ceiling((minConceiveInterval * 1.0) / monthsOfMilking);
        }

        /// <summary>An event handler responding to <c>CLEMDoCutAndCarry</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMDoCutAndCarry")]
        private void OnCLEMDoCutAndCarry(object sender, EventArgs e)
        {
            // cut and carry event to ensure this is determined before breeding event

            // calculate whether activity is needed this time step (IndividualsToBreed contains breeders)
            int numberNeeded = 0;
            IndividualsToBreed = null;

            // get all breeders currently in the population
            // TODO: remove oftype when sex determination fixed
            var females = controlledMatingParent.CurrentHerd(true).OfType<RuminantFemale>();

            var breedersList = females.Where(r => r.IsBreeder);

            int tooOldToMate = int.MaxValue;
            if (controlledMatingParent != null)
            {
                tooOldToMate = controlledMatingParent.MaximumAgeMating.InDays;
            }

            var breedersNotTooOldToMate = breedersList.Where(a => a.AgeInDays <= tooOldToMate);
            if (!breedersNotTooOldToMate.Any())
            {
                return;
            }

            // this needs to be calculated here at this time with current herd size
            // this count excludes those too old to be mated from breed param settings
            int maxBreedersPerCycle = Math.Max(1, Convert.ToInt32(Math.Ceiling((double)breedersNotTooOldToMate.Count() / milkingsPerConceptionsCycle)));

            // get females currently lactating            
            var lactatingList = females.Where(f => f.IsLactating);
            if (lactatingList.Any() && lactatingList.Max(a => a.TimeSince(RuminantTimeSpanTypes.GaveBirth).TotalDays) < startBreedCycleGestationOffsett)
            {
                // the max lactation period of lactating females is less than the time to start breeding for future cycle
                // return with no individuals in the IndividualsToBreed list
                return;
            }

            // get breeders currently pregnant
            var pregnantList = females.Where(f => f.IsPregnant);

            // get individuals in first lactation cycle of gestation
            double lactationCyclesInGestation = Math.Round((double)ShortenLactationMonths / pregnancyDuration, 2);

            if (numberNeeded > 0)
            {
                // return the number needed of breeders able to mate in this time step
                IndividualsToBreed = breedersNotTooOldToMate.Where(a => a.IsAbleToBreed).Take(numberNeeded);

                // report activity performed details.
                ActivityPerformedEventArgs activitye = new()
                {
                    Name = Name,
                    Status = ActivityStatus.Timer,
                    Id = UniqueID.ToString(),
                };
                OnActivityPerformed(activitye);
            }
        }

        /// <inheritdoc/>
        public bool ActivityDue
        {
            get
            {
                if (IndividualsToBreed != null && IndividualsToBreed.Any())
                {
                    return true;
                }
                return false;
            }
        }

        /// <inheritdoc/>
        public bool Check(DateTime dateToCheck)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public virtual void OnActivityPerformed(EventArgs e)
        {
            ActivityPerformed?.Invoke(this, e);
        }

        #region validation

        ///<inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (RestMonths > 0 & ShortenLactationMonths > 0)
            {
                yield return new ValidationResult($"Breeders cannot be rested after lactation and allow conception during lactation", ["Ruminant Milking Timer"]);
            }

            // this should be handled automatically until the allowed time step of this component is set.
            // yield return new ValidationResult($"Milking timer has not been updated after time step and daily ruminant age changes", new string[] { "Ruminant Milking Timer" });
        }

        #endregion
    }
}


