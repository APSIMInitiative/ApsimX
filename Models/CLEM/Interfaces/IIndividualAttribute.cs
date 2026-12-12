namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for individual attribute instances.
    /// </summary>
    public interface IIndividualAttribute
    {
        /// <summary>
        /// Gets or sets the value of the attribute.
        /// </summary>
        object StoredValue { get; set; }

        /// <summary>
        /// Gets or sets the value of the attribute for the most recent mating.
        /// </summary>
        object StoredMateValue { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the inheritance style of the attribute.
        /// </summary>
        AttributeInheritanceStyle InheritanceStyle { get; set; }

        /// <summary>
        /// Gets or sets the settings associated with this attribute.
        /// </summary>
        ISetAttribute SetAttributeSettings { get; set; }

        /// <summary>
        /// Creates an attribute of parent type and returns for new offspring.
        /// </summary>
        /// <returns>A new attribute inherited from parents.</returns>
        object GetInheritedAttribute();
    }
}
