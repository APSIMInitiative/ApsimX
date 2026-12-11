using Models.Core;
using Models.CLEM.Limiters;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using System.IO;
using APSIM.Numerics;
using Models.CLEM.Extras;
using Models.CLEM.DataReaders;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents peform management of a crop product (crop or harvest type) associated with a <c>CropActivityManageCrop</c>.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CropActivityManageCrop))]
    [ValidParent(ParentType = typeof(CropActivityManageProduct))]
    [Description("This activity manages a crop product associated with a parent ManageCrop and obtain production values from the crop file")]
    [Version(1, 0, 1, "Beta build")]
    [Version(1, 0, 2, "Mixed cropping/multiple products implemented")]
    [Version(1, 0, 3, "Added ability to model multiple harvests from crop using Harvest Tags from input file")]
    [HelpUri(@"Content/Features/Activities/Crop/ManageCropProduct.htm")]
    public class CropActivityManageProduct: CLEMActivityBase, IValidatableObject, IHandlesActivityCompanionModels
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [JsonIgnore]
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;
        
        /// <summary>Represents the <c>simulation</c> value.</summary>
        [JsonIgnore]
        [Link]
        private readonly Simulation simulation = null;

        /// <summary>Cached value used for file crop.</summary>
        private IFileCrop fileCrop;
        
        /// <summary>Cached value used for parent management activity.</summary>
        private CropActivityManageCrop parentManagementActivity;
        
        /// <summary>Cached value used for limiter.</summary>
        private ActivityCarryLimiter limiter;
        
        /// <summary>Indicates whether rotation ready.</summary>
        private bool rotationReady = false;
        
        /// <summary>Text value used for add reason.</summary>
        private string addReason = "Harvest";
        
        /// <summary>Current amount to do value.</summary>
        private double amountToDo;
        
        /// <summary>Current amount to skip value.</summary>
        private double amountToSkip;
        
        /// <summary>Represents the <c>previous</c> value.</summary>
        private (int? previous, int? first, int? current, int? last) harvestOffset;
        
        /// <summary>Represents the <c>previous</c> value.</summary>
        private (CropDataType previous, CropDataType first, CropDataType current, CropDataType next, CropDataType last) harvests = (null, null, null, null, null);
        
        /// <summary>Current stocking rate summed value.</summary>
        private double stockingRateSummed = 0;

        /// <summary>
        /// Gets or sets the name of the <c>DataReader</c> providing the crop input file.
        /// </summary>
        [Description("Crop data reader")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of crop file required")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetNameOfModelsByType", ValuesArgs = new object[] { new Type[] { typeof(FileCrop), typeof(FileSQLiteCrop) } })]
        public string ModelNameFileCrop { get; set; }

        /// <summary>
        /// Gets or sets the name of crop to use from the crop input file.
        /// </summary>
        [Description("Name of crop in file")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Name of crop in file required")]
        public string CropName { get; set; }

        /// <summary>
        /// Gets or sets the resource store to put crop growth into.
        /// </summary>
        [Description("Store holding this crop product")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new Type[] { typeof(AnimalFoodStore), typeof(GrazeFoodStore), typeof(HumanFoodStore), typeof(ProductStore) } })]
        [Required]
        public string StoreItemName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style used to add new product to the store.
        /// </summary>
        [Description("Add new product style")]
        public AddNewCropProductStyle AddProductStyle { get; set; } = AddNewCropProductStyle.Add;

        /// <summary>
        /// Gets or sets the proportion of the crop harvest that is placed into the store.
        /// </summary>
        [Description("Harvest achieved multiplier")]
        [Required]
        public double ProportionKept { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the proportion of the crop area (of parent ManageCrop) used for this crop.
        /// </summary>
        [Description("Crop area multiplier")]
        [Required, Proportion]
        public double PlantedMultiplier { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the number of trees per hectare.
        /// </summary>
        /// <remarks>
        /// Required field. A value of 0 indicates that this is not a tree crop.
        /// </remarks>
        [Description("Number of Trees (perHa) [0 if not a tree crop]")]
        [Required]
        public double TreesPerHa { get; set; }

        /// <summary>
        /// A value indicating whether this is a tree crop.
        /// </summary>
        [JsonIgnore]
        public bool IsTreeCrop;

        /// <summary>
        /// Gets or sets the <c>IResourceType</c> linked to this crop product.
        /// </summary>
        [JsonIgnore]
        public IResourceType LinkedResourceItem { get; set; }

        /// <summary>
        /// Gets or sets a list of <c>CropDataType</c> items representing harvest data retrieved from the Data Reader.
        /// </summary>
        [JsonIgnore]
        public List<CropDataType> HarvestData { get; set; }

        /// <summary>
        /// Gets or sets the start of current crop harvest sequence.
        /// </summary>
        [JsonIgnore]
        public CropDataType StartCurrentSequenceHarvest { get; set; }

        /// <summary>
        /// Gets or sets the end of current crop harvest sequence.
        /// </summary>
        [JsonIgnore]
        public CropDataType EndCurrentSequenceHarvest { get; set; }

        /// <summary>
        /// Gets or sets the Land Units To Hectare Converter value obtained from the <c>LandType</c> used by the parent <c> CropActivityManageCrop</c>.
        /// </summary>
        [JsonIgnore]
        public double UnitsToHaConverter { get; set; }

        /// <summary>
        /// Gets or sets the amount harvested in the current time step after accounting for any limiter.
        /// </summary>
        [JsonIgnore]
        public double AmountHarvested { get; set; }

        /// <summary>
        /// Gets or sets the amount available for harvest in the current time step from the crop Data Reader.
        /// </summary>
        [JsonIgnore]
        public double AmountAvailableForHarvest { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether flagged harvest types have been provided.
        /// </summary>
        [JsonIgnore]
        public bool HarvestTagsUsed { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether currently inside a multi-harvest sequence.
        /// </summary>
        [JsonIgnore]
        public bool InsideMultiHarvestSequence { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether this crop is currently being managed in cropping system e.g. rotation.
        /// </summary>
        [JsonIgnore]
        public bool CurrentlyManaged { get; set; } = true;

        /// <summary>
        /// Initialises a new instance of the <see cref="CropActivityManageProduct"/> class.
        /// </summary>
        public CropActivityManageProduct()
        {
            AllocationStyle = ResourceAllocationStyle.Manual;
        }

        /// <inheritdoc/>
        public override LabelsForCompanionModels DefineCompanionModelLabels(string type)
        {
            return type switch
            {
                "ActivityFee" or "LabourRequirement" => new LabelsForCompanionModels(
                    identifiers: [],
                    measures: [
                        "fixed",
                        "per kg harvested",
                        "per land unit of crop",
                        "per hectare of crop",
                        "per land unit harvested",
                        "per hectare harvested",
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
            InsideMultiHarvestSequence = false;

            // activity is performed in CLEMDoCutAndCarry not CLEMGetResources
            AllocationStyle = ResourceAllocationStyle.Manual;

            fileCrop = simulation.Node.FindChildren<IModel>(recurse: true).Where(a => a.Name == ModelNameFileCrop).FirstOrDefault() as IFileCrop ?? 
                throw new ApsimXException(this, $"Unable to locate crop data reader [x={ModelNameFileCrop ?? "Unknown"}] requested by [a={NameWithParent}]");

            LinkedResourceItem = Resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, StoreItemName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
            if ((LinkedResourceItem as Model).Parent is GrazeFoodStore)
            {
                // set manager of graze food store if linked
                (LinkedResourceItem as GrazeFoodStoreType).Manager = Parent as IPastureManager;
                addReason = "Growth";
            }

            // look up tree until we find a parent to allow nested crop products for rotate vs mixed cropping/products
            parentManagementActivity = Structure.FindParent<CropActivityManageCrop>(recurse: true);

            // Retrieve harvest data from the forage file for the entire run.
            // only get entries where a harvest happened (Amtkg > 0)
            HarvestData = [.. fileCrop.GetCropDataForEntireRun(parentManagementActivity.LinkedLandItem.SoilType, CropName,
                                                               events.Clock.StartDate, events.Clock.EndDate).Where(a => a.AmtKg > 0).OrderBy(a => a.Year * 100 + a.Month)];
            if ((HarvestData == null) || (HarvestData.Count == 0))
            {
                Summary.WriteMessage(this, $"Unable to locate any harvest data in [x={fileCrop.Name}] using [x={fileCrop.FileName}] for land id [{parentManagementActivity.LinkedLandItem.SoilType}] and crop name [{CropName}] between the dates [{events.Clock.StartDate:d}] and [{events.Clock.EndDate:d}]", MessageType.Warning);
            }

            IsTreeCrop = TreesPerHa != 0;  //using this boolean just makes things more readable.

            UnitsToHaConverter = (parentManagementActivity.LinkedLandItem.Parent as Land).UnitsOfAreaToHaConversion;

            // locate a cut and carry limiter associated with this event.
            limiter = ActivityCarryLimiter.Locate(this, Structure);

            // check if harvest type tags have been provided
            HarvestTagsUsed = HarvestData.Any(a => a.HarvestType != "");
        }

        /// <summary>An event handler responding to <c>FinalInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("FinalInitialise")]
        private void OnFinalInitialiseForProduct(object sender, EventArgs e)
        {
            // parent crop doesn't know pasture area until FinalInitialise activity
            // We must initialise biomass after the crop/pasture area is known
            if (LinkedResourceItem is GrazeFoodStoreType && Structure.FindChildren<CropActivityManageProduct>(relativeTo: Parent as CropActivityManageCrop)
                                                                     .Where(a => a.StoreItemName == this.StoreItemName)
                                                                     .FirstOrDefault() == this)
            {
                double firstMonthsGrowth = 0;
                CropDataType cropData = HarvestData.Where(a => a.Year == events.Clock.StartDate.Year && a.Month == events.Clock.StartDate.Month).FirstOrDefault();
                if (cropData != null)
                {
                    firstMonthsGrowth = cropData.AmtKg;
                }
                (LinkedResourceItem as GrazeFoodStoreType).SetupStartingPasturePools((Parent as CropActivityManageCrop).Area * UnitsToHaConverter, firstMonthsGrowth);
                addReason = "Growth";
            }
        }

        /// <summary>
        /// Gets the offset from previous, current and last harvests.
        /// </summary>
        /// <remarks>
        /// Returns a tuple of integers representing the offset in months from the previous, first, current and last
        /// harvests.
        /// </remarks>
        [JsonIgnore]
        public (int? previous, int? first, int? current, int? last) HarvestOffset { get { return harvestOffset; } }

        /// <summary>
        /// Gets or sets the various harvests in sequence in which to make decisions.
        /// </summary>
        [JsonIgnore]
        public (CropDataType previous, CropDataType first, CropDataType current, CropDataType last) Harvests { get; set; }
        // ToDo: check that this property is needed. It might have been added for reporting.

        /// <summary>An event handler responding to <c>CLEMEndOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMEndOfTimeStep")]
        private void OnCLEMEndOfTimeStepDoRotations(object sender, EventArgs e)
        {
            // rotate harvest if needed
            if (rotationReady)
            {
                parentManagementActivity.RotateCrop();
            }
        }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
        {
            // set currently managed based on the parent. Nested (mixed) crops will happily occir with their parent, even if the parent is in rotation.
            if (Parent is CropActivityManageProduct cropProductParent)
            {
                CurrentlyManaged = cropProductParent.CurrentlyManaged;
            }

            harvests.current = null;
            rotationReady = false;
            harvestOffset = (null, null, null, null);
            if (harvests.first == null)
            {
                harvests.first = HarvestData.FirstOrDefault();
                harvests.next = harvests.first;
            }

            int clockYrMth = CalculateYearMonth(events.Clock.Today);
            if (harvests.previous != null)
            {
                harvestOffset.previous = clockYrMth - CalculateYearMonth(harvests.previous.HarvestDate) as int?;
            }

            if (harvests.first != null)
            {
                harvestOffset.first = clockYrMth - CalculateYearMonth(harvests.first.HarvestDate) as int?;
            }

            if (harvests.next != null)
            {
                harvestOffset.current = clockYrMth - CalculateYearMonth(harvests.next.HarvestDate) as int?;
            }

            if (harvests.last != null)
            {
                harvestOffset.last = clockYrMth - CalculateYearMonth(harvests.last.HarvestDate) as int?;
            }

            // change setting at time of harvest
            if (harvestOffset.current == 0)
            {
                if (HarvestTagsUsed)
                {
                    if ((harvests.next?.HarvestType??"") == "last")
                    {
                        InsideMultiHarvestSequence = false;
                        harvests.previous = harvests.next;
                        harvests.current = harvests.previous??harvests.first;
                        harvests.next = HarvestData.Skip(1).FirstOrDefault();
                        harvests.first = harvests.next;
                        harvests.last = null;
                        rotationReady = true;
                    }
                    else if ((harvests.next?.HarvestType ?? "") == "first")
                    {
                        harvests.current = harvests.first;
                        InsideMultiHarvestSequence = true;
                        harvests.previous = null;
                        harvests.last = HarvestData.Where(a => a.HarvestType == "last").FirstOrDefault();
                        if (harvests.last != null)
                        {
                            if (harvests.last.HarvestDate > HarvestData.Skip(1).FirstOrDefault().HarvestDate)
                            {
                                harvests.next = HarvestData.Skip(1).FirstOrDefault();
                            }
                            else
                            {
                                harvests.next = harvests.last;
                            }
                        }
                        else
                        {
                            harvests.next = HarvestData.Skip(1).FirstOrDefault();
                        }
                    }
                    else
                    {
                        // if the "last" tag has not been found keep checking as new data may have been loaded otherwise this crop will run until end of simulation.
                        harvests.last ??= HarvestData.Where(a => a.HarvestType == "last").FirstOrDefault();
                        harvests.current = harvests.next;
                        harvests.next = HarvestData.Skip(1).FirstOrDefault();
                    }
                }
                else
                {
                    if(CurrentlyManaged)
                    {
                        rotationReady = true;
                        harvests.current = harvests.next;
                    }
                    harvests.previous = harvests.next;
                    harvests.next = HarvestData.Skip(1).FirstOrDefault();
                    harvests.first = harvests.next;
                    harvests.last = null;
                }

                // remove the record
                HarvestData.RemoveAt(0);
            }
            return;
        }

        /// <summary>
        /// Determines the year month integer for a specified date.
        /// </summary>
        /// <param name="date">Date to process.</param>
        /// <returns>Number of months from year 0.</returns>
        public static int CalculateYearMonth(DateTime date)
        {
            return date.Year * 12 + date.Month;
        }

        /// <summary>An event handler responding to <c>CLEMUpdatePasture</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMUpdatePasture")]
        private void OnCLEMUpdatePasture(object sender, EventArgs e)
        {
            if (parentManagementActivity.ActivityEnabled && LinkedResourceItem.GetType() == typeof(GrazeFoodStoreType) && TimingOK)
            {
                Status = ActivityStatus.NotNeeded;
                ManageActivityResourcesAndTasks();
            }
        }

        /// <summary>An event handler responding to <c>CLEMDoCutAndCarry</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMDoCutAndCarry")]
        private void OnCLEMDoCutAndCarry(object sender, EventArgs e)
        {
            // get resources needed such as labour before DoActivity
            // when not going to a GrazeFoodStore that uses CLEMUpdatePasture
            if (parentManagementActivity.ActivityEnabled && LinkedResourceItem.GetType() != typeof(GrazeFoodStoreType))
            {
                ManageActivityResourcesAndTasks();
            }
        }

        /// <summary>An event handler responding to <c>CLEMCalculateEcologicalState</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        /// <remarks>
        /// Used for managing pasture in <c>GrazeFoodStoreTypes</c> using crop input data.
        /// </remarks>
        [EventSubscribe("CLEMCalculateEcologicalState")]
        private void OnCLEMCalculateEcologicalState(object sender, EventArgs e)
        {
            // This event happens after growth and pasture consumption and animal death
            // But before any management, buying and selling of animals.

            if (LinkedResourceItem is GrazeFoodStoreType)
            {
                double area = (Parent as CropActivityManageCrop).Area * UnitsToHaConverter * 0.01;

                // add this months stocking rate to running total
                stockingRateSummed += PastureActivityManage.CalculateStockingRateRightNow(Resources.FindResourceGroup<RuminantHerd>(), StoreItemName, area);

                if (events.IsEcologicalIndicatorsCalculationDue())
                {
                    PastureActivityManage.CalculateEcologicalIndicators(LinkedResourceItem as GrazeFoodStoreType, null, null, stockingRateSummed, events.EcologicalIndicatorsCalculationInterval, events.Clock.StartDate, events.EcologicalIndicatorsNextDueDate);
                    stockingRateSummed = 0;
                }
            }
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            AmountHarvested = 0;
            AmountAvailableForHarvest = 0;
            amountToDo = 0;
            amountToSkip = 0;
            if (CurrentlyManaged && TimingOK)
            {
                //if this month is a harvest month for this crop
                if (harvests.current != null)
                {
                    if (IsTreeCrop)
                    {
                        amountToDo = harvests.current.AmtKg * TreesPerHa * parentManagementActivity.Area * UnitsToHaConverter * ProportionKept;
                    }
                    else
                    {
                        amountToDo = harvests.current.AmtKg * parentManagementActivity.Area * UnitsToHaConverter * ProportionKept;
                    }

                    if (limiter != null)
                    {
                        double canBeCarried = limiter.GetAmountAvailable(events.Clock.Today.Month);
                        amountToDo = Math.Max(amountToDo, canBeCarried);
                    }
                }
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                switch (valueToSupply.Key.unit)
                {
                    case "fixed":
                        valuesForCompanionModels[valueToSupply.Key] = 1;
                        break;
                    case "per kg harvested":
                        valuesForCompanionModels[valueToSupply.Key] = amountToDo;
                        break;
                    case "per land unit of crop":
                        valuesForCompanionModels[valueToSupply.Key] = parentManagementActivity.Area;
                        break;
                    case "per hectare of crop":
                        valuesForCompanionModels[valueToSupply.Key] = parentManagementActivity.Area * UnitsToHaConverter;
                        break;
                    case "per land unit harvested":
                        if (amountToDo > 0)
                            valuesForCompanionModels[valueToSupply.Key] = parentManagementActivity.Area;
                        else
                            valuesForCompanionModels[valueToSupply.Key] = 0;
                        break;
                    case "per hectare harvested":
                        if (amountToDo > 0)
                        {
                            valuesForCompanionModels[valueToSupply.Key] = parentManagementActivity.Area * UnitsToHaConverter;
                        }
                        else
                        {
                            valuesForCompanionModels[valueToSupply.Key] = 0;
                        }

                        break;
                    default:
                        throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key));
                }
            }
            return null;
        }

        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            IEnumerable<ResourceRequest> shortfalls = MinimumShortfallProportion();
            if (shortfalls.Any())
            {
                // find shortfall by identifiers as these may have different influence on outcome
                var tagsShort = shortfalls.Where(a => a.CompanionModelDetails.identifier == "").FirstOrDefault();
                if (tagsShort != null)
                {
                    amountToSkip = Convert.ToInt32(amountToDo * (1 - tagsShort.Available / tagsShort.Required));
                }

                Status = ActivityStatus.Partial;
            }

            AmountHarvested = amountToDo - amountToSkip;

            // reduce amount by limiter if present.
            if (limiter != null)
            {
                double canBeCarried = limiter.GetAmountAvailable(events.Clock.Today.Month);
                AmountHarvested = Math.Max(AmountHarvested, canBeCarried);

                if (MathUtilities.IsLessThan(canBeCarried, AmountHarvested))
                {
                    Status = ActivityStatus.Partial;
                }

                limiter.AddWeightCarried(AmountHarvested);
            }
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            Status = ActivityStatus.NoTask;
            if (CurrentlyManaged)
            {
                if (TimingOK)
                {
                    Status = ActivityStatus.NotNeeded;
                    if (MathUtilities.IsPositive(AmountHarvested))
                    {
                        if (AddProductStyle == AddNewCropProductStyle.Replace)
                        {
                            // remove current store ready to be replaced by new product
                            LinkedResourceItem.RemoveFromResource(new ResourceRequest()
                            {
                                ActivityModel = this,
                                AdditionalDetails = this,
                                Category = "StoreCleared",
                                Required = LinkedResourceItem.AmountTotal,
                                AllowTransmutation = false
                            });
                        }
                        AmountAvailableForHarvest = AmountHarvested;

                        double percentN = 0;
                        // if no nitrogen provided from file
                        if (double.IsNaN(harvests.current.Npct))
                        {
                            if (LinkedResourceItem is GrazeFoodStoreType)
                            {
                                // grazed pasture with no N read assumes the green biomass N content
                                percentN = (LinkedResourceItem as GrazeFoodStoreType).GreenNitrogenPercent;
                            }
                        }
                        else
                        {
                            percentN = harvests.current.Npct;
                        }

                        if (MathUtilities.FloatsAreEqual(percentN, 0.0))
                        {
                            //Add without adding any new nitrogen.
                            //The nitrogen value for this feed item in the store remains the same.
                            LinkedResourceItem.AddToResource(AmountHarvested, this, "", addReason);
                        }
                        else
                        {
                            FoodResourcePacket packet = new(AmountHarvested)
                            {
                                NitrogenPercent = percentN
                            };


                            if (LinkedResourceItem is GrazeFoodStoreType grazeFoodStore)
                            {
                                if (MathUtilities.FloatsAreEqual(harvests.current.DMDpct, 0.0))
                                {
                                    packet.DryMatterDigestibility = (LinkedResourceItem as GrazeFoodStoreType).EstimateDMD(packet.NitrogenPercent);
                                }
                                else
                                {
                                    packet.DryMatterDigestibility = harvests.current.DMDpct;
                                }
                                packet.GutFill = grazeFoodStore.CalculateGutFill(packet.DryMatterDigestibility);
                            }

                            LinkedResourceItem.AddToResource(packet, this, null, addReason);
                        }
                        SetStatusSuccessOrPartial(MathUtilities.IsPositive(amountToSkip));
                    }
                }
            }
        }

        #region validation
        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Parent.GetType() != typeof(CropActivityManageCrop) && Parent.GetType() != typeof(CropActivityManageProduct))
            {
                yield return new ValidationResult("A crop activity manage product must be placed immediately below a CropActivityManageCrop model component", ["Parent model"]);
            }

            // check that parent or grandparent is a CropActivityManageCrop to ensure correct nesting
            if (!((Parent.GetType() == typeof(CropActivityManageCrop) || (Parent.GetType() == typeof(CropActivityManageProduct) && Parent.Parent.GetType() == typeof(CropActivityManageCrop)))))
            {
                yield return new ValidationResult("A crop activity manage product must be placed immediately below a CropActivityManageCrop model component (see rotational cropping) or below the CropActivityManageProduct immediately below the CropActivityManageCrop (see mixed cropping)", ["Invalid nesting"]);
            }

            // ensure we don't try and change the crop area planeted when using unallocated land
            if (PlantedMultiplier != 1)
            {
                var parentManageCrop = Structure.FindParent<CropActivityManageCrop>(recurse: true);
                if (parentManageCrop != null && parentManageCrop.UseAreaAvailable)
                {
                    yield return new ValidationResult($"You cannot alter the crop area planted for product [a={Name}] when the crop [a={parentManageCrop.NameWithParent}] is set to use all available land", ["Invalid crop area"]);
                }
                if(Parent is CropActivityManageProduct)
                {
                    yield return new ValidationResult($"You cannot alter the crop area planted for the mixed crop product (nested) [a={Name}] of the crop [a={parentManageCrop.NameWithParent}]", ["Invalid crop area"]);
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// Represents style for adding new product from input files.
    /// </summary>
    public enum AddNewCropProductStyle
    {
        /// <summary>
        /// Add to the current store.
        /// </summary>
        Add,
        /// <summary>
        /// Replace current store with new value.
        /// </summary>
        Replace
    }
}


