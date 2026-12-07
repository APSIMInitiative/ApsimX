using Models.CLEM.Resources;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for ruminant death group components.
    /// </summary>
    public interface IRuminantDeathGroup
    {
        /// <summary>
        /// Provides the individuals from a specified list that die.
        /// </summary>
        /// <param name="individuals">Individuals to assess.</param>
        /// <returns>A list of ruminants that died.</returns>
        public List<Ruminant> DetermineDeaths(IEnumerable<Ruminant> individuals);

    }
}
