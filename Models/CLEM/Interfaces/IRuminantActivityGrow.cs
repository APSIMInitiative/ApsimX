using Models.CLEM.Resources;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for ruminant growth activity components.
    /// </summary>
    public interface IRuminantActivityGrow
    {
        /// <summary>
        /// Gets a value indicating whether fat and protein are included.
        /// </summary>
        public bool IncludeFatAndProtein { get; }

        /// <summary>
        /// Gets a value indicating whether visceral protein is required.
        /// </summary>
        public bool IncludeVisceralProteinMass { get; }

        /// <summary>
        /// Calculates and sets the initial protein and fat masses at birth.
        /// </summary>
        /// <param name="newborn">Newborn ruminant to have fat and protein set.</param>
        /// <param name="birthWeight">Optional birthweight provided when no conceptus details for mother.</param>
        public void SetProteinAndFatAtBirth(Ruminant newborn, double birthWeight = 0);

        /// <summary>
        /// Sets the initial fat and protein weights of the specified individual using cohort details.
        /// </summary>
        /// <param name="individual">The individual ruminant.</param>
        /// <param name="cohortDetails">
        /// The <c href="RuminantTypeCohort"/> providing details.</param>
        /// <param name="initialWeight">The initial live body weight of the individual.</param>
        public void SetInitialFatProtein(Ruminant individual, RuminantTypeCohort cohortDetails, double initialWeight);
    }
}
