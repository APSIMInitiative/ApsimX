namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for activities that can handle companion component as children.
    /// </summary>
    internal interface IHandlesActivityCompanionModels
    {
        /// <summary>
        /// Provides activity-specified labels for the requested companion type.
        /// </summary>
        /// <param name="type">The companion type to return labels for.</param>
        /// <returns>A <see cref="LabelsForCompanionModels"/> instance containing all labels.</returns>
        public LabelsForCompanionModels DefineCompanionModelLabels(string type);
    }
}
