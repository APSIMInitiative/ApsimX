namespace Models.CLEM.Activities
{
    /// <summary>
    /// Provides the details for a labour request.
    /// </summary>
    /// <param name="daysNeeded">Number of days required.</param>
    /// <param name="category">Category of labour.</param>
    /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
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
