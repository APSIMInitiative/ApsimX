using Models.Core;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Newtonsoft.Json;
using Models.Core.Attributes;
using System.IO;
using Models.CLEM.Interfaces;
using APSIM.Numerics;

namespace Models.CLEM.Activities
{
    /// <summary>Represents performs controlled burning of pastures.</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Apply controlled burning to a specified graze food store (i.e. native pasture paddock)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Pasture/BurnPasture.htm")]
    public class PastureActivityBurn: CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <summary>Cached value used for pasture.</summary>
        private GrazeFoodStoreType pasture;
        
        /// <summary>Cached value used for methane store.</summary>
        private GreenhouseGasesType methaneStore;
        
        /// <summary>Cached value used for n2o store.</summary>
        private GreenhouseGasesType n2oStore;
        
        /// <summary>Current area to do value.</summary>
        private double areaToDo;
        
        /// <summary>Current pasture to do value.</summary>
        private double pastureToDo;
        
        /// <summary>Current area to skip value.</summary>
        private double areaToSkip;

        /// <summary>
        /// Gets or sets the minimum proportion green biomass to allow for fire to carry.
        /// </summary>
        [Description("Minimum proportion green for fire to carry")]
        [Required(AllowEmptyStrings = false), Proportion]
        public double MinimumProportionGreen { get; set; } = 0.5;

        /// <summary>
        /// Gets or sets the name of paddock (<c>GrazeFoodStoreType</c>) to burn.
        /// </summary>
        [Description("Name of graze food store/paddock to burn")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { typeof(GrazeFoodStore) } })]
        [Required(AllowEmptyStrings = false)]
        public string PaddockName { get; set; }

        /// <summary>
        /// Gets or sets the name of Methane store (<c>GreenhouseGasesType</c>) for emissions.
        /// </summary>
        [Description("Greenhouse gas store for methane emissions")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Use store named Methane if present", typeof(GreenhouseGases) } })]
        public string MethaneStoreName { get; set; } = "Use store named Methane if present";

        /// <summary>
        /// Gets or sets the name of Nitrous oxide store (<c>GreenhouseGasesType</c>) for emissions.
        /// </summary>
        [Description("Greenhouse gas store for nitrous oxide emissions")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Use store named N2O if present", typeof(GreenhouseGases) } })]
        public string NitrousOxideStoreName { get; set; } = "Use store named N2O if present";

        /// <summary>
        /// Gets or sets the biomass burning efficiency.
        /// </summary>
        [Description("Biomass burning efficiency")]
        [Required, GreaterThanValue(0)]
        public double BurningEfficiency { get; set; } = 0.76;

        /// <summary>
        /// Gets or sets the carbon of fuel (g/g DM * 100) as a percentage.
        /// </summary>
        [Description("Carbon content of fuel")]
        [Required, GreaterThanValue(0), Percentage]
        [Units("%")]
        public double CarbonPercent { get; set; } = 46.0;

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            // get pasture
            pasture = Resources.FindResourceType<GrazeFoodStore, GrazeFoodStoreType>(this, PaddockName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);

            if (MethaneStoreName is null || MethaneStoreName == "Use store named Methane if present")
            {
                methaneStore = Resources.FindResourceType<GreenhouseGases, GreenhouseGasesType>(this, "Methane", OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);
            }
            else
            {
                methaneStore = Resources.FindResourceType<GreenhouseGases, GreenhouseGasesType>(this, MethaneStoreName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
            }

            if (NitrousOxideStoreName is null || NitrousOxideStoreName == "Use store named N2O if present")
            {
                n2oStore = Resources.FindResourceType<GreenhouseGases, GreenhouseGasesType>(this, "N2O", OnMissingResourceActionTypes.Ignore, OnMissingResourceActionTypes.Ignore);
            }
            else
            {
                n2oStore = Resources.FindResourceType<GreenhouseGases, GreenhouseGasesType>(this, NitrousOxideStoreName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
            }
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
                                            "per ha to burn",
                                        ]
                                        ),
                _ => new LabelsForCompanionModels(),
            };
        }

        /// <inheritdoc/>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            areaToSkip = 0;
            areaToDo = pasture.Manager.Area;
            // proportion green
            double greenPasture = pasture.Pools.Where(a => a.AgeInMonths < 2).Sum(a => a.AmountAvailable);
            pastureToDo = pasture.AmountAvailable;
            if (MathUtilities.IsPositive(pastureToDo))
            {
                if (MathUtilities.IsGreaterThan(greenPasture / pastureToDo, MinimumProportionGreen))
                {
                    areaToSkip = areaToDo;
                    Status = ActivityStatus.Warning;
                    AddStatusMessage("Too green to burn");
                }
            }

            // provide updated measure for companion models
            foreach (var valueToSupply in valuesForCompanionModels)
            {
                valuesForCompanionModels[valueToSupply.Key] = valueToSupply.Key.unit switch
                {
                    "fixed" => 1,
                    "per ha to burn" => areaToDo - areaToSkip,
                    _ => throw new NotImplementedException(UnknownUnitsErrorText(this, valueToSupply.Key)),
                };
            }
            return null;
        }

        /// <inheritdoc/>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if(MathUtilities.IsPositive(areaToDo - areaToSkip))
            {
                // remove biomass
                pasture.RemoveFromResource(new ResourceRequest()
                {
                    ActivityModel = this,
                    Required = pastureToDo,
                    AllowTransmutation = false,
                    Category = TransactionCategory,
                    ResourceTypeName = PaddockName,
                    Resource = pasture,
                }
                );

                // add emissions
                double burnKg = pastureToDo * BurningEfficiency * (CarbonPercent / 100.0); // burn kg * burning efficiency * carbon content
                //TODO: change emissions for green material
                methaneStore?.AddToResource(burnKg * 1.333 * 0.0035, this, PaddockName, TransactionCategory); // * 21; // methane emissions from fire (CO2 eq)
                n2oStore?.AddToResource(burnKg * 1.571 * 0.0076 * 0.12, this, PaddockName, TransactionCategory); // * 21; // N20 emissions from fire (CO2 eq)

                // TODO: add fertilisation to pasture for given period.

            }
            SetStatusSuccessOrPartial(areaToSkip > 0);
        }
    }
}


