using Models.CLEM.Extras;
using APSIM.Core;
using APSIM.Shared.Utilities;
using Models.CLEM.Activities;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides reporting of grazing efficiency to the data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.ReportView")]
    [PresenterName("UserInterface.Presenters.CLEMReportResultsPresenter")]
    [ValidParent(ParentType = typeof(ZoneCLEM))]
    [ValidParent(ParentType = typeof(CLEMFolder))]
    [ValidParent(ParentType = typeof(Folder))]
    [Description("This report automatically generates the grazing limiters for each RuminantActivityGrazeHerd component present or created at runtime")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/GrazingEfficiency.htm")]
    public class ReportGrazingEfficiency : Models.Report
    {
        /// <summary>
        /// Gets or sets a value specifying whether to include the potential intake modifier from pasture quality.
        /// </summary>
        [Description("Include pasture quality potential intake modifier")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludePastureQualityLimiter { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the potential intake modifier from pasture biomass.
        /// </summary>
        [Description("Include pasture biomass potential intake modifier")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludePastureBiomassLimiter { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the potential intake modifier from grazing time.
        /// </summary>
        [Description("Include grazing time potential intake modifier")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludeGrazingTimeLimiter { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the potential intake modifier from competition.
        /// </summary>
        [Description("Include pasture shortfall potential intake modifier")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludeCompetitionLimiter { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the max proportion of diet that can be green.
        /// </summary>
        [Description("Include potential intake max green proportion")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludeIntakeGreenProportion { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the potential intake combined modifier.
        /// </summary>
        [Description("Include combined potential intake modifier")]
        [System.ComponentModel.DefaultValue(true)]
        public bool IncludeCombinedLimit { get; set; }

        /// <summary>An event handler responding to <c>FinalInitialise</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("FinalInitialise")]
        private void OnCommencing(object sender, EventArgs e)
        {
            var grzes = Structure.FindAll<RuminantActivityGrazePastureHerd>();
            var multiHerds = Structure.FindAll<RuminantType>().Count() > 1;
            var multiPaddock = grzes.Count() > 1;

            List<string> variableNames =
            [
                "[Clock].Today as Date"
            ];
            foreach (var grz in grzes)
            {
                if (IncludePastureQualityLimiter)
                    variableNames.Add($"[{grz.Name}].PotentialIntakePastureQualityLimiter as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "QualityLimiter")}");
                if (IncludePastureBiomassLimiter)
                    variableNames.Add($"[{grz.Name}].PotentialIntakePastureBiomassLimiter as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "BiomassLimiter")}");
                if (IncludeGrazingTimeLimiter)
                    variableNames.Add($"[{grz.Name}].PotentialIntakeGrazingTimeLimiter as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "GrazingTimeLimiter")}");
                if (IncludeCompetitionLimiter)
                    variableNames.Add($"[{grz.Name}].PotentialIntakeShortfallLimiter as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "ShortfallLimiter")}");
                if (IncludeCombinedLimit)
                    variableNames.Add($"[{grz.Name}].CombinedLimiter as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "CombinedLimiter")}");
                if (IncludeIntakeGreenProportion)
                    variableNames.Add($"[{grz.Name}].PotentialIntakeProportionGreenLimit as {PastureHerdIdenifier(grz.Name, multiPaddock, multiHerds, "PropDietGreen")}");
            }

            VariableNames = [.. variableNames];

            if (EventNames == null || EventNames.Length == 0)
            {
                EventNames = ["[Clock].CLEMEvents.CLEMEndOfTimeStep"];
            }

            SubscribeToEvents();
        }

        /// <summary>Builds a pasture-herd identifier for report column naming.</summary>
        /// <param name="modelName">The source model name.</param>
        /// <param name="multiPasture">A value specifying whether multiple pastures are present.</param>
        /// <param name="multiHerd">A value specifying whether multiple herds are present.</param>
        /// <param name="propertyName">The property name suffix.</param>
        /// <returns>The generated identifier string.</returns>
        private static string PastureHerdIdenifier(string modelName, bool multiPasture, bool multiHerd, string propertyName)
        {
            var nameParts = modelName.Split('_').Select(a => a.Replace(" ", "")).Skip(1).ToList();
            if (!multiPasture)
            {
                nameParts[0] = "";
            }

            if (!multiHerd)
            {
                nameParts[1] = "";
            }

            nameParts.Add(propertyName);
            return nameParts.Where(a => a != "").Join("_");
        }

    }
}


