using APSIM.Numerics;
using Models.CLEM.Interfaces;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a protein specific store for a ruminant.
    /// </summary>
    public class RuminantTrackingItemProtein: RuminantTrackingItemBodyStore
    {
        /// <summary>A reference to the intake details.</summary>
        private readonly RuminantIntake intake;

        /// <summary>
        /// Gets the proportion of dry relative to wet protein mass.
        /// </summary>
        public double ProportionDry { get; private set; } = 0.0;

        /// <summary>
        /// Gets the total mass of wet protein (plus water and ash) as used by Oddy et a to model and live weight calculations.
        /// </summary>
        public double AmountWet { get { return Amount / ProportionDry; } }

        /// <summary>
        /// Gets the change in the total wet protein mass.
        /// </summary>
        public double ChangeWet { get { return Change / ProportionDry; } }

        /// <summary>
        /// Gets the previous total wet protein mass.
        /// </summary>
        public double PreviousWet { get { return Previous / ProportionDry; } }

        /// <inheritdoc/>
        public new double Net { get { return FromIntakeTotal - ForUrinary - ForFaecal - ForPregnancy - ForWool - ForLactationFromIntake; } }
        // Note: Net must use total cp from intake as ForUrinary and ForFaecal use the protein not included in dietary protein leaving the stomach

        /// <summary>
        /// Gets or sets the normal protein mass by body size.
        /// </summary>
        public double Normal { get; set; }

        /// <summary>
        /// Gets or sets the total protein needed to reach normal protein mass by body size.
        /// </summary>
        public double NormalShortfallTimeStep { get; set; }

        /// <summary>
        /// Gets or sets the daily protein needed to reach normal protein mass by body size.
        /// </summary>
        public double NormalShortfall { get; set; }

        /// <summary>
        /// Gets or sets the daily Endogenous Urinary Protein.
        /// </summary>
        public double ForEndogenousUrinary { get; set; }

        /// <summary>
        /// Gets or sets the daily Urinary Protein.
        /// </summary>
        /// <remarks>
        /// Set in Grow Activities if needed.
        /// </remarks>
        public double ForUrinary { get; set; }

        /// <summary>
        /// Gets or sets the daily Endogenous Fecal Protein.
        /// </summary>
        public double ForEndogenousFaecal { get; set; }

        /// <summary>
        /// Gets or sets the daily Fecal Protein.
        /// </summary>
        /// <remarks>
        /// Set in Grow Activities if needed.
        /// </remarks>
        public double ForFaecal { get; set; }

        /// <summary>
        /// Gets or sets the daily Dermal Protein.
        /// </summary>
        public double ForDermal { get; set; }

        /// <summary>
        /// Gets the daily amount used for maintenance.
        /// </summary>
        public double ForMaintenance { get { return ForEndogenousUrinary + ForEndogenousFaecal + ForDermal; } }

        /// <summary>
        /// Gets or sets the daily amount used for wool.
        /// </summary>
        public double ForWool { get; set; }

        /// <summary>
        /// Gets or sets the daily amount used for pregnancy (fetus + conceptus).
        /// </summary>
        public double ForPregnancy { get; set; }

        /// <summary>
        /// Gets or sets the daily net amount used for lactation.
        /// </summary>
        public double ForLactationActual { get; set; }

        /// <summary>
        /// Gets the total daily amount demanded for lactation.
        /// </summary>
        public double ForLactationTotalRequired { get { return ForLactationActual + LactationReduction; } }

        /// <summary>
        /// Gets the daily amount used for lactation from intake and excluding that achieved by mobilisation.
        /// </summary>
        public double ForLactationFromIntake { get { return ForLactationActual - GetMobilisationProvidedByReason(MobilisationReasonType.LactationProtein); } }

        /// <summary>
        /// Gets or sets the body protein present at the start of lactation.
        /// </summary>
        public double AtStartLactation { get; set; } = 0;

        /// <summary>
        /// Gets or sets the daily protein freed from reduced lactation when protein deficit.
        /// </summary>
        public double LactationReduction { get; set; }

        /// <summary>
        /// Gets the proportion of the protein remaining after accounting for protein limited milk production.
        /// </summary>
        public double ProteinToReducedLactationScalar
        {
            get
            {
                if (MathUtilities.FloatsAreEqual(ForLactationActual, 0.0))
                    return 0.0;
                return LactationReduction / ForLactationActual;
            }
        }

        /// <summary>
        /// Gets the daily protein required for maintenance, pregnancy, lactation.
        /// </summary>
        /// <remarks>
        /// Protein mobilised from body to meet minimum lactation will be accounted for at growth.
        /// </remarks>
        public double BeforeGrowth { get { return ForMaintenance + ForPregnancy + ForLactationActual; } }

        /// <summary>
        /// Gets or sets the daily protein required for gain defined from net energy.
        /// </summary>
        public double ForGain { get; set; }

        /// <summary>
        /// Gets or sets the daily protein available after leaving stomach and accounting for other protein use.
        /// </summary>
        public double AvailableForGain { get; set; }

        /// <summary>
        /// Gets the total crude protein provided from daily intake.
        /// </summary>
        public double FromIntakeTotal { get { return intake.CrudeProtein; } }

        /// <summary>
        /// Gets the crude protein available from daily intake (DPLS).
        /// </summary>
        public double FromIntakeAvailable { get { return intake.DPLS; } }

        /// <summary>
        /// Gets the protein mass at Standard Reference Weight.
        /// </summary>
        public double MassAtSRW { get; private set; }

        /// <summary>
        /// Sets the protein mass expected at Standard Reference Weight.
        /// </summary>
        /// <param name="ind">The individual ruminant.</param>
        public void SetProteinMassAtSRW(Ruminant ind) 
        {
            double EBFMature = ind.Parameters.General.ProportionEBWFatFemale;
            if (ind.Sex == Sex.Male && ind.IsSterilised == false)
            {
                EBFMature = ind.Parameters.General.ProportionEBWFatMale;
            }
            MassAtSRW = ind.Weight.StandardReferenceWeight * 0.85 * (1.0 - EBFMature) * 0.22;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantTrackingItemProtein"/> class with the specified parameters.
        /// </summary>
        /// <param name="ind">The individual ruminant.</param>
        /// <param name="initialAmount">The initial amount of protein.</param>
        public RuminantTrackingItemProtein(Ruminant ind, double initialAmount = 0)
        {
            // ToDo: work out what to do for Oddy and SCA07 that have their own protein content 
            intake = ind.Intake;
            SetProteinMassAtSRW(ind);
            initialAmount = Math.Min(initialAmount, MassAtSRW);

            Adjust(initialAmount, ind);
        }

        /// <inheritdoc/>
        public new void Adjust(double change, Ruminant ind)
        {
            CalculateProportionDry(ind);

            Change = change;
            if (Amount + change < 0)
                Change = -Amount;
            Amount += Change;
        }

        /// <summary>Determines the proportion dry of the protein mass and includes the age of the individual to account for higher water content in younger animals if needed.</summary>
        /// <param name="ind">The individual ruminant.</param>
        private void CalculateProportionDry(Ruminant ind)
        {
            if (MathUtilities.IsGreaterThanOrEqual(ProportionDry, ind.Parameters.GrowPF_CG.ProteinContentOfFatFreeTissueGainWetBasis))
            {
                return;
            }
            double propAge = Math.Min(1.0, ind.AgeInDays / (double)ind.Parameters.GrowPF_CG.DaysUntilStandardProteinContentOfFatFreeTissueGainWetBasis);
            ProportionDry = (propAge * ind.Parameters.GrowPF_CG.ProteinContentOfFatFreeTissueGainWetBasis) + ((1.0 - propAge) * ind.Parameters.GrowPF_CG.ProteinContentOfFatFreeTissueGainWetBasisAtBirth);
        }

        /// <inheritdoc/>
        public new void Reset()
        {
            Amount = 0;
            Change = 0;
        }

        /// <inheritdoc/>
        public new void TimeStepReset()
        {
            ForEndogenousFaecal = 0;
            ForEndogenousUrinary = 0;
            ForDermal = 0;
            // ForPregnancy = 0;
            ForGain = 0;
            AvailableForGain = 0;
            ForWool = 0;
            ForLactationActual = 0;
            LactationReduction = 0;
            // Net = 0;
            ForUrinary = 0;
            ForFaecal = 0;

            // clear values in mobilisation pools
            foreach (var pool in mobilisationPools)
            {
                pool.Value.Reset();
            }
        }

        /// <inheritdoc/>
        public new void Set(double amount)
        {
            Change = 0;
            Amount = amount;
        }

        /// <summary>
        /// Provides return the proportion of protein provided for a phase of allocation for reporting.
        /// </summary>
        /// <param name="allocationPhase">The name of the allocation phase.</param>
        /// <returns>Proportion of protein provided for the phase or -9999 if phase unknown.</returns>
        public double ProportionAvailable(string allocationPhase)
        {
            double needed;
            double after;

            switch (allocationPhase)
            {
                case "Maintenance":
                    needed = ForMaintenance;
                    after = FromIntakeAvailable - ForMaintenance;
                    break;
                case "Wool":
                    needed = ForWool;
                    after = FromIntakeAvailable - ForMaintenance - ForWool;
                    break;
                case "Pregnancy":
                    needed = ForPregnancy;
                    after = FromIntakeAvailable - ForMaintenance - ForWool - ForPregnancy;
                    break;
                case "Lactation":
                    needed = ForLactationTotalRequired;
                    after = FromIntakeAvailable - ForMaintenance - ForWool - ForPregnancy - ForLactationTotalRequired;
                    break;
                case "DesiredGain":
                    needed = NormalShortfall;
                    after = FromIntakeAvailable - ForMaintenance - ForWool - ForPregnancy - ForLactationActual - NormalShortfall;
                    break;
                default:
                    return -9999;
            }
            if (needed <= 0)
                return double.NaN;



            return Math.Max(0.0, needed + Math.Min(after, 0.0)) / needed;
        }
    }
}
