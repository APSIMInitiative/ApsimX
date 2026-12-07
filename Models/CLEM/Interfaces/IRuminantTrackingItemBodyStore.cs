
using Models.CLEM.Resources;
using System;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for ruminant body-store tracking item.
    /// </summary>
    public interface IRuminantTrackingItemBodyStore
    {
        /// <summary>
        /// Resets tracking stores for time step.
        /// </summary>
        public void TimeStepReset();

        /// <summary>
        /// Mobilises an amount from body and stores and additional allocation to pools based on efficiency.
        /// </summary>
        /// <param name="amount">Amount mobilised.</param>
        /// <param name="efficiency">Mobilisation efficiency.</param>
        /// <param name="destination">A value specifying the reason type for mobilisation.</param>
        /// <returns>The amount mobilised from the body store.</returns>
        public double MobiliseAmount(double amount, double efficiency, MobilisationReasonType destination);

        /// <summary>
        /// Mobilises amount needed from body and store including that needed for conversion efficiency.
        /// </summary>
        /// <param name="amount">Amount required.</param>
        /// <param name="efficiency">Mobilisation efficiency.</param>
        /// <param name="destination">A value specifying the reason type for mobilisation.</param>
        /// <returns>The amount mobilised from the body store.</returns>
        public double MobiliseAmountNeeded(double amount, double efficiency, MobilisationReasonType destination);

        /// <summary>
        /// Gets the mobilised amount provided for a specific reason.
        /// </summary>
        /// <param name="reason">A value specifying the reason type for mobilisation.</param>
        /// <returns>The amount mobilised and provided for the reason.</returns>
        public double GetMobilisationProvidedByReason(MobilisationReasonType reason);

        /// <summary>
        /// Gets the total mobilised for a specific reason.
        /// </summary>
        /// <param name="reason">A value specifying the reason type for mobilisation, ignore for all.</param>
        /// <returns>The amount mobilised and provided for the reason.</returns>
        public double GetTotalMobilisedByReason(MobilisationReasonType? reason = null);
    }
}
