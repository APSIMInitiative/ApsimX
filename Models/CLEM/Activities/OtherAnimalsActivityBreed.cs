using Models.Core;
using Models.CLEM.Resources;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using Models.CLEM.Interfaces;
using System.Collections.Generic;
using Models.CLEM.Extras;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Performs breeding in other animals.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manages the breeding of a specified type of other animal")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/OtherAnimals/OtherAnimalsActivityBreed.htm")]
    public class OtherAnimalsActivityBreed : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        private int maleBreeders = 0;
        private int breeders = 0;

        /// <summary>
        /// Gets or sets the name of other animal type.
        /// </summary>
        [Description("Other animal type")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of other animal type required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(OtherAnimals) } })]
        public string AnimalTypeName { get; set; }

        /// <summary>
        /// Gets or sets the number of offspring per female breeder.
        /// </summary>
        [Description("Offspring per female breeder")]
        [Required, GreaterThanValue(0)]
        public double OffspringPerBreeder { get; set; }

        /// <summary>
        /// Gets or sets age from which females are considered breeders.
        /// </summary>
        [Description("Breeding age")]
        [Units("years, months, days")]
        public AgeSpecifier BreedingAge { get; set; } = new int[] { 18, 0 };

        /// <summary>
        /// Gets or sets a value indicating whether to only use local males for breeding.
        /// </summary>
        [Description("Use local males for breeding")]
        [Required]
        public bool UseLocalMales { get; set; }

        /// <summary>
        /// Provides the <c>OtherAnimalsType</c> considered in this breeding.
        /// </summary>
        [JsonIgnore]
        public OtherAnimalsType SelectedOtherAnimalsType;

        /// <summary>
        /// Gets or sets when the next breeding is due based on timers.
        /// </summary>
        [JsonIgnore]
        public DateTime NextDueDate { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="OtherAnimalsActivityBreed"/> class.
        /// </summary>
        public OtherAnimalsActivityBreed()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for any activity initialisation.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            SelectedOtherAnimalsType = Resources.FindResourceType<OtherAnimals, OtherAnimalsType>(this, AnimalTypeName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);
        }

        /// <inheritdoc/>
        /// <param name="type">Provides the type value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "LabourRequirement" or "ActivityFee" => new LabelsForCompanionModels(
                                        identifiers: [
                                            "Number to breed"
                                        ],
                                        measures: [
                                            "fixed",
                                            "per head"
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }


        /// <inheritdoc/>
        public override void PrepareForTimestep()
        {
            IEnumerable<OtherAnimalsTypeCohort> cohorts = [.. SelectedOtherAnimalsType.GetCohorts(null, false)];
            maleBreeders = cohorts.Where(a => a.AgeDetails.InDays >= this.BreedingAge.InDays && a.Sex == Sex.Male).Sum(b => b.Number);
            breeders = 0;
            if (!UseLocalMales | maleBreeders > 0)
            {
                breeders = cohorts.Where(a => a.AgeDetails.InDays >= this.BreedingAge.InDays && a.Sex == Sex.Female).Sum(b => b.Number);
            }
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            Status = ActivityStatus.NotNeeded;
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.type switch
                {
                    "OtherAnimalsGroup" => breeders,
                    "LabourRequirement" or "ActivityFee" => valueToSupply.Key.identifier switch
                    {
                        "Number to buy" => valueToSupply.Key.unit switch
                        {
                            "fixed" => 1,
                            "per head" => (double?)breeders,
                            _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                        },
                        _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                    },
                    _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                };
            }
            return null;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                // get greatest shortfall by proportion
                var buyShort = shortfalls.OrderBy(a => a.Provided / a.Required).FirstOrDefault();
                int reduce = Convert.ToInt32(breeders * buyShort.Provided / buyShort.Required);
                breeders -= reduce;
                this.Status = ActivityStatus.Partial;
            }
        }

        /// <summary>An event handler responding to <c>CLEMAnimalBreeding</c> for perform breeding and add newborn cohorts.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalBreeding")]
        private void OnCLEMAnimalBreeding(object sender, EventArgs e)
        {
            if (TimingOK)
            {
                ManageActivityResourcesAndTasks();

                if (breeders > 0)
                {
                    double newBySex = breeders * this.OffspringPerBreeder / 2.0;
                    int singleSex;

                    // apply stochasticity to determine proportional numbers to integers
                    if (newBySex - Math.Truncate(newBySex) > RandomNumberGenerator.Generator.Next())
                    {
                        singleSex = Convert.ToInt32(Math.Ceiling(newBySex));
                    }
                    else
                    {
                        singleSex = Convert.ToInt32(Math.Floor(newBySex));
                    }

                    double newWeight = SelectedOtherAnimalsType.AgeWeightRelationship?.SolveY(0.0) ?? 0.0;
                    if (singleSex > 1)
                    {
                        OtherAnimalsTypeCohort newmales = new()
                        {
                            AgeDetails = new(0),
                            Weight = newWeight,
                            Sex = Sex.Male,
                            Number = singleSex,
                            AdjustedNumber = singleSex,
                            SaleFlag = HerdChangeReason.Born
                        };
                        SelectedOtherAnimalsType.AddToResource(newmales, this, null, "Births");
                        if (Status != ActivityStatus.Partial)
                        {
                            Status = ActivityStatus.Success;
                        }
                    }

                    if (newBySex - Math.Truncate(newBySex) > RandomNumberGenerator.Generator.NextDouble())
                    {
                        singleSex = Convert.ToInt32(Math.Ceiling(newBySex));
                    }
                    else
                    {
                        singleSex = Convert.ToInt32(Math.Floor(newBySex));
                    }

                    if (singleSex > 1)
                    {
                        OtherAnimalsTypeCohort newFemales = new()
                        {
                            AgeDetails = new(0),
                            Weight = newWeight,
                            Sex = Sex.Female,
                            Number = singleSex,
                            AdjustedNumber = singleSex,
                            SaleFlag = HerdChangeReason.Born
                        };
                        SelectedOtherAnimalsType.AddToResource(newFemales, this, null, "Births");
                        if (Status != ActivityStatus.Partial)
                        {
                            Status = ActivityStatus.Success;
                        }
                    }
                }
            }
        }
    }
}
