using Models.CLEM.Extras;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>Provides the production of ruminant enteric methane using the Charmley equation.</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantActivityGrowPF))]
    [Description("Produces enteric methane emissions based on Charmley et al equations")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantEntericCH4Charmley.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersMethaneCharmley)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantActivityEntericCH4Charmley: CLEMRuminantActivityBase
    {
        /// <summary>Represents the <c>events</c> value.</summary>
        [Link(IsOptional = true)]
        private readonly CLEMEvents events = null;

        /// <summary>Cached value used for methane emissions.</summary>
        private GreenhouseGasesType methaneEmissions;

        /// <summary>
        /// Gets or sets a value specifying the transaction grouping style.
        /// </summary>
        [Description("Herd emissions grouping style")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Herd emissions grouping style required")]
        [System.ComponentModel.DefaultValue(RuminantEmissionsGroupingStyle.Combined)]
        public RuminantEmissionsGroupingStyle GroupingStyle { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            // find first GreenhouseGasType flagged to auto collect methane. 
            methaneEmissions = Structure.FindAll<GreenhouseGasesType>().Where(a => a.AutoCollectType == GreenhouseGasTypes.CH4).FirstOrDefault();
            if(methaneEmissions is not null)
                InitialiseHerd(false, true);
        }

        /// <summary>An event handler responding to <c>CLEMAnimalWeightGain</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMAnimalWeightGain")]
        private void OnCLEMAnimalWeightGain(object sender, EventArgs e)
        {
            // As this model is a child of RuminantActivityGrowPF and will be performed after CLEMAnimalWeightGain in growth.
            if (methaneEmissions is null)
                return;
            Status = ActivityStatus.NotNeeded;

            var herd = CurrentHerd(true);
            foreach (var ruminant in herd)
            {
                // Charmley et al 2016 can be substituted by MethaneProductionIntercept = 0 and MethaneProductionCoefficient = 20.7
                ruminant.Output.Methane = ruminant.Parameters.EntericMethaneCharmley.MethaneProductionCoefficient * ruminant.Intake.SolidsDaily.ActualForTimeStep(events.Interval);
            }

            // determine grouping style to report emissions
            IEnumerable <Tuple<string, double>> aa = null;
            switch (GroupingStyle)
            {
                case RuminantEmissionsGroupingStyle.ByIndividual:
                    aa = herd.GroupBy(a => a.ID).Select(t => new Tuple<string, double> ($"Rum_{t.Key}", t.Sum(u => u.Output.Methane) ));
                    break;
                case RuminantEmissionsGroupingStyle.ByClass:
                    aa = herd.GroupBy(a => a.Class).Select(t => new Tuple<string, double>(t.Key, t.Sum(u => u.Output.Methane)));
                    break;
                case RuminantEmissionsGroupingStyle.BySexAndClass:
                    aa = herd.GroupBy(a => a.SexAndClass).Select(t => new Tuple<string, double>(t.Key, t.Sum(u => u.Output.Methane)));
                    break;
                case RuminantEmissionsGroupingStyle.ByHerd:
                    aa = herd.GroupBy(a => a.HerdName).Select(t => new Tuple<string, double>(t.Key, t.Sum(u => u.Output.Methane)));
                    break;
                case RuminantEmissionsGroupingStyle.ByBreed:
                    aa = herd.GroupBy(a => a.Breed).Select(t => new Tuple<string, double>(t.Key, t.Sum(u => u.Output.Methane)));
                    break;
                case RuminantEmissionsGroupingStyle.Combined:
                    aa = herd.GroupBy(a => "All").Select(t => new Tuple<string, double>(t.Key, t.Sum(u => u.Output.Methane)));
                    break;
            }

            foreach (Tuple<string, double> a in aa)
            {
                // g -> total kg. per timestep calculated for each individual in CalculateEnergy()  
                methaneEmissions?.AddToResource(a.Item2 / 1000, this, a.Item1, TransactionCategory);
            }
        }
    }
}


