namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for components that provide a specific HTML output file name.
    /// </summary>
    public interface ISpecificOutputFilename
    {
        /// <summary>
        /// Gets the output file name.
        /// </summary>
        string HtmlOutputFilename { get; }
    }
}
