using APSIM.Numerics;
using Models.CLEM.DataReaders;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents provide external resources from a resource reader.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Manage the input and output of external resources specified in a file")]
    [HelpUri(@"Content/Features/Activities/All resources/ManageExternalResource.htm")]
    [Version(1, 1, 1, "Implements filtering of resources used and multiplier component")]
    public class ResourceActivityManageExternal : CLEMActivityBase, IHandlesActivityCompanionModels, IValidatableObject
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link]
        private readonly CLEMEvents events = null;
        /// <summary>Cached value used for amount to do.</summary>
        private double[,] amountToDo;
        /// <summary>Cached value used for value to do.</summary>
        private double[,] valueToDo;
        /// <summary>Cached value used for packets to do.</summary>
        private double[,] packetsToDo;
        /// <summary>Cached value used for file resource.</summary>
        private FileResource fileResource = null;
        /// <summary>Cached value used for bank account.</summary>
        private FinanceType bankAccount = null;
        /// <summary>Cached value used for current entries.</summary>
        [JsonIgnore]
        [NonSerialized]
        private DataView currentEntries;
        /// <summary>Represents the <c>resource</c> value.</summary>
        [JsonIgnore]
        [NonSerialized]
        private List<(IResourceType resource, double amount)> resourcesForMonth;
        IEnumerable<string> resourceTypesToInclude = null;
        readonly Dictionary<string, (IResourceType, double)> allResources = [];

        /// <summary>
        /// Gets or sets the name of the resource data reader to use.
        /// </summary>
        [Description("Name of resource data reader")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Resource data reader required")]
        [Models.Core.Display(Type = DisplayType.DropDown, Values = "GetNameOfModelsByType", ValuesArgs = new object[] { new Type[] { typeof(FileResource) } })]
        public string ResourceDataReader { get; set; }

        /// <summary>
        /// Gets or sets the name of the bank account to use.
        /// </summary>
        [Description("Bank account to use")]
        [System.ComponentModel.DefaultValue("No financial transactions")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "No financial implications", typeof(Finance) } })]
        public string AccountName { get; set; }

        /// <summary>
        /// Gets or sets the names of resource columns to consider.
        /// </summary>
        /// <remarks>
        /// Provided as a comma delimited list of resource names. If blank, all resources will be considered.
        /// </remarks>
        [Description("Resource types considered")]
        [Tooltip("A comma delimited list of resource type names. Blank will include all resources")]
        public string ResourceColumnsToUse { get; set; }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                                        identifiers: [],
                                        measures: [
                                            "fixed",
                                            "per packet incoming",
                                            "per packet outgoing",
                                            "per amount incoming",
                                            "per amount outgoing",
                                            "per dollar value incoming",
                                            "per dollar value outgoing",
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
            if (AccountName != "No financial transactions")
            {
                bankAccount = Resources.FindResourceType<Finance, FinanceType>(this, AccountName, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);
            }

            Model parentZone = Structure.FindParents<Zone>().FirstOrDefault();
            if (parentZone != null)
            {
                fileResource = Structure.FindChild<FileResource>(ResourceDataReader, recurse: true);
            }

            resourcesForMonth = [];

            if ((ResourceColumnsToUse ?? "") != "")
            {
                resourceTypesToInclude = ResourceColumnsToUse.Split(",").Select(x => x.Trim());
            }

            // find all resources and check if related multiplier is available
            // place in dictionary for easy access during simulation
            if (fileResource != null)
            {
                foreach (var resourceName in fileResource.GetUniqueResourceTypes())
                {
                    string warn = "";
                    if (!resourceTypesToInclude.Any() || resourceTypesToInclude.Contains(resourceName))
                    {
                        IResourceType resource;
                        if (resourceName.Contains('.'))
                        {
                            resource = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, resourceName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
                        }
                        else
                        {
                            resource = Structure.FindChildren<IResourceType>(resourceName, relativeTo: Resources, recurse: true).FirstOrDefault();
                        }

                        switch (resource.GetType().ToString())
                        {
                            case "Models.CLEM.Resources.LandType":
                            case "Models.CLEM.Resources.RuminantType":
                            case "Models.CLEM.Resources.LabourType":
                            case "Models.CLEM.Resources.GrazeFoodStoreType":
                            case "Models.CLEM.Resources.OtherAnimalsType":
                                warn = $"[a={Name}] does not support [r={resource.GetType()}]\r\nThis resource will be ignored. Contact developers for more information";
                                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                                resource = null;
                                break;
                            default:
                                break;
                        }

                        double resourceMultiplier = 1;

                        if (resource != null)
                        {
                            var matchingResources = Structure.FindChildren<ResourceActivityExternalMultiplier>().Where(a => a.ResourceTypeName == (resource as CLEMModel).NameWithParent || a.ResourceTypeName == (resource as CLEMModel).Name);
                            if (matchingResources.Count() > 1)
                            {
                                warn = $"[a={Name}] could not distinguish between multiple occurrences of resource [r={resourceName}] provided by [x={fileResource.Name}] in the local [r=ResourcesHolder]\r\nEnsure all resource names are unique across stores, or use ResourceStore.ResourceType notation to specify resources in the input file";
                                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                            }
                            resourceMultiplier = Structure.FindChildren<ResourceActivityExternalMultiplier>().Where(a => a.ResourceTypeName == (resource as CLEMModel).NameWithParent || a.ResourceTypeName == (resource as CLEMModel).Name).FirstOrDefault()?.Multiplier ?? 1;
                        }
                        else
                        {
                            warn = $"[a={Name}] could not find the resource [r={resourceName}] provided by [x={fileResource.Name}] in the local [r=ResourcesHolder]\r\nExternal transactions with this resource will be ignored\r\nYou can either add this resource to your simulation or remove it from the input file to avoid this warning";
                            Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                        }

                        allResources.Add(resourceName, (resource, resourceMultiplier));
                    }
                }
            }
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            amountToDo = new double[,] { { 0, 0 }, { 0, 0 } };
            valueToDo = new double[,] { { 0, 0 }, { 0, 0 } };
            packetsToDo = new double[,] { { 0, 0 }, { 0, 0 } };

            // get data from reader for month
            currentEntries = fileResource.GetCurrentResourceData(events.TimeStepStart, resourceTypesToInclude, false);

            resourcesForMonth.Clear();

            if (currentEntries.Table.Rows != null)
            {
                foreach (DataRowView item in currentEntries)
                {
                    var resource = allResources[item[fileResource.ResourceNameColumnName].ToString()];
                    if(resource.Item1 != null)
                    {
                        // amount provided x any multiplier
                        double amount = Convert.ToDouble(item[fileResource.AmountColumnName], CultureInfo.InvariantCulture) * resource.Item2;

                        // get price of resource
                        ResourcePricing price = resource.Item1.Price(amount > 0 ? PurchaseOrSalePricingStyleType.Purchase : PurchaseOrSalePricingStyleType.Sale);

                        double amountAvailable = (amount < 0) ? Math.Min(Math.Abs(amount), resource.Item1.AmountAvailable) : amount;

                        double packets = amountAvailable / price.PacketSize;
                        if (price.UseWholePackets)
                        {
                            packets = Math.Truncate(packets);
                        }

                        if (MathUtilities.IsNegative(amount))
                        {
                            packetsToDo[0, 0] += packets;
                            amountToDo[0, 0] += packets * price.PacketSize;
                            valueToDo[0, 0] += packets * price.PricePerPacket;
                        }
                        else
                        {
                            packetsToDo[1, 0] += packets;
                            amountToDo[1, 0] += packets * price.PacketSize;
                            valueToDo[1, 0] += packets * price.PricePerPacket;
                        }
                        resourcesForMonth.Add((resource.Item1, amountAvailable));
                    }
                }
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per amount incoming" => amountToDo[1, 0],
                    "per packet incoming" => packetsToDo[1, 0],
                    "per dollar value incoming" => valueToDo[1, 0],
                    "per amount outgoing" => amountToDo[0, 0],
                    "per packet outgoing" => packetsToDo[0, 0],
                    "per dollar value outgoing" => valueToDo[0, 0],
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }

            return null;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();

            // incoming or outgoing shortfalls
            int skipped = 0;
            List<string> inOut = [];
            for (int i = 0; i < inOut.Count; i++)
            {
                var sel_shortfalls = shortfalls.Where(a => a.CompanionModelDetails.unit.Contains("incoming"));
                if (sel_shortfalls.Any())
                {
                    // purchase shortfalls
                    var unitShort = sel_shortfalls.FirstOrDefault();
                    if (OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.SkipActivity || OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                    {
                        skipped++;
                    }
                    else
                    {
                        amountToDo[i, 1] = unitShort.CompanionModelDetails.identifier.Split(" ").First() switch
                        {
                            "amount" => Convert.ToInt32(amountToDo[i, 0] * (1 - unitShort.Available / unitShort.Required)),
                            _ => throw new NotImplementedException($"Cannot use {unitShort.CompanionModelDetails.identifier} unit to influence ResourceActivitymanageExternal when shortfalls occur in [a={NameWithParent}]"),
                        };
                        if (unitShort.Available == 0)
                        {
                            Status = ActivityStatus.Warning;
                            AddStatusMessage($"Resource shortfall prevented any {inOut[i]} action");
                        }
                    }
                }
            }
            if (skipped == 2)
            {
                Status = ActivityStatus.Skipped;
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (resourcesForMonth.Count != 0)
            {
                double[] amountPerformed = [0, 0];
                // loop through all resources to exchange and make transactions
                foreach (var resourceItem in resourcesForMonth)
                {
                    double amount = resourceItem.amount;
                    bool isSale = (amount < 0);
                    amount = Math.Abs(amount);
                    ResourcePricing price = null;
                    if (bankAccount != null && resourceItem.resource is not FinanceType)
                    {
                        price = resourceItem.resource.Price((amount > 0 ? PurchaseOrSalePricingStyleType.Purchase : PurchaseOrSalePricingStyleType.Sale));
                    }

                    // transactions
                    if (isSale)
                    {
                        // sell, so limit to labour and amount available
                        double amountPossible = amountToDo[0, 0] - amountToDo[0, 1];
                        double amountRemaining = 0;
                        if (amountPossible > amountPerformed[0])
                        {
                            amountRemaining = amountPossible - amountPerformed[0];
                        }

                        amount = Math.Min(amountRemaining, Math.Min(amount, resourceItem.resource.AmountAvailable));
                        if (amount > 0)
                        {
                            if (price != null)
                            {
                                double packets = amount / price.PacketSize;
                                if (price.UseWholePackets)
                                {
                                    packets = Math.Truncate(packets);
                                    amount = packets * price.PacketSize;
                                }
                                bankAccount.AddToResource(packets * price.PricePerPacket, this, (resourceItem.resource as CLEMModel).NameWithParent, "External output");
                            }
                            ResourceRequest sellRequest = new()
                            {
                                ActivityModel = this,
                                Required = amount,
                                AllowTransmutation = false,
                                Category = "External output",
                                RelatesToResource = (resourceItem.resource as CLEMModel).NameWithParent
                            };
                            resourceItem.resource.RemoveFromResource(sellRequest);
                        }
                    }
                    else
                    {
                        double amountPossible = amountToDo[1, 0] - amountToDo[1, 1];
                        double amountRemaining = 0;
                        if (amountPossible > amountPerformed[1])
                        {
                            amountRemaining = amountPossible - amountPerformed[1];
                        }

                        amount = Math.Min(amountRemaining, amount);

                        // limit to labour and financial constraints as this is a purchase
                        if (amount > 0)
                        {
                            if (price != null)
                            {
                                // need to limit amount by financial constraints
                                double packets = amount / price.PacketSize;
                                if (price.UseWholePackets)
                                {
                                    packets = Math.Truncate(packets);
                                }

                                amount = packets * price.PacketSize;
                                ResourceRequest sellRequestDollars = new()
                                {
                                    ActivityModel = this,
                                    Required = packets * price.PacketSize,
                                    AllowTransmutation = false,
                                    Category = "External input",
                                    RelatesToResource = (resourceItem.resource as CLEMModel).NameWithParent
                                };
                                bankAccount.RemoveFromResource(sellRequestDollars);
                            }
                            resourceItem.resource.AddToResource(amount, this, (resourceItem.resource as CLEMModel).NameWithParent, "External input");
                        }
                    }
                }
            }
            else
            {
                if (MathUtilities.IsPositive(currentEntries.Count))
                {
                    Status = ActivityStatus.Warning;
                }

                return;
            }

            SetStatusSuccessOrPartial(amountToDo[0,1]+amountToDo[1,1] > 0);
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (fileResource == null)
            {
                yield return new ValidationResult("Unable to locate resource input file.\r\nAdd a [f=ResourceReader] component to the simulation tree.", ["FileResourceReader"]);
            }
        }
        #endregion
    }
}
