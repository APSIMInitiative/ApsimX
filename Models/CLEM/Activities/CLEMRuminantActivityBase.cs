using Models.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Models.CLEM.Resources;
using Models.CLEM.Groupings;
using Newtonsoft.Json;
using Models.CLEM.Interfaces;
using APSIM.Core;
using Models.CLEM.Extras;


namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides common functionality for all CLEM ruminant specific activities.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Description("This is the Ruminant specific version of the CLEM Activity Base Class and should not be used directly.")]
    public abstract class CLEMRuminantActivityBase : CLEMActivityBase
    {
        /// <summary>Represents the <c>reportedRestrictedBreed</c> value.</summary>
        private readonly bool reportedRestrictedBreed = false;
        
        /// <summary>Indicates whether reported restricted herd.</summary>
        private bool reportedRestrictedHerd = false;
        
        /// <summary>Indicates whether allow multiple breeds.</summary>
        private bool allowMultipleBreeds;
        
        /// <summary>Indicates whether allow multiple herds.</summary>
        private bool allowMultipleHerds;
        
        /// <summary>Indicates whether multiple herds.</summary>
        private bool multipleHerds = false;

        /// <summary>Gets or sets the list of filters (<c>RuminantActivityGroup</c>) that define the herd at the location of this activity in the simulation tree.</summary>
        [JsonIgnore]
        private List<RuminantActivityGroup> HerdFilters { get; set; }

        /// <summary>
        /// Gets the name of the herd determined for this activity.
        /// </summary>
        [JsonIgnore]
        public string PredictedHerdName { get; private set; }

        /// <summary>
        /// Gets the name of the herd determined for this activity to be used in display.
        /// </summary>
        [JsonIgnore]
        public string PredictedHerdNameToDisplay { get {return (multipleHerds?PredictedHerdName:""); }  }

        /// <summary>
        /// Gets the breed determined for this activity.
        /// </summary>
        [JsonIgnore]
        public string PredictedHerdBreed { get; private set; }

        /// <summary>
        /// Gets or sets the herd resource for this simulation zone.
        /// </summary>
        [JsonIgnore]
        protected private RuminantHerd HerdResource { get; set; }

        /// <summary>
        /// Provides functionality to setup herd details such as getting the set herd filters and performing all checks
        /// used during initialisation of the activity.
        /// </summary>
        /// <param name="allowMultipleBreeds">If set to <c>true</c> allows multiple breeds.</param>
        /// <param name="allowMultipleHerds">If set to <c>true</c> allows multiple herds.</param>
        public void InitialiseHerd(bool allowMultipleBreeds, bool allowMultipleHerds)
        {
            HerdResource = Resources.FindResourceGroup<RuminantHerd>();
            GetHerdFilters();
            this.allowMultipleBreeds = allowMultipleBreeds;
            this.allowMultipleHerds = allowMultipleHerds;
            DetermineHerdName();
        }

        /// <summary>Provides the set herd filters relating to the activity storing them in the HerdFilters property.</summary>
        private void GetHerdFilters()
        {
            HerdFilters = [];
            IModel current = this as IModel;
            while (current.GetType() != typeof(ZoneCLEM))
            {
                var filterGroup = current.Children.OfType<RuminantActivityGroup>();
                if (filterGroup.Count() > 1)
                {
                    Summary.WriteMessage(this, "Multiple [f=RuminantActivityGroups] have been supplied as children of [a=" + current.Name +"]"+ Environment.NewLine + ". Only the first [f=RuminantActivityGroup] will be used.", MessageType.Warning);
                }

                if (filterGroup.FirstOrDefault() != null)
                {
                    HerdFilters.Insert(0, filterGroup.FirstOrDefault());
                }

                current = current.Parent;
            }
        }

        /// <summary>
        /// Provides individuals of specified type (T) in current herd based on current herd filters and any additional
        /// filter criteria provided.
        /// </summary>
        /// <typeparam name="T">The type of individuals to return (i.e. RuminantMale, RuminantFemale)</typeparam>
        /// <param name="herdStyle">
        /// A value specifying the herd selection style. Default NotForSale.
        /// </param>
        /// <param name="excludeFlags">
        /// A list of HerdChangeReasons to exclude individuals matching flag. Default null.
        /// </param>
        /// <param name="includeCheckHerdMeetsCriteria">
        /// A value to specify whether to perform checks and report issues. Only expected once per activity or if herd
        /// changing. Default false.
        /// </param>
        /// <param name="individualsToConsider">
        /// Provides the base herd to use instead of the default CurrentHerd object.
        /// </param>
        /// <returns>A list of individuals in the herd.</returns>
        protected private IEnumerable<T> GetIndividuals<T>(GetRuminantHerdSelectionStyle herdStyle = GetRuminantHerdSelectionStyle.NotMarkedForSale, List<HerdChangeReason> excludeFlags = null, bool includeCheckHerdMeetsCriteria = false, List<Ruminant> individualsToConsider = null) where T: Ruminant
        {
            if (herdStyle == GetRuminantHerdSelectionStyle.ForPurchase)
            {
                return HerdResource.PurchaseIndividuals.OfType<T>().Where(a => (allowMultipleBreeds || a.Breed == PredictedHerdBreed) & (allowMultipleHerds || a.HerdName == PredictedHerdName));
            }
            else
            {
                bool readyForSale = herdStyle == GetRuminantHerdSelectionStyle.MarkedForSale;
                if (individualsToConsider is null)
                {
                    return CurrentHerd(includeCheckHerdMeetsCriteria).OfType<T>().Where(a => ((allowMultipleBreeds || a.Breed == PredictedHerdBreed) & (allowMultipleHerds || a.HerdName == PredictedHerdName)) && (herdStyle == GetRuminantHerdSelectionStyle.AllOnFarm || a.IsReadyForSale == readyForSale) && (excludeFlags is null || !excludeFlags.Contains(a.SaleFlag)));
                }
                else
                {
                    return individualsToConsider.OfType<T>().Where(a => ((allowMultipleBreeds || a.Breed == PredictedHerdBreed) & (allowMultipleHerds || a.HerdName == PredictedHerdName)) && (herdStyle == GetRuminantHerdSelectionStyle.AllOnFarm || a.IsReadyForSale == readyForSale) && (excludeFlags is null || !excludeFlags.Contains(a.SaleFlag)));
                }
            }
        }

        /// <summary>
        /// Provides the unique individuals from a list where there are multiple, potentially overlapping filter groups.
        /// </summary>
        /// <param name="filters">The filter groups to include.</param>
        /// <param name="herd">The individuals to filter.</param>
        /// <param name="structure">Structure instance.</param>
        /// <returns>A list of unique individuals.</returns>
        public static IEnumerable<T> GetUniqueIndividuals<T>(IEnumerable<RuminantGroup> filters, IEnumerable<T> herd, IStructure structure) where T: Ruminant
        {
            // no filters provided
            if (!filters.Any())
            {
                return herd;
            }
            // check that no filters will filter all groups otherwise return all
            var emptyFilters = filters.Where(a => structure.FindChildren<Filter>(relativeTo: a).Any() == false);
            if (emptyFilters.Any())
            {
                // account for any sorting or reduced takes
                foreach (var empty in emptyFilters.Where(a => structure.FindChildren<ISort>(relativeTo: a).Any() || structure.FindChildren<TakeFromFiltered>(relativeTo: a).Any()))
                {
                    herd = empty.Filter(herd);
                }

                return herd;
            }
            else
            {
                // get unique individuals across all filters
                if (filters.Count() > 1)
                {
                    IEnumerable<T> unique = [];
                    foreach (var selectFilter in filters)
                    {
                        unique = unique.Union(selectFilter.Filter(herd)).DistinctBy(a => a.ID);
                    }

                    return unique;
                }
                else
                {
                    return filters.FirstOrDefault().Filter(herd);
                }
            }
        }


        /// <summary>
        /// Provides the current herd from all herd filters at or above the current activity.
        /// </summary>
        /// <param name="includeCheckHerdMeetsCriteria">
        /// A value specifying whether to perform check and report issues. Only once per activity. Default is false.
        /// </param>
        /// <returns>The resulting value.</returns>
        public IEnumerable<Ruminant> CurrentHerd(bool includeCheckHerdMeetsCriteria = false)
        {
            if (HerdFilters == null)
            {
                throw new ApsimXException(this, $"Herd filters have not been defined for [a={Name}{Environment.NewLine}You need to perform InitialiseHerd() in CLEMInitialiseActivity for this activity. Please report this issue to CLEM developers.");
            }

            if (includeCheckHerdMeetsCriteria && (!allowMultipleBreeds | !allowMultipleHerds))
            {
                CheckHerd();
            }

            if (HerdResource == null)
            {
                throw new ApsimXException(this, $"No ruminant herd has been defined for [a={Name}]{Environment.NewLine}You need to add Ruminants to the resources section of this simulation setup.");
            }

            IEnumerable<Ruminant> herd = HerdResource.Herd;
            foreach (RuminantActivityGroup group in HerdFilters)
            {
                herd = group.Filter(herd);
            }

            return herd;
        }

        /// <summary>Determines the herd name from individuals available, filter details or resources.</summary>
        private void DetermineHerdName()
        {
            // This approach currently assumes the herd is defined in initial cohorts or the activity filter groups provided.
            // Any multiple herd or breed conflicts will only be reported here based on initial herd and the requirements of the activity.
            // There are no subsequent checks for multiple breed or herd as the herd is accessed by activities unless check herd is selected in CurrentHerd method.

            PredictedHerdBreed = "N/A";
            PredictedHerdName = "N/A";

            // get herd name and breed for use if no individuals are available.

            var herd = CurrentHerd(false);
            // check for multiple breeds
            if (herd.Select(a => a.Breed).Distinct().Skip(1).Any())
            {
                if (!allowMultipleBreeds)
                {
                    throw new ApsimXException(this, $"Multiple breeds were detected in current herd for [a={this.Name}]{Environment.NewLine}Ensure a Ruminant Activity Group defines a single breed for this activity.");
                }

                PredictedHerdBreed = "Multiple";
            }
            if (herd.Select(a => a.HerdName).Distinct().Skip(1).Any())
            {
                if (!allowMultipleHerds)
                {
                    throw new ApsimXException(this, $"Multiple herd names were detected in current herd for [a={this.Name}]{Environment.NewLine}Use a Ruminant Activity Group to specify a single herd for this activity.");
                }

                PredictedHerdName = "Multiple";
                multipleHerds = true;
            }

            if (herd.Any())
            {
                if (PredictedHerdBreed != "Multiple")
                {
                    PredictedHerdBreed = herd.FirstOrDefault().Breed;
                }

                if (PredictedHerdName != "Multiple")
                {
                    PredictedHerdName = herd.FirstOrDefault().HerdName;
                }
            }
            else
            {
                var ruminantTypeChildren = Structure.FindChildren<RuminantType>(relativeTo: HerdResource);
                if (!ruminantTypeChildren.Any())
                {
                    throw new ApsimXException(this, $"No Ruminant Type exists for Activity [a={Name}]{Environment.NewLine}Please supply a ruminant type in the Ruminant Group of the Resources");
                }
                else if (ruminantTypeChildren.Count() == 1)
                {
                    // try use the only herd in the model
                    PredictedHerdBreed = ruminantTypeChildren.FirstOrDefault().Parameters.General?.Breed ?? "N/A";
                    PredictedHerdName = ruminantTypeChildren.FirstOrDefault().Name;
                }
                else
                {
                    // look through filters for a herd name
                    foreach (var filtergroup in HerdFilters)
                    {
                        foreach (var filter in filtergroup.Children.OfType<FilterByProperty>())
                        {
                            if (filter.PropertyOfIndividual == "Breed")
                            {
                                if (PredictedHerdBreed != "N/A" && PredictedHerdBreed != filter.Value.ToString() && !allowMultipleBreeds)
                                {
                                    // multiple breeds in filter.
                                    throw new ApsimXException(this, $"Multiple breeds are used to filter the herd for Activity [a={Name}]{Environment.NewLine}Ensure the herd comprises of a single breed for this activity.");
                                }

                                PredictedHerdBreed = filter.Value.ToString();
                            }
                            if (filter.PropertyOfIndividual == "HerdName")
                            {
                                if (PredictedHerdName != "N/A" && !allowMultipleHerds)
                                {
                                    // multiple breeds in filter.
                                    throw new ApsimXException(this, $"Multiple herd names are used to filter the herd for Activity [a={Name}]{Environment.NewLine}Ensure the herd comprises of a single herd for this activity.");
                                }

                                PredictedHerdName = filter.Value.ToString();
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Performs checks on the single breed and herd status of herd.</summary>
        private void CheckHerd()
        {
            IEnumerable<Ruminant> herd = CurrentHerd(false);
            if (!allowMultipleBreeds)
            {
                // check for multiple breeds
                if (herd.Select(a => a.Breed).Distinct().Skip(1).Any())
                {
                    throw new ApsimXException(this, $"Multiple breeds were detected in current herd for Manage Activity [a={Name}]{Environment.NewLine}Use a Ruminant Filter Group to specify a single breed for this activity.");
                }

                // check for filter limited herd and set warning
                IEnumerable<Ruminant> fullHerd = HerdResource.Herd.Where(a => a.Breed == PredictedHerdBreed);
                if (fullHerd.Count() != herd.Count() && reportedRestrictedBreed)
                {
                    Summary.WriteMessage(this, $"The herd being used for management Activity [a={Name}] is a subset of the available herd for the breed." + Environment.NewLine + "Check that [f=RuminantFilterGroup] is not restricting the herd as the activity is not considering all individuals.", MessageType.Warning);
                    reportedRestrictedHerd = true;
                }
            }
            if (!allowMultipleHerds)
            {
                // check for multiple breeds
                if (herd.Select(a => a.HerdName).Distinct().Skip(1).Any())
                {
                    throw new ApsimXException(this, $"Multiple herd types were detected in current herd for Manage Activity [a={Name}]{Environment.NewLine}Use a Ruminant Filter Group to specify a single herd for this activity.");
                }

                // check for filter limited herd and set warning
                IEnumerable<Ruminant> fullHerd = HerdResource.Herd.Where(a => a.HerdName == PredictedHerdName);
                if (fullHerd.Count() != herd.Count() && !reportedRestrictedHerd)
                {
                    Summary.WriteMessage(this, $"The herd being used for management Activity [a={Name}] is a subset of the available herd for the herd name." + Environment.NewLine + "Check that [f=RuminantActivityGroup] above or [f=RuminantActivityGroup] are not restricting the herd as the activity is not considering all individuals.", MessageType.Warning);
                    reportedRestrictedHerd = true;
                }
            }
        }
    }
}
