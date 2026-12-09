using System;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Represents a model attribute to specify the minimum time step that has been checked and can be used by the component.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false)]
    public class MinimumTimeStepPermittedAttribute : Attribute
    {
        /// <summary>Gets or sets a value specifying a value that specifies the minimum time step that can be used.</summary>
        public TimeStepTypes TimeStep { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="MinimumTimeStepPermittedAttribute"/> class.
        /// </summary>
        public MinimumTimeStepPermittedAttribute()
        {
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="MinimumTimeStepPermittedAttribute"/> class with the specified minimum time step.
        /// </summary>
        /// <param name="timestep">The minimum time step permitted.</param>
        public MinimumTimeStepPermittedAttribute(TimeStepTypes timestep)
        {
            TimeStep = timestep;
        }
    }
}
