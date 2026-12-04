using Models.CLEM.Resources;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract a for a food store able to be grazed.
    /// </summary>
    public interface IGrazeFoodStoreType: IResourceType
    {
        /// <summary>
        /// Calculates the current pasture biomass for analysis.
        /// </summary>
        public void SetCurrentBiomass();

        /// <summary>
        /// Gets the biomass per hectare of pasture available.
        /// </summary>
        public double KilogramsPerHa { get; }

        /// <summary>
        /// Gets or sets the amount available at the start of the time step.
        /// </summary>
        public double TonnesPerHectareStartOfTimeStep { get; set; }

        /// <summary>
        /// Calculates the gut fill for the feed type based on a specified dry matter digestibility.
        /// </summary>
        /// <param name="dmd">Dry matter digestibility.</param>
        /// <returns>The gut fill value.</returns>
        public double CalculateGutFill(double dmd);

        /// <summary>
        /// Creates mixed pasture intake groups for feeding.
        /// </summary>
        /// <param name="numberOfTimesteps">Number of days in time step to convert daily to total intake.</param>
        /// <param name="greenAge">
        /// The age (in months) for pasture to be considered green. (-1 ignore green details).
        /// </param>
        /// <param name="dmdStep">The step size for Dry Matter Digestibility (DMD) categories (100 no groups).</param>
        /// <returns>A list of <see cref="FoodResourceStore"/> intake groups.</returns>
        public List<FoodResourceStore> GenerateIntakeGroups(int numberOfTimesteps, int greenAge = -1, int dmdStep = 10);

        /// <summary>
        /// Decreases the pending accumulator for the specified food resource store.
        /// </summary>
        /// <param name="request">Resource request involved.</param>
        /// <param name="store">Food resource store.</param>
        /// <param name="amount">Amount to decrease.</param>
        public void DecreasePendingByStore(ResourceRequest request, FoodResourceStore store, double amount);
    }
}
