namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for pasture manager components.
    /// </summary>
    public interface IPastureManager
    {
        /// <summary>
        /// Gets or sets the area currently assigned to the managed pasture.
        /// </summary>
        double Area { get; set; }

        /// <summary>
        /// Gets or sets the component name.
        /// </summary>
        string Name { get; set; }
    }
}
