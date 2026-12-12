using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for individuals that expose an attribute list.
    /// </summary>
    public interface IAttributable
    {
        /// <summary>
        /// Gets or sets the list of attributes added to the individual.
        /// </summary>
        IndividualAttributeList Attributes { get; set; }
    }
}
