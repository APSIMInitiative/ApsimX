using Models.Core;
using Models.Core.Attributes;
using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace Models.CLEM.Extras
{
    /// <summary>Provides a sequence of random numbers for stochastic processes in CLEM.</summary>
    /// <remarks>
    /// <para>This functionality has been moved from the CLEM component to an individual component placed under the
    /// simulation. This allows sharing of a single sequence between multiple farms in a simulation.</para>
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Simulation))]
    [Description("Provide the random number sequence to be used for all stochastic processes in CLEM")]
    [Version(1, 0, 1, "Moved this functionality from the CLEM component to an individual component placed under the simulation to allow sharing between multiple farms in a simulation")]
    [HelpUri(@"Content/Features/Random numbers generator.htm")]
    public class RandomNumberGenerator: Model
    {
        /// <summary>Represents the <c>generator</c> value.</summary>
        [ThreadStatic]
        private static Random generator;

        /// <summary>
        /// Gets or sets the seed for random number generator.
        /// </summary>
        /// <remarks>
        /// A value of 0 uses a GuId to seed the generator.
        /// </remarks>
        [System.ComponentModel.DefaultValueAttribute(1)]
        [Required, GreaterThanEqualValue(0)]
        [Description("Generator seed (0 to use clock)")]
        public int Seed { get; set; }

        /// <summary>
        /// Gets or sets the iteration number for multiple simulations of stochastic processes.
        /// </summary>
        [System.ComponentModel.DefaultValueAttribute(1)]
        [Required, GreaterThanEqualValue(0)]
        [JsonIgnore]
        public int Iteration { get; set; }

        /// <summary>
        /// Gets the access the random number generator.
        /// </summary>
        [JsonIgnore]
        [Description("Random number generator")]
        public static Random Generator 
        { 
            get 
            {
                if (generator is null)
                {
                    throw new Exception($"Missing random number generator!{Environment.NewLine}This simulation uses stochastic processes requiring random numbers{Environment.NewLine}You must add a [o=CLEM.RandomNumberGenerator] component below the [o=Simulation].");
                }

                return generator; 
            } 
        }

        /// <summary>
        /// A value specifying whether the random number generator has been created and is available.
        /// </summary>
        public static bool IsAvailable => generator is not null;

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        private void OnSimulationCommencing(object sender, EventArgs e)
        {
            if (Seed == 0)
            {
                generator = new Random(Guid.NewGuid().GetHashCode());
            }
            else
            {
                generator = new Random(Seed);
            }
        }

        /// <summary>
        /// Provides initialise the random number generator needed for UI calculations such as the Descriptive Summary.
        /// </summary>
        public static void SetForPreSimulation()
        {
            generator = new Random(1);
        }
    }
}


