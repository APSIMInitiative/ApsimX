using System;
using System.Text.Json.Serialization;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the ruminant energy relations.
    /// </summary>
    /// <remarks>
    /// Initialises a new instance of the <see cref="RuminantInfoEnergy"/> class with the specified parameters.
    /// </remarks>
    /// <param name="ruminant">Reference to the ruminant.</param>
    [Serializable]
    public class RuminantInfoEnergy(Ruminant ruminant)
    {
        /// <summary>The parent ruminant of this info component.</summary>
        private readonly Ruminant ruminant = ruminant;

        /// <summary>
        /// Gets or sets the potential and actual MJ milk intake of the individual.
        /// </summary>
        [JsonIgnore]
        public ExpectedActualContainer MilkDaily { get; set; } = new ExpectedActualContainer();

        /// <summary>
        /// Gets the energy obtained from intake (MJ/day).
        /// </summary>
        public double FromIntake { get { return ruminant.Intake.ME; } }

        /// <summary>
        /// Gets or sets the energy used for basal metabolism (MJ/day).
        /// </summary>
        public double ForBasalMetabolism { get; set; }

        /// <summary>
        /// Gets or sets the energy used for HP Viscera (MJ/day).
        /// </summary>
        public double ForHPViscera { get; set; }

        /// <summary>
        /// Gets or sets the energy used to move while grazing/mustering etc (MJ/day).
        /// </summary>
        public double ToMove { get; set; }

        /// <summary>
        /// Gets or sets the energy used to graze while grazing (MJ/day).
        /// </summary>
        public double ToGraze { get; set; }

        /// <summary>
        /// Gets the total energy used for grazing (ToMove + ToGraze) .
        /// </summary>
        public double ForGrazing { get { return ToMove + ToGraze; } }

        /// <summary>
        /// Gets the energy used for maintenance (MJ/day).
        /// </summary>
        public double ForMaintenance { get { return ForBasalMetabolism + ForHPViscera + ForGrazing; } }

        /// <summary>
        /// Gets or sets the energetic cost of depositing protein and fat. Heat for product formation (MJ/day).
        /// </summary>
        public double ForProductFormation { get; set; } = 0.0;

        /// <summary>
        /// Gets or sets the averaged time step energetic cost of depositing protein and fat. Heat for product formation (MJ/day).
        /// </summary>
        public double ForProductFormationAverage { get; set; } = 0.0;

        /// <summary>
        /// Calculates the running average ME for today and last time step.
        /// </summary>
        public void UpdateProductFormationAverage()
        {
            if (ForProductFormationAverage == 0)
                ForProductFormationAverage = ForProductFormation;
            else
                ForProductFormationAverage = (ForProductFormationAverage + ForProductFormation) / 2.0;
        }

        /// <summary>
        /// Gets the total energetic cost of heat production (MJ/day).
        /// </summary>
        public double ForHeatProduction { get { return ForBasalMetabolism + ForHPViscera + ForProductFormationAverage;} }

        /// <summary>
        /// Gets the energy available after maintenance (MJ/day).
        /// </summary>
        public double AfterMaintenance { get { return FromIntake - ForMaintenance - ForProductFormationAverage; } }

        /// <summary>
        /// Gets or sets the energy used for fetal development (MJ/day).
        /// </summary>
        public double ForFetus { get; set; }

        /// <summary>
        /// Gets the energy available after accounting for pregnancy (MJ/day).
        /// </summary>
        public double AfterPregnancy { get { return AfterMaintenance - ForFetus; } }

        /// <summary>
        /// Gets or sets the energy used for milk production (MJ/day) (E in in milk + cost of making milk).
        /// </summary>
        public double ForLactation { get; set; }

        /// <summary>
        /// Gets or sets the energy used for protein mobilisation (MJ/day).
        /// </summary>
        public double ForProteinMobilisation { get; set; }

        /// <summary>
        /// Gets the energy available after lactation demands (MJ/day).
        /// </summary>
        public double AfterLactation { get { return AfterPregnancy - ForLactation - ForProteinMobilisation; } }

        /// <summary>
        /// Gets or sets the energy used for wool production (MJ/day).
        /// </summary>
        public double ForWool { get; set; }

        /// <summary>
        /// Gets the energy stored in clean wool.
        /// </summary>
        public double StoredInWool { get { return ruminant.Weight.WoolClean.Amount * 24.0; } }

        /// <summary>
        /// Gets the energy available after wool demands.
        /// </summary>
        public double AfterWool { get { return AfterLactation - ForWool; } }

        /// <summary>
        /// Gets the energy available for growth (MJ/day).
        /// </summary>
        public double Net { get { return AfterWool; } }

        /// <summary>
        /// Gets the energy available for growth (MJ/day).
        /// </summary>
        public double AvailableForGain { get { return AfterWool; } }

        /// <summary>
        /// Gets or sets the energy for gain after accounting for efficiency.
        /// </summary>
        public double ForGain { get; set; }

        /// <summary>
        /// Gets or sets the energy for gain up to the normalised for age.
        /// </summary>
        public double ForDesiredGain { get; set; }

        /// <summary>
        /// Gets or sets the protein (non-viscera protein in Oddy) tracking item for energy.
        /// </summary>
        public RuminantTrackingItemBodyStore Protein { get; set; }

        /// <summary>
        /// Gets or sets the visceral protein (empty gut, liver, kidneys, heart, and lungs) tracking item for energy used in Oddy.
        /// </summary>
        public RuminantTrackingItemBodyStore ProteinViscera { get; set; }

        /// <summary>
        /// Gets or sets the fat tracking item for energy.
        /// </summary>
        public RuminantTrackingItemBodyStore Fat { get; set; }

        /// <summary>
        /// Gets the sum total protein energy accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinTotal { get { return (Protein?.Amount ?? 0) + (ProteinViscera?.Amount ?? 0); } }

        /// <summary>
        /// Gets the sum change in dry protein energy accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinChange { get { return (Protein?.Change ?? 0) + (ProteinViscera?.Change ?? 0); } }

        /// <summary>
        /// Gets the total fat energy accounting for missing Fat tracking item.
        /// </summary>
        public double FatTotal { get { return (Fat?.Amount ?? 0); } }

        /// <summary>
        /// Gets the change in fat energy accounting for missing Fat tracking item.
        /// </summary>
        public double FatChange { get { return (Fat?.Change ?? 0); } }

        /// <summary>
        /// Gets or sets the growth efficiency.
        /// </summary>
        public double Kg { get; set; }

        /// <summary>
        /// Gets or sets the maintenance efficiency.
        /// </summary>
        public double Km { get; set; }

        /// <summary>
        /// Gets or sets the lactation efficiency.
        /// </summary>
        public double Kl { get; set; }

        /// <summary>
        /// Gets or sets the wool efficiency.
        /// </summary>
        public double Kw { get; set; } = 0.18;

        /// <summary>
        /// Resets all running stores.
        /// </summary>
        public void Reset()
        {
            ForBasalMetabolism = 0;
            ForProductFormation = 0;
            ForHPViscera = 0;
            ForLactation = 0;
            ForProteinMobilisation = 0;
            ForWool = 0;
            ToMove = 0;
            ToGraze = 0;
            ForGain = 0;
        }

        /// <summary>
        /// Resets all BodyStore Tracking items for the time step.
        /// </summary>
        public void TimeStepReset()
        {
            Protein?.TimeStepReset();
            ProteinViscera?.TimeStepReset();
            Fat?.TimeStepReset();
        }

        /// <summary>
        /// Provides the proportion of energy provided for a phase of allocation.
        /// </summary>
        /// <param name="allocationPhase">The name of the allocation phase.</param>
        /// <returns>Proportion of energy provided for the phase or -9999 if phase unknown.</returns>
        public double ProportionAvailable(string allocationPhase)
        {
            double needed;
            double after;

            switch (allocationPhase)
            {
                case "Metabolism":
                    needed = ForBasalMetabolism + ForProductFormationAverage;
                    after = FromIntake - ForBasalMetabolism - ForProductFormationAverage;
                    break;
                case "Movement":
                    needed = ForGrazing;
                    after = FromIntake - ForMaintenance;
                    break;
                case "Maintenance":
                    needed = ForMaintenance + ForProductFormationAverage ;
                    after = AfterMaintenance;
                    break;
                case "Pregnancy":
                    needed = ForFetus;
                    after = AfterPregnancy;
                    break;
                case "Lactation":
                    needed = ForLactation;
                    after = AfterPregnancy - ForLactation;
                    break;
                case "ProteinMobilisation":
                    needed = ForProteinMobilisation;
                    after = AfterLactation;
                    break;
                case "Wool":
                    needed = ForWool;
                    after = AfterWool;
                    break;
                case "DesiredGain":
                    needed = ForDesiredGain;
                    after = AfterWool;
                    break;
                default:
                    return -9999;
            }
            if (needed == 0)
                return double.NaN;

            return Math.Max(0.0, needed + Math.Min(after, 0.0)) / needed;
        }
    }
}
