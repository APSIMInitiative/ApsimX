using APSIM.Numerics;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents ruminant weight details.
    /// </summary>
    public class RuminantInfoWeight
    {
        /// <summary>The live weight.</summary>
        private double live = 0;
        
        /// <summary>The individual these weights apply to.</summary>
        private readonly Ruminant ruminant;

        /// <summary>
        /// Gets or sets the tracking of dry and wet protein weight.
        /// </summary>
        /// <remarks>
        /// Mass of dry and wet protein excluding conceptus and fleece.
        /// </remarks>
        public RuminantTrackingItemProtein Protein { get; set; }

        /// <summary>
        /// Gets or sets the tracking of dry and wet protein weight of viscera (Oddy, kg).
        /// </summary>
        /// <remarks>
        /// Mass of wet visceral protein required for Oddy growth.
        /// </remarks>
        public RuminantTrackingItemProtein ProteinViscera { get; set; }

        /// <summary>
        /// Gets the total dry protein weight accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinTotal { get { return (Protein?.Amount ?? 0) + (ProteinViscera?.Amount ?? 0); } }

        /// <summary>
        /// Gets the total change in dry protein weight accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinChange { get { return (Protein?.Change ?? 0) + (ProteinViscera?.Change ?? 0); } }

        /// <summary>
        /// Gets the total wet protein weight accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinWetTotal { get { return (Protein?.AmountWet ?? 0) + (ProteinViscera?.AmountWet ?? 0); }  }

        /// <summary>
        /// Gets the total change in wet protein weight accounting for any non-visceral and visceral protein pools.
        /// </summary>
        public double ProteinWetChange { get { return (Protein?.ChangeWet ?? 0) + (ProteinViscera?.ChangeWet ?? 0); } }

        /// <summary>
        /// Gets or sets the tracking of fat weight.
        /// </summary>
        /// <remarks>
        /// Mass of fat excluding conceptus.
        /// </remarks>
        public RuminantTrackingItemBodyStore Fat { get; set; }

        /// <summary>
        /// Gets the total weight of fat.
        /// </summary>
        public double FatTotal { get { return (Fat?.Amount ?? 0); } }

        /// <summary>
        /// Gets the change in weight of fat.
        /// </summary>
        public double FatChange { get { return (Fat?.Change ?? 0); } }

        /// <summary>
        /// Gets the proportion of fat in the empty body (EBF).
        /// </summary>
        public double EBF { get { return (Fat?.Amount ?? 0)/ EmptyBodyMass; } }

        /// <summary>
        /// Gets or sets the tracking of base weight.
        /// </summary>
        /// <remarks>
        /// Live weight excluding conceptus and fleece.
        /// </remarks>
        public RuminantTrackingItem Base { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of conceptus weight.
        /// </summary>
        /// <remarks>
        /// Weight of conceptus and fetus. Set each time step by calculation including weight.Fetus.
        /// </remarks>
        public RuminantTrackingItem Conceptus { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of fetus weight.
        /// </summary>
        /// <remarks>
        /// Weight of fetus. Running store of each fetus.
        /// </remarks>
        public RuminantTrackingItem Fetus { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of conceptus protein weight.
        /// </summary>
        /// <remarks>
        /// Weight of conceptus protein, includes fetus.
        /// </remarks>
        public RuminantTrackingItem ConceptusProtein { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of conceptus fat weight.
        /// </summary>
        /// <remarks>
        /// Weight of conceptus fat, includes fetus.
        /// </remarks>
        public RuminantTrackingItem ConceptusFat { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of greasy wool weight.
        /// </summary>
        /// <remarks>
        /// Current Weight of greasy wool.
        /// </remarks>
        public RuminantTrackingItem Wool { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of clean wool weight.
        /// </summary>
        /// <remarks>
        /// Current Weight of clean wool.
        /// </remarks>
        public RuminantTrackingItem WoolClean { get; set; } = new();

        /// <summary>
        /// Gets or sets the tracking of cashmere weight. DEPRECIATED FROM IAT.
        /// </summary>
        public RuminantTrackingItem Cashmere { get; set; } = new();

        /// <summary>
        /// Gets the current live weight of the individual including conceptus and wool.
        /// </summary>
        /// <remarks>
        /// Live is calculated on change in base weight that assumes conceptus and wool weight have been updated for the
        /// time step. This should be true as these are either done early (birth) on activity (shear) or in the growth
        /// model before weight gain.
        /// </remarks>
        [FilterByProperty]
        public double Live { get { return live; } }

        /// <summary>
        /// Gets the previous live weight of individual.
        /// </summary>
        /// <remarks>
        /// The live weight in the last time step including conceptus and fleece.
        /// </remarks>
        public double Previous { get { return Base.Previous + (Conceptus?.Previous??0) + (Wool?.Previous??0); } }

        /// <summary>
        /// Gets the current live weight gain of individual.
        /// </summary>
        [FilterByProperty]
        public double LiveChange { get { return Live - Previous; } }

        /// <summary>
        /// Gets the highest empty body mass attained excluding conceptus and fleece weight, but does include gut fill of 8% for NormalisedWeightForAge.
        /// </summary>
        public double HighestAttained { get { return EmptyBodyMassHighest * 1.09; } }

        /// <summary>
        /// Gets the adult equivalent of the live weight.
        /// </summary>
        [FilterByProperty]
        public double AdultEquivalent { get; private set; }

        /// <summary>
        /// Gets the live Weight at birth (kg).
        /// </summary>
        public double AtBirth { get; private set; }

        /// <summary>
        /// Gets the maximum normalised weight for current age.
        /// </summary>
        /// <remarks>
        /// Based on Base weight.
        /// </remarks>
        public double MaximumNormalisedForAge { get; private set; }

        /// <summary>
        /// Gets the normalised weight for current age.
        /// </summary>
        /// <remarks>
        /// Based on Base weight.
        /// </remarks>
        [FilterByProperty]
        public double NormalisedForAge { get; private set; }

        /// <summary>
        /// Sets the normal weight for age of the individual.
        /// </summary>
        /// <param name="normalWeight">Normal weight.</param>
        /// <param name="maxNormalWeight">The maximum normalised weight.</param>
        public void SetNormalWeightForAge(double normalWeight, double maxNormalWeight)
        {
            if (normalWeight > NormalisedForAge)
                NormalisedForAge = normalWeight;
            MaximumNormalisedForAge = maxNormalWeight;
        }

        /// <summary>
        /// Gets the current empty body mass as a proportion of highest empty body mass achieved.
        /// </summary>
        [FilterByProperty]
        public double ProportionOfHighWeight { get { return EmptyBodyMassHighest == 0 ? 1 : EmptyBodyMass / EmptyBodyMassHighest; } }

        /// <summary>
        /// Gets the standard reference weight.
        /// </summary>
        /// <remarks>
        /// The mature base weight of an adult female (not pregnant, not lactating) at midpoint of BCS where she has
        /// achieved skeletal maturity. Technically includes fleece but can be ignored for most purposes.
        /// </remarks>
        public double StandardReferenceWeight { get; private set; }

        /// <summary>
        /// Determines the standard reference weight of the individual.
        /// </summary>
        public void SetStandardReferenceWeight()
        {
            StandardReferenceWeight = ruminant.Parameters.General.SRWFemale;
            if (ruminant.Sex == Sex.Male)
            {
                if (ruminant.IsSterilised)
                {
                    StandardReferenceWeight *= ruminant.Parameters.General.SRWCastrateMaleMultiplier;
                }
                else
                {
                    StandardReferenceWeight *= ruminant.Parameters.General.SRWMaleMultiplier;
                }
            }
            Protein?.SetProteinMassAtSRW(ruminant);
        }

        /// <summary>
        /// Determines the protein mass at standard reference weight (SRW).
        /// </summary>
        public void SetProteinMassAtSRW()
        {
            // update the protein mass at SRW as this only relies on SRW and specified constants.
            Protein?.SetProteinMassAtSRW(ruminant);
        }

        /// <summary>
        /// Gets the relative size (normalised weight (Freer et al 8% gut fill) / standard reference weight), Z.
        /// </summary>
        [FilterByProperty]
        public double RelativeSize { get { return NormalisedForAge / StandardReferenceWeight; } }

        /// <summary>
        /// Gets the relative size based on highest base weight achieved (highest base weight / standard reference weight).
        /// </summary>
        [FilterByProperty]
        public double RelativeSizeByHighWeight { get { return EmptyBodyMassHighest / (StandardReferenceWeight * ruminant.Parameters.General.SRWLiveToEBMConversionFactor); } }

        /// <summary>
        /// Gets the relative condition (base weight (8% gutfill) / normalised weight).
        /// </summary>
        /// <remarks>
        /// Excludes conceptus weight in pregnant females, and any wool.
        /// </remarks>
        /// <remarks>
        /// This equation initiallty used a EMB to Live weight modifier of 1.09 based on Freer 8% gut fill assumption.
        /// This has been updated to use the individuals current gutfill level (EBMToLiveWeight()) which is initially
        /// assumed 4% (fasting) until consumption occurs.
        /// </remarks>
        [FilterByProperty]
        public double RelativeCondition { get { return EmptyBodyMass * EBMToLiveWeight() / NormalisedForAge; } }

        /// <summary>
        /// Gets a value indicating whether the individual is still growing (Z less than or equal to 0.9).
        /// </summary>
        [FilterByProperty]
        public bool IsStillGrowing { get { return MathUtilities.IsLessThanOrEqual(RelativeSizeByHighWeight, 0.9); } }

        /// <summary>
        /// Gets the empty body mass of the individual.
        /// </summary>
        /// <remarks>
        /// Empty body mass excludes fleece and conceptus and is adjusted by gut fill when producing live weight.
        /// </remarks>
        [FilterByProperty]
        public double EmptyBodyMass { get; private set; }

        /// <summary>
        /// Gets the latest change in empty body mass.
        /// </summary>
        [FilterByProperty]
        public double EmptyBodyMassChange { get; private set; }

        /// <summary>
        /// Gets the highest empty body mass achieved by the individual.
        /// </summary>
        [FilterByProperty]
        public double EmptyBodyMassHighest { get; private set; }

        /// <summary>
        /// Gets the empty body mass of the individual including fleece weight.
        /// </summary>
        [FilterByProperty]
        public double EmptyBodyMassWithFleece { get { return EmptyBodyMass + (Wool?.Amount??0); } }

        /// <summary>
        /// Gets the change in empty body mass with fleece plus.
        /// </summary>
        public double EmptyBodyMassWithFleeceChange { get { return EmptyBodyMassChange + (Wool?.Change ?? 0);  } }

        /// <summary>
        /// Provides the current fleece weight as a proportion of standard fleece weight.
        /// </summary>
        /// <param name="parameters">Access to the parameter set of the ruminant.</param>
        /// <returns>Current greasy fleece weight as proportion of Standard Fleece Weight.</returns>
        public double FleeceWeightAsProportionOfSFW(RuminantParameters parameters)
        {
            if (parameters.General.IncludeWool == false)
                return 0;   
            double expectedFleeceWeight = FleeceWeightExpectedByAge();
            if (expectedFleeceWeight == 0)
                return 0;
            return Wool.Amount / (expectedFleeceWeight);
        }

        /// <summary>
        /// Provides the expected fleece weight based on age.
        /// </summary>
        /// <returns>Current greasy fleece weight.</returns>
        public double FleeceWeightExpectedByAge()
        {
            return ruminant.Parameters.GrowPF_CW.StandardFleeceWeight * StandardReferenceWeight * ruminant.Parameters.GrowPF_CW.AgeFactorForWool(ruminant.AgeInDays);
        }

        /// <summary>
        /// Updates the live weight based on current base, conceptus and wool weights.
        /// </summary>
        public void UpdateLiveWeight()
        {
            live = Base.Amount + Conceptus.Amount + Wool.Amount;
        }

        /// <summary>
        /// Adjusts the weight.
        /// </summary>
        /// <param name="wtChange">Optional change in empty body mass.</param>
        public void Adjust(double wtChange = 0)
        {
            EmptyBodyMassChange = 0;

            if (Protein is not null && wtChange == 0)
            {
                // assume change is based on fat and protein mass changes previously calculated for time step
                wtChange = ProteinWetChange + FatChange;
            }

            if (Base.Amount > 0) // not new individual
            {
                EmptyBodyMassChange = wtChange;
            }
            EmptyBodyMass += wtChange;

            EmptyBodyMassHighest = Math.Max(EmptyBodyMassHighest, EmptyBodyMass);

            // account for gut fill and adjust base weight
            Base.Set(EmptyBodyMass * EBMToLiveWeight());

            UpdateLiveWeight();

            if (ruminant is RuminantFemale female)
            {
                female.UpdateHighWeightWhenNotPregnant(Live);
            }

            AdultEquivalent = Math.Pow(Live, 0.75) / Math.Pow(ruminant.Parameters.General.BaseAnimalEquivalent, 0.75);
        }

        /// <summary>
        /// Sets the fleece and conceptus free body weight at startup.
        /// </summary>
        /// <param name="weight">Initial base weight.</param>
        public void SetInitialBaseWeight(double weight)
        {
            Adjust(weight / EBMToLiveWeight());
        }

        /// <summary>
        /// Calculate the ratio of empty body mass to live weight from current gut fill
        /// </summary>
        /// <returns>EBM to Live weight multiplier</returns>
        private double EBMToLiveWeight()
        {
            // avoid divide by zero handled in the setting of GutFill.
            // avoid negative base weight if gut fill is at or above 100% (should not happen but just in case)
            if (ruminant.Intake.GutFill >= 1)
                return 1;
            return 1.0 / (1.0 - ruminant.Intake.GutFill);
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantInfoWeight"/> class with a weight at birth.
        /// </summary>
        public RuminantInfoWeight(Ruminant ruminant, double weightAtBirth)
        {
            this.ruminant = ruminant;
            AtBirth = weightAtBirth;
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantInfoWeight"/> class with the specified parameters.
        /// </summary>
        public RuminantInfoWeight(Ruminant ruminant)
        {
            this.ruminant = ruminant;
        }

        /// <summary>
        /// Resets all BodyStore Tracking items.
        /// </summary>
        public void TimeStepReset()
        {
            Protein?.TimeStepReset();
            ProteinViscera?.TimeStepReset();
            Fat?.TimeStepReset();
        }

    }
}
