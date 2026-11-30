namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the details for a labour request.
    /// </summary>
    /// <remarks>
    /// Constructor.
    /// </remarks>
    /// <param name="daysNeeded">Number of days required.</param>
    /// <param name="category">Category of labour.</param>
    /// <param name="relatesToResource">Resource the labour relates to.</param>
    /// <returns>Provides the resulting value.</returns>
    public class LabourRequiredArgs(double daysNeeded, string category, string relatesToResource)
    {

        /// <summary>
        /// Gets or sets the calculated days needed.
        /// </summary>
        public double DaysNeeded { get; set; } = daysNeeded;

        /// <summary>
        /// Gets or sets the transaction category.
        /// </summary>
        public string Category { get; set; } = category;

        /// <summary>
        /// Gets or sets the resource the transaction relates to.
        /// </summary>
        public string RelatesToResource { get; set; } = relatesToResource;
    }


}
