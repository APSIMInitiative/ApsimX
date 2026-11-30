using System;
using System.Collections.Generic;
using Models.CLEM.Resources;
using Models.CLEM.Interfaces;

namespace Models.CLEM.Activities
{
    /// <summary>
    /// Blank activity for passing details.
    /// </summary>
    public class BlankActivity : CLEMActivityBase, IHandlesActivityCompanionModels
    {
        /// <inheritdoc/>
        protected override void AdjustResourcesForTimestep()
        {
            return;
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        /// <returns>Provides the resulting value.</returns>
        public override List<ResourceRequest> RequestResourcesForTimestep(double argument = 0)
        {
            throw new NotImplementedException();
        }

    }
}
