using Models.CLEM.Groupings;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="OtherAnimalsType"/> on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all other animals types (not ruminants) in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Other animals/OtherAnimals.htm")]
    public class OtherAnimals : ResourceBaseWithTransactions
    {
        /// <summary>
        /// Gets or sets the last group of individuals to be added or removed (for reporting).
        /// </summary>
        [JsonIgnore]
        public OtherAnimalsTypeCohort LastCohortChanged { get; set; }

        /// <summary>
        /// Provides the selected cohorts filtered by multiple cohort groups.
        /// </summary>
        /// <param name="filtergroups">The filtergroups.</param>
        /// <param name="includeTakeFilters">The includeTakeFilters.</param>
        /// <returns>An IEnumerable list of selected cohorts from all OtherAnimalTypes.</returns>
        public IEnumerable<OtherAnimalsTypeCohort> GetCohorts(IEnumerable<OtherAnimalsGroup> filtergroups, bool includeTakeFilters)
        {
            IEnumerable<OtherAnimalsType> otherAnimalTypes;

            if(filtergroups != null && filtergroups.Any())
                otherAnimalTypes = Structure.FindChildren<OtherAnimalsType>().Where(a => filtergroups.Any(b => b.SelectedOtherAnimalsType == a));
            else
                otherAnimalTypes = Structure.FindChildren<OtherAnimalsType>();

            foreach (OtherAnimalsType otherAnimalType in otherAnimalTypes)
            {
                foreach (OtherAnimalsTypeCohort cohort in otherAnimalType.GetCohorts(filtergroups?.Where(a => a.SelectedOtherAnimalsType == otherAnimalType)??null, includeTakeFilters))
                    yield return cohort;
            }
        }
    }
}
