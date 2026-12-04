using Models.Core;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Models.CLEM.Groupings;
using Models.Core.Attributes;
using APSIM.Numerics;
using APSIM.Core;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides common functionality for all CLEM activities.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [Description("This is the CLEM Activity Base Class and should not be used directly.")]
    [Version(1, 0, 1, "")]
    public abstract class CLEMActivityBase: CLEMModel, IReportPartialResourceAction
    {
        /// <summary>
        /// Provides access to the in scope <c>ResourcesHolder</c>.
        /// </summary>
        [Link(ByName = true, IsOptional = true)]
        public ResourcesHolder Resources = null;

        /// <summary>
        /// Provides access to the in scope <c>ActivitiesHolder</c>.
        /// </summary>
        [Link]
        [NonSerialized]
        public ActivitiesHolder ActivitiesHolder = null;

        /// <summary>Indicates whether enabled.</summary>
        private bool enabled = true;
        
        /// <summary>Cached value used for parent zone.</summary>
        private ZoneCLEM parentZone = null;
        
        /// <summary>Represents the <c>string</c> value.</summary>
        private readonly Dictionary<string, object> companionModelsPresent = [];
        
        /// <summary>Represents the <c>type</c> value.</summary>
        private protected Dictionary<(string type, string identifier, string unit), double?> valuesForCompanionModels = [];
        
        /// <summary>Represents the <c>string</c> value.</summary>
        private readonly Dictionary<string, LabelsForCompanionModels> companionModelLabels = [];
        
        /// <summary>Represents the <c>statusMessageList</c> value.</summary>
        private readonly List<string> statusMessageList = [];

        /// <summary>
        /// Gets or sets the label to assign each transaction created by this activity in ledgers.
        /// </summary>
        [Description("Category for transactions")]
        [Category("Simulation", "Reporting")]

        [Models.Core.Display(Order = 500)]
        virtual public string TransactionCategory { get; set; }

        /// <inheritdoc/>
        [Description("Insufficient resources available action")]
        [Category("Simulation", "Action")]
        [Models.Core.Display(Order = 1000)]
        public OnPartialResourcesAvailableActionTypes OnPartialResourcesAvailableAction { get; set; }

        ///<inheritdoc/>
        public bool AllowsPartialResourcesAvailable { get { return OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.UseAvailableResources || OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.UseAvailableWithImplications; } }

        /// <summary>
        /// Gets or sets the current list of resources requested by the activity.
        /// </summary>
        [JsonIgnore]
        public List<ResourceRequest> ResourceRequestList { get; set; } = [];

        /// <inheritdoc/>
        [JsonIgnore]
        public ActivityStatus Status { get; set; }

        /// <inheritdoc/>
        [JsonIgnore]
        public string StatusMessage { get { return string.Join(Environment.NewLine, statusMessageList); }}

        /// <summary>
        /// Gets or sets a value specifying the Resource allocation style for this activity.
        /// </summary>
        [JsonIgnore]
        public ResourceAllocationStyle AllocationStyle { get; set; }

        /// <summary>
        /// Gets a value indicating whether the activity is currently enabled and should be performed.
        /// </summary>
        /// <remarks>
        /// This is a cascade property and is defined by ancestors.
        /// </remarks>
        [JsonIgnore]
        public bool ActivityEnabled
        {
            get
            {
                return enabled;
            }
            set
            {
                if (value != enabled)
                {
                    foreach (var child in Structure.FindChildren<CLEMActivityBase>())
                    {
                        child.ActivityEnabled = value;
                    }
                }

                enabled = value;
            }
        }

        /// <summary>
        /// Gets a multiplier to be applied to all outcomes and is determined by the <c>ZoneCLEM</c> component.
        /// </summary>
        public double FarmMultiplier
        {
            get
            {
                parentZone ??= Structure.FindParent<ZoneCLEM>(recurse: true);

                if (parentZone is null)
                {
                    return 1;
                }
                else
                {
                    return parentZone.FarmMultiplier;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether all checks to determine if the activity should be performed are met.
        /// </summary>
        /// <returns>True if timing is OK, otherwise false.</returns>
        public virtual new bool TimingOK
        {
            get
            {
                // use timing to not perform activity based on Enabled state
                if (!ActivityEnabled)
                {
                    return false;
                }

                // sum all where true=0 and false=1 so that all must be zero to get a sum total of zero or there are no timers
                int result = 0;
                IModel current = this as IModel;
                while (current.GetType() != typeof(ZoneCLEM) & current.GetType() != typeof(Market))
                {
                    if (current is CLEMModel)
                    {
                        result += (current as CLEMModel).ActivityTimers.Sum(a => a.ActivityDue ? 0 : 1);
                    }
                    current = current.Parent as IModel;
                }
                return (result == 0);
            }
        }

        /// <summary>
        /// Provides a value indicating whether the activity is to be performed on a specified date.
        /// </summary>
        /// <param name="date">The date to check.</param>
        /// <returns>True if activity timing conditions are met for the specified date, otherwise false.</returns>
        public bool TimingCheck(DateTime date)
        {
            // use timing to not perform activity based on Enabled state
            if (ActivityEnabled)
            {
                // sum all where true=0 and false=1 so that all must be zero to get a sum total of zero or there are no timers
                int result = 0;
                IModel current = this as IModel;
                while (current.GetType() != typeof(ZoneCLEM))
                {
                    if (current is CLEMModel)
                    {
                        result += (current as CLEMModel).ActivityTimers.Sum(a => a.Check(date) ? 0 : 1);
                    }
                    current = current.Parent as IModel;
                }
                return (result == 0);
            }
            return false;
        }

        /// <summary>
        /// Gets a value indicating whether any timers in the simulation tree affect this activity.
        /// </summary>
        /// <returns>True if timers exist, otherwise false.</returns>
        public bool TimingExists
        {
            get
            {
                // sum all where true=0 and false=1 so that all must be zero to get a sum total of zero or there are no timers
                int result = 0;
                IModel current = this as IModel;
                while (current.GetType() != typeof(ZoneCLEM))
                {
                    if (current is CLEMModel)
                    {
                        result += (current as CLEMModel).ActivityTimers.Count();
                    }
                    current = current.Parent;
                }
                return (result != 0);
            }
        }

        /// <summary>
        /// Provides the activity status or raises an error based on resource shortfalls occurring.
        /// </summary>
        /// <param name="shortfallOccurred">A value indicating whether a resource shortfall occurred.</param>
        public void SetStatusSuccessOrPartial(bool shortfallOccurred = false)
        {
            if (Status != ActivityStatus.Warning)
            {
                if (shortfallOccurred)
                {
                    if (OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                    {
                        throw new ApsimXException(this, $"Shortfall of resources occurred in [a={NameWithParent}]{Environment.NewLine}Ensure resources are available, enable transmutation, or set OnPartialResourcesAvailableAction to [UseResourcesAvailable]");
                    }
                    else
                    {
                        if (Status != ActivityStatus.Skipped)
                        {
                            this.Status = ActivityStatus.Partial;
                        }
                    }
                }
                else
                {
                    if (Status == ActivityStatus.NotNeeded)
                    {
                        Status = ActivityStatus.Success;
                    }
                }
            }
        }

        #region Companion child model handling

        /// <summary>
        /// Provides a list of identifier or measure labels provided to child companion components
        /// of type <typeparamref name="T"></typeparamref> and thus defines the types of companion components that can
        /// be used by this activity.
        /// </summary>
        /// <param name="labelType">The type of labels to provide.</param>
        /// <typeparam name="T">Companion child model type</typeparam>
        /// <exception cref="NotImplementedException">
        /// Thrown if the current instance does not support companion models.
        /// </exception>
        /// <returns>List of labels available.</returns>
        public List<string> CompanionModelLabels<T>(CompanionModelLabelType labelType) where T : IActivityCompanionModel
        {
            if (this is IHandlesActivityCompanionModels)
            {
                LabelsForCompanionModels labels;
                if (companionModelLabels.TryGetValue(typeof(T).Name, out LabelsForCompanionModels value))
                {
                    labels = value;
                }
                else
                {
                    labels = DefineCompanionModelLabels(typeof(T).Name);
                    companionModelLabels.Add(typeof(T).Name, labels);
                }
                switch (labelType)
                {
                    case CompanionModelLabelType.Identifiers:
                        return labels.Identifiers;
                    case CompanionModelLabelType.Measure:
                        return labels.Measures;
                    default:
                        break;
                }
                return [];
            }
            else
            {
                throw new NotImplementedException($"[a={NameWithParent}] does not support Companion models to perform custom tasks with resource provision.");
            }
        }

        /// <summary>
        /// Provides the labels available for the supplied companion model type.
        /// </summary>
        /// <param name="type">Specifies the companion model type name.</param>
        /// <returns>A <see cref="LabelsForCompanionModels"/> containing all labels.</returns>
        public virtual LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return new LabelsForCompanionModels();
        }

        /// <summary>
        /// Provides a transaction category based on settings in ZoneCLEM and <c>TransactionCategory</c> properties of
        /// this activity and ancestors.
        /// </summary>
        /// <param name="model">The activity used to derive transaction category values.</param>
        /// <param name="structure">The structure used to locate parent components.</param>
        /// <param name="relatesToValue">The relates-to value used when replacing the <c>[RelatesTo]</c> token.</param>
        /// <returns>Provides the transaction category string for this activity context.</returns>
        public static string UpdateTransactionCategory(CLEMActivityBase model, IStructure structure, string relatesToValue = "")
        {
            List<string> transCatsList = [];
            if (model.parentZone is null)
            {
                model.parentZone = structure.FindParent<ZoneCLEM>(relativeTo: model, recurse: true);
                if (model.parentZone is null)
                {
                    return "";
                }
            }

            if (model.parentZone.BuildTransactionCategoryFromTree && model.Parent is CLEMActivityBase)
            {
                transCatsList.Add((model.Parent as CLEMActivityBase).TransactionCategory);
            }

            transCatsList.Add(model.parentZone.UseModelNameAsTransactionCategory ? ((model.TransactionCategory == "_") ? "" : model.Name) : model.TransactionCategory);
            transCatsList.RemoveAll(a => a == "");

            string transCat = (transCatsList.Count != 0) ? String.Join(".", transCatsList.Where(a => a != null)) : "";

            if (transCat.Contains("[RelatesTo]"))
            {
                transCat = transCat.Replace("[RelatesTo]", relatesToValue??"");
            }

            return transCat;
        }

        /// <summary>An event handler responding to <c>DoInitialSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoInitialSummary")] 
        protected virtual void OnInitialSummary(object sender, EventArgs e)
        {
            // create Transaction category based on Zone settings
            TransactionCategory = UpdateTransactionCategory(this, Structure);
            Status = ActivityStatus.NoTask; 
        }

        /// <summary>An event handler responding to <c>DoInitialSummary</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoInitialSummary")]
        protected virtual void OnStartOfSimulationGetCompanionModels(object sender, EventArgs e)
        {
            // if this activity supports companion child models for controlling resource requirements
            if (this is IHandlesActivityCompanionModels)
            {
                foreach (Type componentType in Structure.FindChildren<IActivityCompanionModel>().Select(a => a.GetType()).Distinct())
                {
                    switch (componentType.Name)
                    {
                        case "RuminantDeathGroup":
                        case "RuminantDeathGroupRate":
                        case "RuminantDeathGroupCondition":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<RuminantDeathGroup>());
                            break;
                        case "RuminantGroup":
                        case "RuminantGroupLinked":
                            companionModelsPresent.Add("RuminantGroup", LocateCompanionModels<RuminantGroup>());
                            break;
                        case "RuminantFeedGroup":
                        case "RuminantFeedGroupMonthly":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<RuminantFeedGroup>());
                            break;
                        case "LabourRequirement":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<LabourRequirement>());
                            break;
                        case "ActivityFee":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<ActivityFee>());
                            break;
                        case "RuminantTrucking":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<RuminantTrucking>());
                            break;
                        case "GreenhouseGasActivityEmission":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<GreenhouseGasActivityEmission>());
                            break;
                        case "Relationship":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<Relationship>());
                            break;
                        case "OtherAnimalsGroup":
                            companionModelsPresent.Add("OtherAnimalsGroup", LocateCompanionModels<OtherAnimalsGroup>());
                            break;
                        case "OtherAnimalsFeedGroup":
                            companionModelsPresent.Add(componentType.Name, LocateCompanionModels<OtherAnimalsFeedGroup>());
                            break;
                        default:
                            throw new NotSupportedException($"{componentType.Name} not currently supported as activity companion component");
                    }
                }
            }
        }

        /// <summary>
        /// Provides all activity-specified companion models by type and identifier.
        /// </summary>
        /// <typeparam name="T">The companion model type</typeparam>
        /// <param name="identifier">Identifier label.</param>
        /// <param name="mustBeProvidedByUser">
        /// A value to specify whether the parent requesting assumes the user will provide an instance of
        /// this child in the simulation tree.
        /// </param>
        /// <param name="addNewIfEmpty">
        /// A value to specify whether a new IEnumerable is created with a new() instance of T.
        /// </param>
        /// <returns>IEnumerable of T found.</returns>
        protected private IEnumerable<T> GetCompanionModelsByIdentifier<T>(bool mustBeProvidedByUser, bool addNewIfEmpty, string identifier = "") where T : IActivityCompanionModel, new()
        {
            if (companionModelsPresent.ContainsKey(typeof(T).Name))
            {
                if (companionModelsPresent[typeof(T).Name] is Dictionary<string, IEnumerable<T>> foundTypeDictionary)
                {
                    if (foundTypeDictionary.TryGetValue(identifier, out IEnumerable<T> value))
                    {
                        return value;
                    }
                    else
                    {
                        if (CompanionModelLabels<T>(CompanionModelLabelType.Identifiers).Contains(identifier) == false)
                        {
                            throw new NotSupportedException($"[{GetType().Name}] does not support the identifier [{identifier}]{Environment.NewLine}Internal error during request for companion child models: request support from developers.");
                        }
                    }
                }
            }
            if (mustBeProvidedByUser)
            {
                string warn = $"[a={NameWithParent}] requires at least one [{typeof(T).Name}] as a companion component {((identifier == "") ? "with the appropriate identifier" : $"with the Identifier set as [{identifier}]")} to specify individuals";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
            }
            else
            {
                if (addNewIfEmpty)
                {
                    // This is a bit of a hack because I don't understand what this method does. It creates RuminantGroup instances
                    // but doesn't seem to add them to any parent model. The problem with this is that the 'Node' property in
                    // 'Model' will be null, which in turn means any Find... method calls will through an 'object not set...' error.
                    // For now, I have called Node.Create which it shouldn't do.
                    T newObj = new();
                    if (newObj is INodeModel nodeModel)
                    {
                        Node.Create(nodeModel);
                    }

                    return [newObj];
                }
            }
            return null;
        }

        /// <summary>
        /// This method creates a dictionary of groups of components by identifier provided by the parent model.
        /// </summary>
        /// <typeparam name="T">Type of component to consider</typeparam>
        /// <returns>Dictionary of groups of components by identifier.</returns>
        public Dictionary<string, IEnumerable<T>> LocateCompanionModels<T>() where T : IActivityCompanionModel, new()
        {
            Dictionary<string, IEnumerable<T>> filters = [];

            var ids = CompanionModelLabels<T>(CompanionModelLabelType.Identifiers) ?? 
                throw new Exception($"Identifiers have not been correctly configured for companion models of type [{typeof(T).Name}] of [{GetType().Name}]{Environment.NewLine}Invalid setup of [{GetType().Name}].LocateCompanionModels<T>(). Contact developers for assistance");
            
            if (ids.Count != 0 == false)
            {
                ids.Add("");
            }

            foreach (var id in ids)
            {
                var iChildren = Structure.FindChildren<T>().Where(a => (a.Identifier??"") == id && a.Enabled);
                if (iChildren.Any())
                {
                    filters.Add(id, iChildren);
                    // if this type provides units for use by children add them
                    bool unitsProvided = CompanionModelLabels<T>(CompanionModelLabelType.Measure).Count != 0;
                    if (unitsProvided)
                    {
                        foreach (var item in iChildren)
                        {
                            string unitsLabel = (unitsProvided ? item.Measure : "");
                            if (!valuesForCompanionModels.ContainsKey((typeof(T).Name, id, unitsLabel)))
                            {
                                valuesForCompanionModels.Add((typeof(T).Name, id, unitsLabel), 0);
                            }
                        }
                    }
                }
            }
            return filters;
        }

        /// <summary>
        /// Provides a formatted error message for an unknown companion model.
        /// </summary>
        /// <param name="model">Model throwing the error.</param>
        /// <param name="companionLabels">The details of labels sought based on type, identifier and unit.</param>
        /// <returns>Formatted error string for exception.</returns>
        public static string UnknownCompanionModelErrorText(CLEMActivityBase model, (string type, string identifier, string unit) companionLabels)
        {
            return $"Type [{companionLabels.type}] is not supported by {model.GetType().Name}: [a={model.NameWithParent}]";
        }

        /// <summary>
        /// Provides a formatted error message for an unknown identifier.
        /// </summary>
        /// <param name="model">Model throwing the error.</param>
        /// <param name="companionLabels">The details of labels sought.</param>
        /// <returns>Formatted error string for exception.</returns>
        public static string UnknownIdentifierErrorText(CLEMActivityBase model, (string type, string identifier, string unit) companionLabels)
        {
            return $"Unknown identifier [{companionLabels.identifier}] used for [{companionLabels.type}] in [{model.GetType().Name}]: [{model.NameWithParent}]";
        }

        /// <summary>
        /// Provides a formatted error message for unknown units.
        /// </summary>
        /// <param name="model">Model throwing the error.</param>
        /// <param name="companionLabels">The details of labels sought.</param>
        /// <returns>Formatted error string for exception.</returns>
        public static string UnknownUnitsErrorText(CLEMActivityBase model, (string type, string identifier, string unit) companionLabels)
        {
            return $"Unknown or invalid units [{((companionLabels.unit == "") ? "Blank" : companionLabels.unit)}] specified by companion component [{companionLabels.type}] {(((companionLabels.identifier ?? "")!="")?$"with the identifier [{companionLabels.identifier}]":"")} in [{model.GetType().Name}]: [a={model.NameWithParent}]";
        }

        #endregion

        /// <summary>
        /// Adds a new message to the list of current status messages.
        /// </summary>
        /// <param name="message">The message to be added.</param>
        public void AddStatusMessage(string message)
        {
            statusMessageList.Add(message);
        }

        /// <summary>
        /// Undertakes cascading calls for activities performed for all dynamically created activities.
        /// </summary>
        /// <param name="level">The current level of activity nesting.</param>
        /// <param name="fromSetup">Indicates if the call is from the setup phase.</param>
        public void ReportActivityStatus(int level, bool fromSetup = false)
        {
            this.TriggerOnActivityPerformed(level, fromSetup);
            level++;
            string spaces = new(' ', level * 2);

            // report all timers in setup step to provide all components in 
            // report all timers that were due this time step
            // report timer status and messages when not from setup
            foreach (IActivityTimer timer in ActivityTimers)
            {
                // report activity performed.
                if (fromSetup | timer.ActivityDue)
                {
                    ActivitiesHolder?.ReportActivityPerformed(new ActivityPerformedEventArgs
                    {
                        Name = spaces + (timer as IModel).Name,
                        Status = (timer.ActivityDue) ? ActivityStatus.Timer : ActivityStatus.NoTask,
                        Id = (timer as CLEMModel).UniqueID.ToString(),
                        ModelType = (int)ActivityPerformedType.Timer,
                        StatusMessage = timer.StatusMessage
                    });
                }
                timer.StatusMessage = "";
            }
            // call activity performed for all children of type CLEMActivityBase
            foreach (CLEMActivityBase activity in Structure.FindChildren<CLEMActivityBase>())
            {
                activity.ReportActivityStatus(level, fromSetup);
            }
        }

        /// <summary>An event handler responding to <c>CLEMGetResourcesRequired</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMGetResourcesRequired")]
        protected virtual void OnGetResourcesPerformActivity(object sender, EventArgs e)
        {
            if (AllocationStyle != ResourceAllocationStyle.Manual)
            {
                ManageActivityResourcesAndTasks();
            }
        }

        /// <summary>
        /// Performs an acticity's resource management, rund and reports transactions.
        /// </summary>
        public void ManuallyGetResourcesPerformActivity()
        {
            ManageActivityResourcesAndTasks();
        }

        /// <summary>
        /// Provides the current metric value from the parent for a specified companion model.
        /// </summary>
        /// <param name="companionModel">Reference to companion model.</param>
        /// <returns>Current metric for the child.</returns>
        public double ValueForCompanionModel(IActivityCompanionModel companionModel)
        {
            if (!valuesForCompanionModels.ContainsKey((companionModel.GetType().Name, companionModel.Identifier ?? "", companionModel.Measure ?? "")))
            {
                throw new ApsimXException(this, $"Units for [{companionModel.GetType().Name}]-[{companionModel.Identifier ?? "BLANK"}]-[{companionModel.Measure ?? "BLANK"}] have not been calculated by [a={NameWithParent}] before this request.{Environment.NewLine}Code issue. See Developers");
            }

            var unitsProvided = valuesForCompanionModels[(companionModel.GetType().Name, companionModel.Identifier ?? "", companionModel.Measure ?? "")];
            
            return unitsProvided is null
                ? throw new ApsimXException(this, $"Units for [{companionModel.GetType().Name}]-[{companionModel.Identifier ?? "BLANK"}]-[{companionModel.Measure ?? "BLANK"}] have not been calculated by [a={NameWithParent}] before this request.{Environment.NewLine}Code issue. See Developers")
                : unitsProvided.Value;
        }

        /// <summary>
        /// Provides perform the activity based on the availablity of required resources if the timer if ok while interacting with companion models and other tools.
        /// </summary>
        /// <param name="identifier">An optional identifier to filter companion models.</param>
        protected virtual void ManageActivityResourcesAndTasks(string identifier = "")
        {
            if (!Enabled)
            {
                Status = ActivityStatus.Ignored;
                return;
            }

            if (!TimingOK)
            {
                Status = ActivityStatus.NoTask;
                return;
            }

            // get ready for time step
            PrepareForTimestep();

            // allow all companion models to prepare after initial parent info calculated
            if (this is IHandlesActivityCompanionModels)
            {
                // get all companion models except filter groups
                foreach (IActivityCompanionModel companionChild in Structure.FindChildren<IActivityCompanionModel>().Where(a => identifier == "" || (a.Identifier ?? "") == identifier))
                {
                    if (companionChild is CLEMActivityBase cChild)
                    {
                        cChild.Status = ActivityStatus.Ignored;
                    }

                    companionChild.PrepareForTimestep();
                }
            }

            // add resources needed based on method supplied by activity
            // set the metric values for identifiable children as they will follow in next loop
            var requests = RequestResourcesForTimestep();
            if (requests != null)
            {
                ResourceRequestList.AddRange(requests);
            }

            // get all companion related expense requests
            if (this is IHandlesActivityCompanionModels)
            {
                // get all companion models except filter groups
                foreach (IActivityCompanionModel companionChild in Structure.FindChildren<IActivityCompanionModel>().Where(a => identifier == "" || (a.Identifier ?? "") == identifier))
                {
                    if (valuesForCompanionModels.Count != 0 && valuesForCompanionModels.Where(a => a.Key.type == companionChild.GetType().Name).Any())
                    {
                        var unitsProvided = ValueForCompanionModel(companionChild);
                        if (MathUtilities.IsPositive(unitsProvided))
                        {
                            if (companionChild is CLEMActivityBase cChild)
                            {
                                cChild.Status = ActivityStatus.Success;
                            }

                            foreach (ResourceRequest request in companionChild.RequestResourcesForTimestep(unitsProvided))
                            {
                                request.ActivityModel ??= this;

                                request.CompanionModelDetails = (companionChild.GetType().Name, companionChild.Identifier, companionChild.Measure);
                                ResourceRequestList.Add(request);
                            }
                        }
                    }
                }
            }

            // check availability and ok to proceed
            CheckResources(ResourceRequestList, Guid.NewGuid());

            if(Status == ActivityStatus.Skipped)
            {
                return;
            }

            // adjust if needed using method supplied by activity
            AdjustResourcesForTimestep();

            if (ResourceRequestList is not null && ReportShortfalls(ResourceRequestList) == false)
            {
                // take resources
                // if no resources required perform Activity if code is present.
                // if resources are returned (all available or UseResourcesAvailable action) perform Activity
                if (TakeResources(ResourceRequestList) || (ResourceRequestList.Count == 0))
                {
                    PerformTasksForTimestep(); //based on method supplied by activity

                    // for all companion models to generate create resources where needed
                    if (this is IHandlesActivityCompanionModels)
                    {
                        // get all companion models except filter groups
                        foreach (IActivityCompanionModel companionChild in Structure.FindChildren<IActivityCompanionModel>().Where(a => identifier == "" || (a.Identifier ?? "") == identifier))
                        {
                            if (valuesForCompanionModels.Count != 0 && valuesForCompanionModels.Where(a => a.Key.type == companionChild.GetType().Name).Any())
                            {
                                var unitsProvided = ValueForCompanionModel(companionChild);
                                // negative unit value (-99999) means the units were ok, but the model has alerted us to a problem that should be reported as an error.
                                if (MathUtilities.IsNegative(unitsProvided))
                                {
                                    if (companionChild is CLEMActivityBase)
                                    {
                                        (companionChild as CLEMActivityBase).Status = ActivityStatus.Warning;
                                    }
                                }
                                else
                                {
                                    if (companionChild is CLEMActivityBase && (companionChild as CLEMActivityBase).Status != ActivityStatus.Skipped)
                                    {
                                        companionChild.PerformTasksForTimestep(unitsProvided);
                                    }
                                }
                            }
                        }
                    }

                }
            }
        }

        /// <summary>
        /// Provides the minimum proportion shortfall across all the current resource requests.
        /// </summary>
        /// <returns>An IEnumerable of <c>ResourceRequest</c> representing the minimum proportion found.</returns>
        public IEnumerable<ResourceRequest> MinimumShortfallProportion()
        {
            double min = 1;
            if (ResourceRequestList != null && ResourceRequestList.Count != 0)
            {
                // does shortfall work by resource?
                var shortfallRequests =  ResourceRequestList.Where(a => MathUtilities.IsNegative(a.Available - a.Required) && (a.ActivityModel as IReportPartialResourceAction).OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.UseAvailableWithImplications);
                if (shortfallRequests.Any())
                {
                    ResourceRequest minRequest = shortfallRequests.OrderBy(a => a.Available / a.Required).FirstOrDefault();
                    min = minRequest.Available / minRequest.Required;
                    foreach (var request in ResourceRequestList.Where(a => a != minRequest && MathUtilities.IsGreaterThan(a.Available / a.Required, min)))
                    {
                        request.Required *= min;
                    }

                    // recalculate shortfalls in case any reduction in required removed request from shortfalls
                    return [.. shortfallRequests];
                }
            }
            return [];
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <remarks>
        /// This is a check to ensure that the parent activity has provided the correct identifiers and units for
        /// All companion child models.
        /// </remarks>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        protected virtual void OnValidateIdentifiableChildrenIdentifiersAndUnits(object sender, EventArgs e)
        {
            if (this is IHandlesActivityCompanionModels)
            {
                foreach (var iChild in Structure.FindChildren<IActivityCompanionModel>())
                {
                    // standardise the type if needed
                    string iChildType = (iChild is RuminantGroupLinked) ? "RuminantGroup" : iChild.GetType().Name;

                    var identifiers = DefineCompanionModelLabels(iChildType).Identifiers;

                    // tests for invalid identifier
                    bool test = ((iChild.Identifier ?? "") == "") && identifiers.Count != 0;
                    bool test2 = ((iChild.Identifier ?? "") != "") && !identifiers.Contains(iChild.Identifier ?? "");
                    if (test | test2)
                    {
                        string warn = $"Invalid parameter value in {(iChild as CLEMModel).FullPath}{Environment.NewLine}PARAMETER: Identifier";
                        warn += $"{Environment.NewLine}DESCRIPTION: Unknown identifier value [{(((iChild.Identifier ?? "") == "") ? "BLANK" : iChild.Identifier)}]";
                        warn += $"{Environment.NewLine}PROBLEM: The specified identifier is not valid for the parent activity [a={NameWithParent}]{Environment.NewLine}Select an identifier from the list. If only the invalid value is displayed, edit the simulation file (change value to null) or delete and replace the component.";
                        Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                    }

                    var units = DefineCompanionModelLabels(iChildType).Measures;
                    test = ((iChild.Measure ?? "") == "") == (units.Count != 0);
                    test2 = ((iChild.Measure ?? "") != "") && !units.Contains(iChild.Measure ?? "");
                    if (test | test2)
                    {
                        string warn = $"Invalid parameter value in {(iChild as CLEMModel).FullPath}{Environment.NewLine}PARAMETER: Units of measure";
                        warn += $"{Environment.NewLine}DESCRIPTION: Unknown units of measure [{(((iChild.Measure ?? "") == "") ? "BLANK" : iChild.Measure)}]";
                        warn += $"{Environment.NewLine}PROBLEM: The specified units are not valid for the parent activity [a={NameWithParent}]{Environment.NewLine}Select units of measure from the list. If only the invalid value is displayed, edit the simulation file (change value to null) or delete and replace the component.";
                        Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                    }
                }
            }
        }

        /// <summary>
        /// Prepares the activity for the current time step.
        /// </summary>
        /// <remarks>
        /// Additional functionality is provided in derived classes.
        /// </remarks>
        public virtual void PrepareForTimestep()
        {
            if (this is not IActivityTimer && this is not ActivityFolder)
            {
                Status = ActivityStatus.NotNeeded;
            }
            return;
        }

        /// <summary>
        /// Provides the list of resources and amounts needed in the time step.
        /// </summary>
        /// <param name="argument">An optional argument to provide additional information to the activity.</param>
        /// <returns>A list of <c>ResourceRequest</c> defining resources needed.</returns>
        public virtual List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            return null;
        }

        /// <summary>
        /// Adjusts resources to account for shortfalls in required resources before they are taken from resource pools.
        /// </summary>
        protected virtual void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                string warn = $"[a={GetType().Name}] activity [a={NameWithParent}] does not support resource shortfalls influencing the activity outcomes.{Environment.NewLine}Companion components with ShortfallAffectsActivity [true] will only apply [UseResourceAvailable] action.";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
            }
            return;
        }

        /// <summary>
        /// Performs all tasks after the requested resources have been provided.
        /// </summary>
        /// <param name="argument">An optional argument to provide additional information to the activity.</param>
        public virtual void PerformTasksForTimestep(double argument = 0)
        {
            return;
        }

        /// <summary>
        /// Gets a value indicating whether the activity is limited by a labour shortfall.
        /// </summary>
        /// <value>True if the labour limit is set, otherwise false.</value>
        public bool IsLabourLimitSet
        {
            get
            {
                return Structure.FindChildren<LabourRequirement>().Where(a => a.OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.UseAvailableWithImplications).Any();
            }
        }

        /// <summary>
        /// Performs checks of resource availability and arranges transmutation if needed.
        /// </summary>
        /// <param name="resourceRequests">List of resource requests.</param>
        /// <param name="uniqueActivityID">The Activity Unique id.</param>
        /// <returns>True if all requested resources are available after any transmutation, otherwise false.</returns>
        public bool CheckResources(IEnumerable<ResourceRequest> resourceRequests, Guid uniqueActivityID)
        {
            if (resourceRequests is null || !resourceRequests.Any())
            {
                return true;
            }

            foreach (ResourceRequest request in resourceRequests)
            {
                request.ActivityID = uniqueActivityID;
                request.Available = 0;

                // If resource group does not exist then provide required.
                // This means when resource is not added to model it will not limit simulations
                if (request.ResourceType == null || Resources.FindResource(request.ResourceType) == null)
                {
                    request.Available = request.Required;
                    request.Provided = request.Required;
                }
                else
                {
                    if (request.ResourceType == typeof(Labour))
                    {
                        // get available labour based on rules and filter groups
                        request.Available = TakeLabour(request, false, this, Resources, (request.ActivityModel as IReportPartialResourceAction).AllowsPartialResourcesAvailable, Structure);
                    }
                    else
                    {
                        request.Available = TakeNonLabour(request, false);
                    }
                }
            }

            // for testing. report any requests with no activity model provided
            if (resourceRequests.Where(a => a.ActivityModel is null).Any())
            {
                throw new NotImplementedException($"Unknown ActivityModel in ResourceRequest for [{NameWithParent}]{Environment.NewLine}Code based error: contact developers");
            }

            // report any requests with a non CLEMActivityBase activity model provided
            var wrongType = resourceRequests.Where(a => (a.ActivityModel is IReportPartialResourceAction) == false);
            if (wrongType.Any())
            {
                throw new NotImplementedException($"Unsupported ActivityModel type [{string.Join("]&[", wrongType.Select(a => a.ActivityModel.GetType().ToString()))}] in ResourceRequest for [{NameWithParent}]{Environment.NewLine}Code based error: contact developers");
            }

            // get requests needing transmutation - must be flagged UseResourcesAvailable
            IEnumerable<ResourceRequest> shortfallsToTransmute = resourceRequests.Where(a => MathUtilities.IsNegative(a.Available - a.Required));
            if (shortfallsToTransmute.Any())
            {
                // check what transmutations can occur
                Resources.TransmutateShortfall(shortfallsToTransmute);
            }

            // if still in shortfall after attempting to to transmute and ShortfallAction is skipped set ability to transmute to false
            foreach (var skipped in shortfallsToTransmute.Select(a => a.ActivityModel).OfType<IReportPartialResourceAction>().Where(a => a.OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.SkipActivity))
            {
                skipped.Status = ActivityStatus.Skipped;
            }

            // if error and stop on shortfall and shortfalls still occur after any transmutation
            // recalculate shortfalls ignoring any components with skip action
            shortfallsToTransmute = resourceRequests.Where(a => MathUtilities.IsNegative(a.Available - a.Required) && (a.ActivityModel as IReportPartialResourceAction).Status != ActivityStatus.Skipped);
            if (shortfallsToTransmute.Any())
            {
                if(shortfallsToTransmute.Where(a => a.TransmutationPossible == false).Any())
                {
                    switch (OnPartialResourcesAvailableAction)
                    {
                        case OnPartialResourcesAvailableActionTypes.ReportErrorAndStop:
                            Status = ActivityStatus.Critical;
                            string errorMessage = "";
                            // if this is a labour shortfall, improve the error message
                            foreach (var shortfallItem in shortfallsToTransmute)
                            {
                                if (shortfallItem.ActivityModel is LabourRequirement)
                                {
                                    errorMessage = $"[f={shortfallItem.ActivityModel.NameWithParent}] with shortfall action for [a={this.NameWithParent}] cannot provide all labour resources needed for [a={NameWithParent}]{Environment.NewLine}The reason [{shortfallItem.ShortfallStatus}] states labour could not be added as whole individuals for the full amount requested.";
                                    Warnings.CheckAndWrite(errorMessage, Summary, this, MessageType.Error);
                                    throw new ApsimXException(this, errorMessage);
                                }
                            }

                            errorMessage = $"Insufficient resources [r={string.Join(", ", shortfallsToTransmute.Select(a => (a.Resource as CLEMModel).NameWithParent))}] for [a={this.NameWithParent}] with [Report error and stop] selected when resource shortfall occurs";
                            Warnings.CheckAndWrite(errorMessage, Summary, this, MessageType.Error);
                            throw new ApsimXException(this, errorMessage);
                        case OnPartialResourcesAvailableActionTypes.SkipActivity:
                            Status = ActivityStatus.Skipped;
                            break;
                        default:
                            break;
                    }
                }

                // if we get to this point we have handled situation where shortfalls occurred and skip or error set as OnPartialResourceAction
                // OR at least one transmutation successful and PerformWithPartialResources
                if (Status != ActivityStatus.Skipped)
                {
                    // do transmutations.
                    // this uses the current zone resources, but will find markets if needed in the process
                    Resources.TransmutateShortfall(shortfallsToTransmute, false);

                    // recheck resource amounts now that resources have been topped up
                    foreach (ResourceRequest request in resourceRequests)
                    {
                        // get resource
                        if (request.Resource != null)
                        {
                            request.Available = 0;
                            // get amount available
                            request.Available = Math.Min(request.Resource.AmountAvailable, request.Required);
                        }
                    }
                }
            }

            // false if skipped to ignore next section and take resources or perform any tasks
            return (Status != ActivityStatus.Skipped);
        }

        /// <summary>
        /// Provides shortfalls reporting and determines the activity status.
        /// </summary>
        /// <param name="resourceRequests">List of resource requests.</param>
        /// <returns>True if the activity status is set to <see cref="ActivityStatus.Skipped"/> after handling shortfalls, otherwise false.</returns>
        public bool ReportShortfalls(IEnumerable<ResourceRequest> resourceRequests)
        {
            bool componentError = false;
            // report any resource deficits here including if activity is skip or shortfall
            foreach (var item in resourceRequests.Where(a => MathUtilities.IsPositive(a.Required - a.Available)))
            {
                if ((item.ActivityModel as IReportPartialResourceAction).OnPartialResourcesAvailableAction == OnPartialResourcesAvailableActionTypes.ReportErrorAndStop)
                {
                    string warn = $"Insufficient [r={item.ResourceType.Name}] from [a={item.ActivityModel.Name}] {((item.ActivityModel != this) ? $"in [a={NameWithParent}]" : "")}{Environment.NewLine}[Report error and stop] is selected as action when shortfall of resources. Ensure sufficient resources are available or change OnPartialResourcesAvailableAction setting";
                    (item.ActivityModel as IReportPartialResourceAction).Status = ActivityStatus.Critical;
                    Warnings.CheckAndWrite(warn, Summary, this, MessageType.Error);
                    componentError = true;
                }

                ResourceRequestEventArgs rrEventArgs = new() { Request = item };

                if (item.Resource != null && Structure.FindParent<Market>(relativeTo: item.Resource as Model, recurse: true) != null)
                {
                    ActivitiesHolder marketActivities = Structure.FindChild<ActivitiesHolder>(relativeTo: Resources.FoundMarket);
                    marketActivities?.ReportActivityShortfall(rrEventArgs);
                }
                else
                    ActivitiesHolder.ReportActivityShortfall(rrEventArgs);

                if (Status != ActivityStatus.Skipped && (item.ActivityModel as IReportPartialResourceAction).OnPartialResourcesAvailableAction != OnPartialResourcesAvailableActionTypes.SkipActivity)
                {
                    Status = ActivityStatus.Partial;
                }
            }
            if (componentError)
            {
                string errorMessage = $"Insufficient resources for components of [a={this.NameWithParent}] with [Report error and stop] selected as action when shortfall of resources";
                Warnings.CheckAndWrite(errorMessage, Summary, this, MessageType.Error);
                Status = ActivityStatus.Critical;
                throw new ApsimXException(this, errorMessage);
            }

            return (Status == ActivityStatus.Skipped);
        }

        /// <summary>
        /// Performs removal of resources based on Resource Request List provided.
        /// </summary>
        /// <param name="resourceRequestList">A list of resources required.</param>
        /// <returns>True if resources are processed and the activity is not ignored, otherwise false.</returns>
        public bool TakeResources(List<ResourceRequest> resourceRequestList)
        {
            // no resources required or this is an Activity folder.
            if ((resourceRequestList == null) || (resourceRequestList.Count == 0))
            {
                return false;
            }

            // remove activity resources
            // remove all shortfall requests marked as skip
            resourceRequestList.RemoveAll(a => MathUtilities.IsNegative(a.Available - a.Required) && (a.ActivityModel as IReportPartialResourceAction).AllowsPartialResourcesAvailable == false);
            var requestsToWorkWith = resourceRequestList;

            if (requestsToWorkWith.Count != 0)
            {
                // all ok with this activity partial resources setting and all identifiable components.
                foreach (ResourceRequest request in requestsToWorkWith)
                {
                    // get resource
                    request.Provided = 0;
                    // do not take if the resource does not exist
                    if (request.ResourceType != null && Resources.FindResource(request.ResourceType) != null)
                    {
                        if (request.ResourceType == typeof(Labour))
                        {
                            // get available labour based on rules.
                            request.Available = TakeLabour(request, true, this, Resources, (request.ActivityModel as IReportPartialResourceAction).AllowsPartialResourcesAvailable, Structure);
                        }
                        else
                        {
                            request.Available = TakeNonLabour(request, true);
                        }

                        if (request.ActivityModel is IActivityCompanionModel cpm && request.Provided < request.Required)
                        {
                            (cpm as CLEMActivityBase).Status = ActivityStatus.Partial;
                        }
                    }
                }
            }

            return Status != ActivityStatus.Ignored;
        }

        /// <summary>
        /// Performs removal of labour resources based on a request.
        /// </summary>
        /// <param name="request">Resource request details.</param>
        /// <param name="removeFromResource">
        /// A value specifying whether labour resources are only calculated or removed.
        /// </param>
        /// <param name="callingModel">Model calling this method.</param>
        /// <param name="resourceHolder">Location of resource holder.</param>
        /// <param name="allowPartialAction">
        /// A value specifying whether the activity supports partial action on resource shortfall.
        /// </param>
        /// <param name="structure">Structure instance.</param>
        /// <returns>The amount of labour (days) provided.</returns>
        public static double TakeLabour(ResourceRequest request, bool removeFromResource, CLEMModel callingModel, ResourcesHolder resourceHolder, bool allowPartialAction, IStructure structure)
        {
            if (request.Required == 0) return 0;

            double amountProvided = 0;
            double amountNeeded = request.Required;
            LabourGroup current = request.FilterDetails.OfType<LabourGroup>().FirstOrDefault();
            int checkTakeIndex = Convert.ToInt32(removeFromResource);

            LabourRequirement lr;
            if (current != null)
            {
                if (current.Parent is LabourRequirement)
                {
                    lr = current.Parent as LabourRequirement;
                }
                else
                {
                    // coming from Transmutation request
                    lr = new LabourRequirement()
                    {
                        LimitStyle = LabourLimitType.AsTotalDaysAllowed,
                        ApplyToAll = false,
                        MaximumPerGroup = 10000,
                        MaximumPerPerson = 1000,
                        MinimumPerPerson = 0
                    };
                }
            }
            else
            {
                lr = structure.FindChildren<LabourRequirement>(relativeTo: callingModel).FirstOrDefault();
            }

            // only update limits for request on initial check of resources
            if (!removeFromResource)
            {
                lr.CalculateLimits(amountNeeded);
            }

            amountNeeded = Math.Min(amountNeeded, lr.MaximumDaysPerGroup);
            request.Required = amountNeeded;
            // may need to reduce request here or shortfalls will be triggered

            // no filter group provided so assume any labour
            current ??= new LabourGroup();

            request.ResourceTypeName = "Labour";
            ResourceRequest removeRequest = new()
            {
                ActivityID = request.ActivityID,
                ActivityModel = request.ActivityModel,
                AdditionalDetails = request.AdditionalDetails,
                AllowTransmutation = request.AllowTransmutation,
                Available = request.Available,
                FilterDetails = request.FilterDetails,
                Provided = request.Provided,
                Category = request.Category,
                RelatesToResource = request.RelatesToResource,
                Required = request.Required,
                Resource = request.Resource,
                ResourceType = request.ResourceType,
                ResourceTypeName = (request.Resource is null ? "" : (request.Resource as CLEMModel).NameWithParent)
            };

            // start with top most LabourFilterGroup
            while (current != null && amountProvided < amountNeeded)
            {
                request.ShortfallStatus = "Labour issues";
                IEnumerable<LabourType> items = resourceHolder.FindResource<Labour>().Items.Where(a => ((a.LastActivityRequestID[checkTakeIndex] != callingModel.UniqueID)?0: a.LastActivityLabour[checkTakeIndex]) < lr.MaximumDaysPerPerson);
                items = current.Filter(items);

                if(!items.Any())
                {
                    request.ShortfallStatus = "No suitable labour available";
                }

                if (lr.MaximumDaysPerPerson <= request.Required)
                {
                    request.ShortfallStatus = "Labour rules limited";
                }

                // search for people who can do whole task first
                while (amountProvided < amountNeeded && items.Where(a => a.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource) >= request.Required).Any())
                {
                    // get labour least available but with the amount needed
                    LabourType lt = items.Where(a => a.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource) >= request.Required).OrderBy(a => a.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource)).FirstOrDefault();

                    double amount = Math.Min(amountNeeded - amountProvided, lt.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource));

                    // limit to max allowed per person
                    amount = Math.Min(amount, lr.MaximumDaysPerPerson);

                    // limit to min per person to do activity
                    if (amount < lr.MinimumPerPerson)
                    {
                        request.ShortfallStatus = "Minimum individual labour restricted";
                        return amountProvided;
                    }

                    amountProvided += amount;
                    removeRequest.Required = amount;

                    if (lt.LastActivityRequestID[checkTakeIndex] != callingModel.UniqueID)
                    {
                        lt.LastActivityLabour[checkTakeIndex] = 0;
                    }
                    lt.LastActivityRequestID[checkTakeIndex] = callingModel.UniqueID;
                    lt.LastActivityLabour[checkTakeIndex] += amount;

                    if (removeFromResource)
                    {
                        lt.RemoveFromResource(removeRequest);
                        request.Provided += removeRequest.Provided;
                        request.Value += request.Provided * lt.PayRate();
                    }
                }

                // if still needed and allow partial resource use.
                if (allowPartialAction)
                {
                    if (amountProvided < amountNeeded)
                    {
                        // then search for those that meet criteria and can do part of task
                        foreach (LabourType item in items.Where(a => a.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource) > 0).OrderByDescending(a => a.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource)))
                        {
                            if (amountProvided >= amountNeeded)
                            {
                                break;
                            }

                            double amount = Math.Min(amountNeeded - amountProvided, item.LabourCurrentlyAvailableForActivity(callingModel.UniqueID, lr.MaximumDaysPerPerson, removeFromResource));

                            // limit to max allowed per person
                            amount = Math.Min(amount, lr.MaximumDaysPerPerson);

                            // limit to min per person to do activity
                            if (amount >= lr.MinimumDaysPerPerson)
                            {
                                amountProvided += amount;
                                removeRequest.Required = amount;

                                if (item.LastActivityRequestID[checkTakeIndex] != callingModel.UniqueID)
                                {
                                    item.LastActivityLabour[checkTakeIndex] = 0;
                                }
                                item.LastActivityRequestID[checkTakeIndex] = callingModel.UniqueID;
                                item.LastActivityLabour[checkTakeIndex] += amount;

                                if (removeFromResource)
                                {
                                    item.RemoveFromResource(removeRequest);
                                    request.Provided += removeRequest.Provided;
                                    request.Value += request.Provided * item.PayRate();
                                }
                            }
                        }
                    }
                }
                current = structure.FindChildren<LabourGroup>(relativeTo: current).FirstOrDefault();
            }
            return amountProvided;
        }

        /// <summary>Performs removal of non-labour resource based on a request.</summary>
        /// <param name="request">Resource request details.</param>
        /// <param name="removeFromResource">
        /// A value specifying whether non-labour resources are only calculated or removed.
        /// </param>
        /// <returns>The amount of resource provided.</returns>
        private double TakeNonLabour(ResourceRequest request, bool removeFromResource)
        {
            // get available resource
            // If it hasn't been assigned try and find it now.
            request.Resource ??= Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(request, OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);

            if (request.Resource != null)
            {
                request.Available = Math.Min(request.Resource.AmountAvailable, request.Required);
            }

            if (removeFromResource && request.Resource != null)
            {
                request.Resource.RemoveFromResource(request);
            }

            return request.Available;
        }

        /// <summary>
        /// Raises an Activity Performed event.
        /// </summary>
        /// <param name="level">Provides the level value.</param>
        /// <param name="fromSetup">Provides the fromSetup value.</param>
        public void TriggerOnActivityPerformed(int level = 0, bool fromSetup = false)
        {
            string spaces = new(' ', level * 2);

            int type = 0;
            if (GetType().Name.Contains("ActivityTimer"))
            {
                type = 2;
            }
            if (GetType().Name.Contains("Folder"))
            {
                type = 1;
            }

            if (fromSetup | (Status != ActivityStatus.NoTask))
            {
                ActivitiesHolder?.ReportActivityPerformed(new ActivityPerformedEventArgs
                {
                    Name = spaces + Name,
                    Status = Status,
                    StatusMessage = StatusMessage,
                    Id = UniqueID.ToString(),
                    ModelType = type
                });
            }
        }

        /// <summary>
        /// Provides trigger an Activity Performed event with defined status.
        /// </summary>
        /// <param name="status">The status of the activity to be reported.</param>
        public void TriggerOnActivityPerformed(ActivityStatus status)
        {
            Status = status;
            TriggerOnActivityPerformed();
        }
    }
}


