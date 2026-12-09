
namespace Models.CLEM.Extras
{
    /// <summary>
    /// Provides functionality to track the mean from values added.
    /// </summary>
    public class MeanTracker
    {
        /// <summary>Current n value.</summary>
        private int n = 0;
        
        /// <summary>Current sum value.</summary>
        private double sum  = 0;

        /// <summary>
        /// Gets the current mean of the added values.
        /// </summary>
        public double Mean { get; private set; } = 0;

        /// <summary>
        /// Initialises a new instance of the <see cref="MeanTracker"/> class with the specified parameters.
        /// </summary>
        public MeanTracker()
        {
                
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="MeanTracker"/> class with the specified initial value.
        /// </summary>
        /// <param name="initialValue">The initial value.</param>
        public MeanTracker(double initialValue)
        {
            AddValue(initialValue);
        }

        /// <summary>
        /// Adds a value to the tracker and updates the mean.
        /// </summary>
        /// <param name="value">Value to add.</param>
        public void AddValue(double value)
        {
            n++;
            sum += value;
            Mean = sum / n;
        }
    }
}
