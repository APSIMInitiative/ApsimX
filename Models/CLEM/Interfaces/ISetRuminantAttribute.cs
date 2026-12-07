namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for components that create and configure individual attributes.
    /// </summary>
    public interface ISetAttribute
    {
        /// <summary>
        /// Get an instance of the attribute.
        /// </summary>
        /// <param name="createNewInstance">Recalculate all randomly assigned values.</param>
        Resources.IndividualAttribute GetAttribute(bool createNewInstance = true);

        /// <summary>
        /// Gets or sets the name to apply to the attribute.
        /// </summary>
        string AttributeName { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether the attribute is mandatory.
        /// </summary>
        bool Mandatory { get; set; }
    }
}
