using Models.CLEM.Interfaces;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents an individual male ruminant.
    /// </summary>
    [Serializable]
    public class RuminantMale : Ruminant
    {
        /// <inheritdoc/>
        public override Sex Sex { get { return Sex.Male; } }

        /// <inheritdoc/>
        public override string ClassStatus
        {
            get
            {
                if (IsSterilised)
                {
                   return "Sterile_Castrate";
                }
                if (IsMature)
                {
                    if (Attributes.Exists("Sire"))
                    {
                        return "Sire";
                    }
                }
                return "";
            }
        }

        /// <inheritdoc/>
        public override void UpdateBreedingDetails()
        {
            // This method is called on any update to age
            // This will occur at the start of each time-step called by the RuminantType resource before any activities.

            if (IsSterilised)
            {
                return;
            }

            if (!IsMature)
            {
                CheckWeanedStatus();
                if (Weight.Live >= Parameters.General.MinimumSizeForMaturityMale * Weight.StandardReferenceWeight)
                {
                    SetMature();
                    IsReplacementBreeder = false;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is a breeding sire. Represents any uncastrated male of breeding age.
        /// </summary>
        [FilterByProperty]
        public bool IsSire
        {
            get
            {
                return (!IsSterilised && IsMature && Attributes.Exists("Sire"));
            }
        }

        /// <summary>
        /// Gets a value indicating whether this male is a weaned but less than age and size at first mating.
        /// </summary>
        [FilterByProperty]
        public bool IsPreBreeder
        {
            get
            {
                return (IsWeaned && !IsMature);
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual is able to breed but not specified as a breeding sire.
        /// </summary>
        /// <remarks>
        /// Represents any uncastrated male of breeding age that is not assigned sire (e.g. wild breeder, "Mickey").
        /// </remarks>
        [FilterByProperty]
        public bool IsWildBreeder
        {
            get
            {
                return (IsWeaned && !IsSterilised && !IsPreBreeder && !Attributes.Exists("Sire"));
            }
        }

        /// <summary>
        /// Gets a value indicating whether this individual is castrated.
        /// </summary>
        [FilterByProperty]
        public bool IsCastrated { get { return IsSterilised; }}

        /// <inheritdoc/>
        public override bool IsAbleToBreed {  get { return IsMature & !IsSterilised; } }

        /// <inheritdoc/>
        [FilterByProperty]
        public override string BreedingStatus
        {
            get
            {
                if (IsAbleToBreed)
                    return "Ready";
                else
                    return "NotReady";
            }
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantMale"/> class with the specified parameters.
        /// </summary>
        public RuminantMale(DateTime date, RuminantParameters setParams, int setAge, double setWeight, int? id = null, RuminantTypeCohort cohortDetails = null, IEnumerable<ISetAttribute> initialAttributes = null)
            : base(date, setParams, setAge, setWeight, id, cohortDetails, initialAttributes)
        {
            // needed for male specific actions
            if (cohortDetails.Sire)
            {
                Attributes.Add("Sire");
            }

            UpdateBreedingDetails();
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="RuminantMale"/> class as a newborn male with mother specified
        /// details.
        /// </summary>
        public RuminantMale(int id, RuminantFemale mother, IRuminantActivityGrow growActivity)
            : base(id, mother, growActivity)
        {
            // needed for male specific actions
        }

    }
}
