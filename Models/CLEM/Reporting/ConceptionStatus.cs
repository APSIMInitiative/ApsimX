namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Represents the conception status of a female ruminant for the time step.
    /// </summary>
    public enum ConceptionStatus
    {
        /// <summary>
        /// Female conceived.
        /// </summary>
        Conceived,
        /// <summary>
        /// Prenatal or at birth mortality.
        /// </summary>
        Failed,
        /// <summary>
        /// Successful birth occurred.
        /// </summary>
        Birth,
        /// <summary>
        /// Offspring survived to weaning.
        /// </summary>
        Weaned,
        /// <summary>
        /// Mating was unsuccessful.
        /// </summary>
        Unsuccessful,
        /// <summary>
        /// Not mated.
        /// </summary>
        NotMated,
        /// <summary>
        /// Not ready for mating.
        /// </summary>
        NotReady,
        /// <summary>
        /// Not available for mating.
        /// </summary>
        NotAvailable,
        /// <summary>
        /// No breeding occurred.
        /// </summary>
        NoBreeding
    }
}
