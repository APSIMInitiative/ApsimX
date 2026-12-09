using Models.CLEM.Resources;
using Models.Core;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for companion components used by CLEM activities.
    /// </summary>
    public interface IActivityCompanionModel : IModel
    {
        /// <summary>
        /// Gets or sets the parent-supplied identifier used by this companion component.
        /// </summary>
        string Identifier { get; set; }

        /// <summary>
        /// Gets or sets the parent-supplied measure name used by this companion component.
        /// </summary>
        string Measure { get; set; }

        /// <summary>
        /// Prepares the companion component for the current time step after parent activity preparation.
        /// </summary>
        void PrepareForTimestep();

        /// <summary>
        /// Creates the resource requests for the current time step.
        /// </summary>
        /// <param name="argument">Specifies the activity metric supplied by the parent activity.</param>
        /// <returns>A list of resource requests for this companion component.</returns>
        List<ResourceRequest> RequestResourcesForTimestep(double argument = 0);

        /// <summary>
        /// Performs the companion component tasks for the current time step, including resource creation where
        /// applicable.
        /// </summary>
        /// <param name="argument">Specifies the activity metric supplied by the parent activity.</param>
        void PerformTasksForTimestep(double argument = 0);

        /// <summary>
        /// Returns identifiers supplied by the parent activity that are valid for this companion component.
        /// </summary>
        /// <returns>A list of valid identifier strings.</returns>
        List<string> ParentSuppliedIdentifiers();

        /// <summary>
        /// Returns measures supplied by the parent activity that are valid for this companion component.
        /// </summary>
        /// <returns>A list of valid measure strings.</returns>
        List<string> ParentSuppliedMeasures();
    }
}
