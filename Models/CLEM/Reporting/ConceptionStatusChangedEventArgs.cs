using Models.CLEM.Resources;
using System;
using System.Globalization;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Represents conception status change details for reporting.
    /// </summary>
    [Serializable]
    public class ConceptionStatusChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets or sets a value specifying the current conception status.
        /// </summary>
        public ConceptionStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the female being reported.
        /// </summary>
        public RuminantFemale Female { get; set; }

        /// <summary>
        /// Gets or sets the date of conception.
        /// </summary>
        public DateTime ConceptionDate { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="ConceptionStatusChangedEventArgs"/> class.
        /// </summary>
        public ConceptionStatusChangedEventArgs()
        {

        }

        /// <summary>
        /// Initialises a new instance of the <see cref="ConceptionStatusChangedEventArgs"/> class with the specified parameters.
        /// </summary>
        /// <param name="status">Conception status.</param>
        /// <param name="female">Individual being reported.</param>
        /// <param name="dateTime">Date of reporting.</param>
        /// <param name="offspring">The offspring the conception status relates to.</param>
        /// <param name="events">The CLEMEvents component to determine time step ranges.</param>
        public ConceptionStatusChangedEventArgs(ConceptionStatus status, RuminantFemale female, DateTime dateTime, Ruminant offspring = null, CLEMEvents events = null)
        {
            Update(status, female, dateTime, offspring, events);
        }

        /// <summary>
        /// Updates the conception status of an individual for reporting.
        /// </summary>
        /// <param name="status">Conception status.</param>
        /// <param name="female">Individual being reported.</param>
        /// <param name="date">Date of reporting.</param>
        /// <param name="offspring">The offspring the conception status relates to.</param>
        /// <param name="events">The CLEMEvents component to determine time step ranges.</param>
        public void Update(ConceptionStatus status, RuminantFemale female, DateTime date, Ruminant offspring = null, CLEMEvents events = null)
        {
            Status = status;
            Female = female;
            Female.LastConceptionStatus = status;
            // a null female representing the mother is created if a weaned individual has no mother for reporting purposes only.
            if (Female.Parameters is not null)
            {
                switch (Status)
                {
                    case ConceptionStatus.Conceived:
                    case ConceptionStatus.Failed:
                    case ConceptionStatus.Birth:
                        ConceptionDate = female.DateOfLastConception;
                        break;
                    case ConceptionStatus.Weaned:
                        if (offspring is null)
                            throw new ArgumentException("Code logic error: An offspring must be supplied in ConceptionStatusChangedEventArgs when status is Weaned");
                        DateTime conceived = offspring.DateOfBirth.AddDays(-1 * Convert.ToInt32(offspring.Parameters.General.GestationLength.InDays, CultureInfo.InvariantCulture)+1);
                        ConceptionDate = events.GetTimeStepRangeContainingDate(conceived).start;
                        break;
                    case ConceptionStatus.Unsuccessful:
                    case ConceptionStatus.NotMated:
                    case ConceptionStatus.NotReady:
                        ConceptionDate = date;
                        break;
                    default:
                        break;
                }
            }
        }
    }
}
