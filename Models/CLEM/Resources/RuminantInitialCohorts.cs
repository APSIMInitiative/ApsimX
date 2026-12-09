using Models.CLEM.Extras;
using Docker.DotNet.Models;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Models.CLEM.DataReaders;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the all ruminant cohorts defining the initial population of a RuminantType.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyMultiModelView")]
    [PresenterName("UserInterface.Presenters.PropertyMultiModelPresenter")]
    [ValidParent(ParentType = typeof(RuminantType))]
    [Description("Holds the list of initial cohorts for a given ruminant herd")]
    [Version(1, 0, 3, "Includes ruminant cohort file reader option")]
    [Version(1, 0, 2, "Includes attribute specification for whole herd")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantInitialCohorts.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantInitialCohorts : CLEMModel
    {
        /// <summary>The resources holder component.</summary>
        [Link]
        private readonly ResourcesHolder resources = null;
        
        /// <summary>The name of managed pasture where individuals will be placed.</summary>
        private string nameOfManagedPastureFound = "";

        /// <summary>
        /// Gets or sets the managed pasture in which to place the cohorts.
        /// </summary>
        [Description("Pasture to place on")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Not specified", typeof(GrazeFoodStore) } })]
        public string ManagedPastureName { get; set; } = "Not specified";

        /// <summary>
        /// Gets or sets the name of model linked to ManagedPastureName that individuals will be placed in.
        /// </summary>
        public string NameOfManagedPastureForLocation => nameOfManagedPastureFound;

        /// <summary>
        /// Gets or sets a value specifying whether any SetPreviousConception components were found.
        /// </summary>
        [JsonIgnore]
        public bool ConceptionsFound { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether any SetAttribute components were found.
        /// </summary>
        [JsonIgnore]
        public bool AttributesFound { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether a weight warning occurred.
        /// </summary>
        public bool WeightWarningOccurred = false;

        /// <summary>An event handler responding to <c>DoInitialSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("DoInitialSummary")]
        private void OnDoInitialSummary(object sender, EventArgs e)
        {
            if (ManagedPastureName is not null && ManagedPastureName != "" && ManagedPastureName.StartsWith("Not specified") == false)
            {
                CLEMModel managedPasture = resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ManagedPastureName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop) as CLEMModel;
                nameOfManagedPastureFound = managedPasture?.Name ?? "";
            }

            foreach (FileRuminantCohorts cohortsReader in Structure.FindChildren<FileRuminantCohorts>().ToList())
            {
                foreach (RuminantTypeCohort cohort in cohortsReader.ReadCohortsFromFile())
                {
                    cohort.Parent = this;
                    cohort.MinimumTimeStepInterval = this.MinimumTimeStepInterval;
                    Structure.AddChild(cohort);
                    Links links = new();
                    links.Resolve(cohort as IModel, true, recurse: false);
                }
            }
        }

        /// <summary>
        /// Creates a list of the individual ruminants for this Ruminant Type (Breed).
        /// </summary>
        /// <param name="date">The date.</param>
        /// <returns>A list of ruminants.</returns>
        public List<Ruminant> CreateIndividuals(DateTime date)
        {
            List<ISetAttribute> initialCohortAttributes = [.. Structure.FindChildren<ISetAttribute>()];
            List<Ruminant> individuals = [];
            foreach (RuminantTypeCohort cohort in Structure.FindChildren<RuminantTypeCohort>())
            {
                individuals.AddRange(cohort.CreateIndividuals(initialCohortAttributes, date));
            }
            return individuals;
        }
    }
}
