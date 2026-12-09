using Models.Core;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Defines a contract for an individual labour specification item with monthly availability values.
    /// </summary>
    public interface ILabourSpecificationItem : IModel
    {
        /// <summary>
        /// Provide availability for the specified month .
        /// </summary>
        double GetAvailability(int month);
    }
}
