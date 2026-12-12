using Models.CLEM.Resources;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Represents a ruminant in a list of specified individuals with a cumulative probability of being
    /// randomly selected.
    /// </summary>
    public class SpecifiedRuminantListItem
    {
        /// <summary>
        /// Gets or sets the list item index.
        /// </summary>
        public int Index { get; set; }
        /// <summary>
        /// Gets or sets the example ruminant created for this list item.
        /// </summary>
        public Ruminant ExampleRuminant { get; set; }
        /// <summary>
        /// Gets or sets the <see cref="SpecifyRuminant"/> component providing details.
        /// </summary>
        public SpecifyRuminant SpecifyRuminantComponent { get; set; }
        /// <summary>
        /// Gets or sets the cumulative probability of this individual or lower index being selected.
        /// </summary>
        public double CumulativeProbability { get; set; }
    }
}
