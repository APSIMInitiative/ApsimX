using Models.Core;
using Models.CLEM.Groupings;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using System.IO;
using APSIM.Core;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents performs the feeding of people (<c>Labour</c>) based on a feeding style.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Feed people (labour) as selected with a specified feeding style.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Labour/LabourActivityFeed.htm")]
    public class LabourActivityFeed : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>Number to do.</summary>
        private int numberToDo;
        
        /// <summary>Current amount to do value.</summary>
        private double amountToDo;
        
        /// <summary>Cached collection of filter groups.</summary>
        private IEnumerable<LabourFeedGroup> filterGroups;
        
        /// <summary>Cached collection of population.</summary>
        private IEnumerable<LabourType> population;
        
        /// <summary>Cached collection of unique individuals.</summary>
        private IEnumerable<LabourType> uniqueIndividuals;
        
        /// <summary>Represents the <c>LabourType</c> value.</summary>
        private List<(LabourType, double)> indFed;
        
        /// <summary>Cached value used for resource request.</summary>
        private ResourceRequest resourceRequest;

        /// <summary>
        /// Gets or sets the <c>HumanFoodStore</c> to use.
        /// </summary>
        [Description("Food to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(HumanFoodStore) } })]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Food type required")]
        public string FeedTypeName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the feeding style to use.
        /// </summary>
        [System.ComponentModel.DefaultValueAttribute(LabourFeedActivityTypes.SpecifiedDailyAmountPerAE)]
        [Description("Feeding style to use")]
        [Required]
        public LabourFeedActivityTypes FeedStyle { get; set; }

        /// <summary>
        /// Gets the <c>HumanFoodStore</c> type to feed.
        /// </summary>
        [JsonIgnore]
        public HumanFoodStoreType FeedType { get; private set; }

        /// <summary>
        /// Gets the list of individuals remaining to be fed in the current time step.
        /// </summary>
        [JsonIgnore]
        public IEnumerable<LabourType> IndividualsToBeFed { get; private set; }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "LabourFeedGroup" => new LabelsForCompanionModels(
                        identifiers: [],
                        measures:
                        [
                            "SpecifiedDailyAmountPerIndividual",
                            "SpecifiedDailyAmountPerAE"
                        ]
                        ),
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                        identifiers: [
                            "Number fed",
                            "Feed provided"
                        ],
                        measures: [
                            "fixed",
                            "per head",
                            "per kg feed"
                        ]
                ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            // locate FeedType resource
            FeedType = Resources.FindResourceType<HumanFoodStore, HumanFoodStoreType>(this, FeedTypeName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

            filterGroups = GetCompanionModelsByIdentifier<LabourFeedGroup>(true, false);

            ResourcesHolder resourcesHolder = Structure.Find<ResourcesHolder>();
            Labour labour = resourcesHolder.FindResource<Labour>();
            if (labour != null)
            {
                population = labour.Items;
            }
        }

        /// <summary>
        /// Return the unique individuals from a list and multiple potentially overlapping filter groups.
        /// </summary>
        /// <param name="filters">The filter groups to include.</param>
        /// <param name="population">The individuals to filter.</param>
        /// <returns>A list of unique individuals.</returns>
        public static IEnumerable<T> GetUniqueIndividuals<T>(IEnumerable<LabourGroup> filters, IEnumerable<T> population) where T : LabourType
        {
            // no filters provided
            if (!filters.Any())
            {
                return population;
            }
            // check that no filters will filter all groups otherwise return all accounting for any sorting or reduced takes
            var emptyFilters = filters.Where(a => a.Structure.FindChildren<Filter>(relativeTo: a).Any() == false);
            if (emptyFilters.Any())
            {
                foreach (var empty in emptyFilters.Where(a => a.Structure.FindChildren<ISort>(relativeTo: a).Any() || a.Structure.FindChildren<TakeFromFiltered>(relativeTo: a).Any()))
                {
                    population = empty.Filter(population);
                }

                return population;
            }
            else
            {
                // get unique individuals across all filters
                if (filters.Count() > 1)
                {
                    IEnumerable<T> unique = [];
                    foreach (var selectFilter in filters)
                    {
                        unique = unique.Union(selectFilter.Filter(population)).DistinctBy(a => a.Name);
                    }

                    return unique;
                }
                else
                {
                    return filters.FirstOrDefault().Filter(population);
                }
            }
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            List<ResourceRequest> resourceRequests = [];
            numberToDo = 0;
            amountToDo = 0;
            uniqueIndividuals = GetUniqueIndividuals(filterGroups.Cast<LabourGroup>(), population);
            numberToDo = uniqueIndividuals?.Count() ?? 0;
            IndividualsToBeFed = uniqueIndividuals;

            List<LabourType> individuals = [.. uniqueIndividuals];
            indFed = [];

            foreach (LabourFeedGroup child in filterGroups)
            {
                var filteredInd = child.Filter(individuals);
                // get list from filters
                foreach (LabourType ind in filteredInd)
                {
                    numberToDo++;
                    // feed limited to the daily intake per ae set in HumanFoodStoreType
                    switch (FeedStyle)
                    {
                        case LabourFeedActivityTypes.SpecifiedDailyAmountPerIndividual:
                            amountToDo += child.Value * events.Interval;
                            indFed.Add((ind, child.Value * events.Interval));
                            break;
                        case LabourFeedActivityTypes.SpecifiedDailyAmountPerAE:
                            amountToDo += child.Value * ind.AdultEquivalent * events.Interval;
                            indFed.Add((ind, child.Value * ind.AdultEquivalent * events.Interval));
                            break;
                        default:
                            throw new Exception(String.Format("FeedStyle {0} is not supported in {1}", FeedStyle, this.Name));
                    }
                }
                individuals.RemoveAll(a => filteredInd.Contains(a));
            }

            foreach (var valueToSupply in valuesForCompanionModels)
            {
                int number = numberToDo;

                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.type switch
                {
                    "LabourFeedGroup" => 0,
                    "LabourRequirement" or "ActivityFee" => valueToSupply.Key.identifier switch
                    {
                        "Number fed" => valueToSupply.Key.unit switch
                        {
                            "fixed" => 1,
                            "per head" => number,
                            _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                        },
                        "Feed provided" => valueToSupply.Key.unit switch
                        {
                            "fixed" => 1,
                            "per kg fed" => (double?)amountToDo,
                            _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                        },
                        _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                    },
                    _ => throw new NotImplementedException(UnknownCompanionModelErrorText(this, valueToSupply.Key)),
                };
            }

            if (amountToDo > 0)
            {
                //FeedTypeName includes the ResourceGroup name eg. AnimalFoodStore.FeedItemName
                string feedItemName = FeedTypeName.Split('.').Last();
                resourceRequest = new ResourceRequest()
                {
                    AllowTransmutation = true,
                    Required = amountToDo,
                    Resource = FeedType,
                    ResourceType = typeof(HumanFoodStore),
                    ResourceTypeName = feedItemName,
                    ActivityModel = this,
                    Category = TransactionCategory
                };
                return [ resourceRequest ];
            }
            return null;
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            // check for shortfall in request to apply to feeding
            if (resourceRequest.Provided > 0)
            {
                double propFed = resourceRequest.Required / resourceRequest.Provided;

                // feed with any modification
                foreach (var item in indFed)
                {
                    item.Item1.AddIntake(new LabourDietComponent()
                    {
                        AmountConsumed = item.Item2 * propFed,
                        FoodStore = resourceRequest.Resource as HumanFoodStoreType
                    });
                };

                SetStatusSuccessOrPartial(propFed < 1);
            }
        }
    }
}


