using Models.CLEM.Resources;
using Models.Core;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Represents a companion component for a parent CLEM activity that is linked using parent-supplied identifiers and measures.
    /// </summary>
    public interface IActivityCompanionModel : IModel
    {
        /// <summary>
        /// Gets or sets the parent-supplied identifier used by this companion model.
        /// </summary>
        string Identifier { get; set; }

        /// <summary>
        /// Gets or sets the parent-supplied measure name used by this companion model.
        /// </summary>
        string Measure { get; set; }

        /// <summary>
        /// Prepares the companion model for the current time step after parent activity preparation.
        /// </summary>
        void PrepareForTimestep();

        /// <summary>
        /// Creates resource requests for the current time step.
        /// </summary>
        /// <param name="argument">Specifies the activity metric supplied by the parent activity.</param>
        /// <returns>A list of resource requests for this companion model.</returns>
        List<ResourceRequest> RequestResourcesForTimestep(double argument = 0);

        /// <summary>
        /// Performs companion-model tasks for the current time step, including resource creation where applicable.
        /// </summary>
        /// <param name="argument">Specifies the activity metric supplied by the parent activity.</param>
        void PerformTasksForTimestep(double argument = 0);

        /// <summary>
        /// Returns identifiers supplied by the parent activity that are valid for this companion model.
        /// </summary>
        /// <returns>A list of valid identifier strings.</returns>
        List<string> ParentSuppliedIdentifiers();

        /// <summary>
        /// Returns measures supplied by the parent activity that are valid for this companion model.
        /// </summary>
        /// <returns>A list of valid measure strings.</returns>
        List<string> ParentSuppliedMeasures();
    }
}
