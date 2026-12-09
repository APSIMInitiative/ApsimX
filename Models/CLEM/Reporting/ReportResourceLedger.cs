using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides reporting of every transaction occurring in a <c href="ResourceStore"/> (ledger) to the data store.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.ReportView")]
    [PresenterName("UserInterface.Presenters.CLEMReportResultsPresenter")]
    [ValidParent(ParentType = typeof(ZoneCLEM))]
    [ValidParent(ParentType = typeof(CLEMFolder))]
    [ValidParent(ParentType = typeof(Folder))]
    [Description("This report automatically generates a ledger of resource transactions")]
    [Version(1, 0, 4, "Report style property allows Type and Amount transaction reporting")]
    [Version(1, 0, 3, "Now includes Category and RelatesTo fields for grouping in analysis.")]
    [Version(1, 0, 2, "Updated to enable ResourceUnitsConverter to be used.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Reporting/Ledgers.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ReportResourceLedger : Report, ICLEMUI
    {
        /// <summary>Link to the ResourceHolder.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <summary>Link to the Summary.</summary>
        [Link]
        private readonly ISummary summary = null;

        /// <summary>
        /// Gets or sets the report group to consider.
        /// </summary>
        [Description("Resource group")]
        [Category("General", "Resources")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourceGroupsAvailable")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "A single Resource group must be provided for the Ledger Report")]
        public string ResourceGroupsToReport { get; set; }

        /// <summary>
        /// Gets or sets a value specifying a valuie indicating the style of transaction report to use.
        /// </summary>
        [Description("Style of report")]
        [Category("General", "Resources")]
        public ReportTransactionStyle ReportStyle { get; set; } = ReportTransactionStyle.GainAndLossColumns;

        /// <summary>
        /// Gets or sets a value specifying whether report all losses as negative values.
        /// </summary>
        [Summary]
        [Description("Report losses as negative")]
        [Category("General", "Extras")]
        public bool ReportLossesAsNegative { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether to include price conversion if available.
        /// </summary>
        [Summary]
        [Description("Include resource pricing")]
        [Category("Financial", "Properties")]
        public bool IncludePrice { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether to include financial year.
        /// </summary>
        [Summary]
        [Description("Include financial year")]
        [Category("Financial", "Properties")]
        public bool IncludeFinancialYear { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether to include unit conversion if available.
        /// </summary>
        [Summary]
        [Description("Include all unit conversions")]
        [Category("General", "Extras")]
        public bool IncludeConversions { get; set; } = false;

        /// <summary>
        /// Gets or sets the transaction category levels to include.
        /// </summary>
        [Summary]
        [Description("Number of TransactionCategory levels to include as columns")]
        [Category("Transactions", "Categories")]
        public int TransactionCategoryLevels { get; set; }

        /// <summary>
        /// Gets or sets the names of Transaction category levels columns.
        /// </summary>
        [Summary]
        [Description("List of TransactionCategory level column names")]
        [Category("Transactions", "Categories")]
        public string TransactionCategoryLevelColumnNames { get; set; }

        /// <summary>
        /// Gets or sets a list of custom variables to include.
        /// </summary>
        [Summary]
        [Description("Custom variables")]
        [Category("General", "Extras")]
        [Core.Display(Type = DisplayType.MultiLineText)]
        public string[] CustomVariableNames { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the a value to identify the style of reporting age.
        /// </summary>
        [Summary]
        [Description("Style of reporting animal age")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public ReportAgeType ReportRuminantAge { get; set; } = ReportAgeType.Days;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: adult equivalents.
        /// </summary>
        [Summary]
        [Description("Include Adult Equivalent")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantAE { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: Breed.
        /// </summary>
        [Summary]
        [Description("Include Ruminant.Breed")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantBreed { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: category.
        /// </summary>
        [Summary]
        [Description("Include category (sale flag)")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantCategory { get; set; } = true;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: change direction.
        /// </summary>
        [Summary]
        [Description("Include change direction")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantChangeDirection { get; set; } = true;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: class.
        /// </summary>
        [Summary]
        [Description("Include Ruminant.Class")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantClass { get; set; } = true;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: ID.
        /// </summary>
        [Summary]
        [Description("Include Ruminant.ID")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(EnabledCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantID { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: Location.
        /// </summary>
        [Summary]
        [Description("Include Ruminant.Location")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(EnabledCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantLocation { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: herdname as relates to.
        /// </summary>
        [Summary]
        [Description("Include herd name as RelatesTo")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantRelatesTo { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: Sex.
        /// </summary>
        [Summary]
        [Description("Include sex of animal")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantOrOtherAnimalPropertiesVisible")]
        public bool IncludeRuminantSex { get; set; } = true;

        /// <summary>
        /// Gets or sets a value specifying whether include herd ledger property: weight.
        /// </summary>
        [Summary]
        [Description("Include weight of animal")]
        [Category("Ruminant", "Report properties")]
        [Core.Display(VisibleCallback = "RuminantOrOtherAnimalPropertiesVisible")]
        public bool IncludeRuminantWeight { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether to include daily growth rate from birth.
        /// </summary>
        [Summary]
        [Description("Include daily growth rate from birth")]
        [Category("Ruminant", "Report properties")]
        [System.ComponentModel.DefaultValueAttribute(false)]
        [Core.Display(VisibleCallback = "RuminantPropertiesVisible")]
        public bool IncludeRuminantGrowthRate { get; set; } = false;

        /// <inheritdoc/>
        public string SelectedTab { get; set; }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            int lossModifier = -1;
            if (ReportLossesAsNegative)
            {
                lossModifier = 1;
            }

            // check if running from a CLEM.Market
            bool market = (Structure.FindParent<Zone>(recurse: true).GetType() == typeof(Market));

            List<string> variableNames =
            [
                "[Clock].Today as Date"
            ];
            if (IncludeFinancialYear)
            {
                Finance financeStore = resources.FindResourceGroup<Finance>();
                if (financeStore != null)
                    variableNames.Add($"[Resources].{financeStore.Name}.FinancialYear as FY");
            }

            List<string> eventNames = [];

            if (ResourceGroupsToReport != null && ResourceGroupsToReport.Trim() != "")
            {
                // check it is a ResourceGroup
                CLEMModel model = resources.FindResource<ResourceBaseWithTransactions>(ResourceGroupsToReport);
                if (model == null)
                {
                    summary.WriteMessage(this, String.Format("Invalid resource group [{0}] in ReportResourceBalances [{1}]\r\nEntry has been ignored", this.ResourceGroupsToReport, this.Name), MessageType.Warning);
                }
                else
                {
                    bool pricingIncluded = false;
                    if (model.GetType() == typeof(RuminantHerd))
                    {
                        pricingIncluded = Structure.FindChildren<AnimalPricing>(relativeTo: model, recurse: true).Any(a => a.Enabled);

                        if (IncludeRuminantID)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.ID as uID");
                        if (IncludeRuminantBreed)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.Breed as Breed");
                        if (IncludeRuminantSex)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.Sex as Sex");
                        switch (ReportRuminantAge)
                        {
                            case ReportAgeType.None:
                                break;
                            case ReportAgeType.Days:
                                variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.AgeInDays as Age");
                                break;
                            case ReportAgeType.FractionOfYears:
                                variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.AgeInYears as Age");
                                break;
                            case ReportAgeType.WholeYears:
                                variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.AgeinWholeYears as Age");
                                break;
                            default:
                                break;
                        }
                        if (IncludeRuminantWeight)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.Weight.Live as LiveWeight");
                        if (IncludeRuminantAE)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.Weight.AdultEquivalent as AE");
                        if (IncludeRuminantLocation)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.Location as Location");
                        if (IncludeRuminantCategory)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.SaleFlag as Category");
                        if (IncludeRuminantClass)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.FullClass as Class");
                        if (IncludeRuminantRelatesTo)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.HerdName as RelatesTo");
                        if (IncludeRuminantChangeDirection)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.PopulationChangeDirection as Change");
                        if (IncludeRuminantGrowthRate)
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastIndividualChanged.GrowthRate as GrowthRate");
                        // ToDo: add pricing for ruminants including buy and sell pricing
                        // Needs update in CLEMResourceTypeBase and link between ResourcePricing and AnimalPricing.
                    }
                    else
                    {
                        if (model.GetType() == typeof(OtherAnimals))
                        {
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastCohortChanged.Sex as Sex");
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastCohortChanged.AgeInDays as Age");
                        }

                        pricingIncluded = Structure.FindChildren<ResourcePricing>(relativeTo: model, recurse: true).Any(a => a.Enabled);

                        if (ReportStyle == ReportTransactionStyle.GainAndLossColumns)
                        {
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.Gain as Gain");
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.Loss * {lossModifier} as Loss");
                        }
                        else
                        {
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.TransactionType as Type");
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.AmountModifiedForLoss({ReportLossesAsNegative}) as Amount");
                        }

                        // get all converters for this type of resource
                        if (IncludeConversions)
                        {
                            var converterList = Structure.FindChildren<ResourceUnitsConverter>(relativeTo: model, recurse: true).Select(a => a.Name).Distinct();
                            if (converterList != null)
                            {
                                foreach (var item in converterList)
                                {
                                    if (ReportStyle == ReportTransactionStyle.GainAndLossColumns)
                                    {
                                        variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""{item}"",""gain"",{ReportLossesAsNegative}) as {item}_Gain");
                                        variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""{item}"",""loss"",{ReportLossesAsNegative}) as {item}_Loss");
                                    }
                                    else
                                    {
                                        variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""{item}"", {ReportLossesAsNegative}) as {item}_Amount");
                                    }
                                }
                            }
                        }

                        // add pricing
                        if (IncludePrice && pricingIncluded)
                        {
                            if (ReportStyle == ReportTransactionStyle.GainAndLossColumns)
                            {
                                variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""$gain"",""gain"", {ReportLossesAsNegative}) as Price_Gain");
                                variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""$loss"",""loss"", {ReportLossesAsNegative}) as Price_Loss");
                            }
                            else
                            {
                                variableNames.Add($@"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ConvertTo(""$gain"", {ReportLossesAsNegative}) as Price_Amount");
                            }
                        }

                        variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.ResourceType.Name as Resource");
                        // if this is a multi CLEM model simulation then add a new column with the parent Zone name
                        var simulation = Structure.FindParent<Simulation>(recurse: true);
                        if (Structure.FindChild<Market>(relativeTo: simulation) != null)
                        {
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.Activity.CLEMParentName as Source");
                        }
                        variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.Activity.Name as Activity");
                        variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.RelatesToResource as RelatesTo");
                        if (TransactionCategoryLevels == 0)
                        {
                            variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.Category as Category");
                        }
                        else
                        {
                            for (int i = 1; i <= TransactionCategoryLevels; i++)
                            {
                                string colname = $"Category{i}";
                                string[] parts = [.. TransactionCategoryLevelColumnNames.Split(',').Distinct()];
                                if (parts.Length >= i && parts[i - 1].Trim() != "")
                                {
                                    colname = parts[i - 1].Replace(" ", "");
                                }

                                variableNames.Add($"[Resources].{this.ResourceGroupsToReport}.LastTransaction.CategoryByLevel({i}) as {colname}");
                            }
                        }
                    }
                }
                eventNames.Add($"[Resources].{this.ResourceGroupsToReport}.TransactionOccurred");
            }

            if (CustomVariableNames != null)
            {
                variableNames.AddRange(CustomVariableNames);
            }

            VariableNames = [.. variableNames];
            EventNames = [.. eventNames];
            SubscribeToEvents();
        }

        /// <summary>
        /// Provides provide a list of resource group components available.
        /// </summary>
        /// <returns>A list of names of components.</returns>
        public IEnumerable<string> GetResourceGroupsAvailable()
        {
            List<string> results = [];
            Zone zone = Structure.FindParent<Zone>(recurse: true);
            if (zone is not null)
            {
                ResourcesHolder resources = Structure.FindChild<ResourcesHolder>(relativeTo: zone);
                if (resources is not null)
                {
                    foreach (var model in Structure.FindChildren<ResourceBaseWithTransactions>(relativeTo: resources))
                    {
                        results.Add(model.Name);
                    }
                }
            }
            return results.AsEnumerable();
        }

        /// <summary>
        /// Determines if a ruminant type has been selected.
        /// </summary>
        /// <returns>True if the ledger reports ruminant resources, otherwise false.</returns>
        public bool RuminantPropertiesVisible()
        {
            return Structure.Find<RuminantHerd>((ResourceGroupsToReport ?? "").Split(".").FirstOrDefault()) != null;
        }

        /// <summary>
        /// Determines if a ruminant or other animal type has been selected.
        /// </summary>
        /// <returns>True if the ledger reports ruminant or other animal resources, otherwise false.</returns>
        public bool RuminantOrOtherAnimalPropertiesVisible()
        {
            return RuminantPropertiesVisible() || Structure.Find<OtherAnimals>((ResourceGroupsToReport ?? "").Split(".").FirstOrDefault()) != null;
        }
    }
}


