using System.ComponentModel;
using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for components that calculate conception rates for ruminant females.
    /// </summary>
    public interface IConceptionModel
    {
        /// <summary>
        /// Provides the current conception rate for given female.
        /// </summary>
        double ConceptionRate(RuminantFemale female);
    }
}
