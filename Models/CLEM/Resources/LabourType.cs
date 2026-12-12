using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a labour type (person or cohort of people) who can do labour and represent the people on the farm who
    /// may require feeding.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Labour))]
    [Description("This resource represents a labour type (i.e. individual or cohort)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Labour/LabourType.htm")]
    public class LabourType : CLEMResourceTypeBase, IResourceWithTransactionType, IResourceType, IFilterable, IAttributable
    {
        /// <summary>The age in months value.</summary>
        private double ageInMonths = 0;

        /// <summary>
        /// Gets or sets a list of attributes added to this individual.
        /// </summary>
        [JsonIgnore]
        public IndividualAttributeList Attributes { get; set; } = new IndividualAttributeList();

        /// <inheritdoc/>
        [JsonIgnore]
        public string Units { get { return "NA"; } }

        /// <summary>
        /// Gets or sets the initial age.
        /// </summary>
        [Description("Initial Age")]
        [Required, GreaterThanEqualValue(0)]
        public double InitialAge { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the sex of the person.
        /// </summary>
        [Description("Sex")]
        [Required]
        [FilterByProperty]
        public Sex Sex { get; set; }

        /// <summary>
        /// Gets the age in years.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public double Age { get { return Math.Floor(AgeInMonths / 12); } }

        /// <summary>
        /// Gets the age in months.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public double AgeInMonths
        {
            get
            {
                return ageInMonths;
            }
            set
            {
                if (ageInMonths != value)
                {
                    ageInMonths = value;
                    // update AE
                    adultEquivalent = (Parent as Labour).CalculateAE(value);
                }
            }
        }

        /// <summary>
        /// Gets the name of the individuals which may include an index at end for LabourTypes initialised with more than one individual.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public string NameOfIndividual {  get { return Name; } }

        /// <summary>The current adult equivalent of the person.</summary>
        private double? adultEquivalent = null;

        /// <summary>
        /// Gets the adult equivalent.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public double AdultEquivalent
        {
            get
            {
                // if null then report warning that no AE relationship has been provided.
                if (adultEquivalent == null)
                {
                    CLEMModel parent = (Parent as CLEMModel);
                    string warning = "No Adult Equivalent (AE) relationship has been added to [r=" + this.Parent.Name + "]. All individuals assumed to be 1 AE.\r\nAdd a suitable relationship with the Identifier with [Adult equivalent] below the [r=Labour] resource group.";
                    if (!parent.Warnings.Exists(warning))
                    {
                        parent.Warnings.Add(warning);
                        parent.Summary.WriteMessage(this, warning, MessageType.Warning);
                    }
                }
                return adultEquivalent ?? 1;
            }
        }

        /// <summary>
        /// Gets the adult equivalents of all individuals if a group.
        /// </summary>
        [JsonIgnore]
        public double TotalAdultEquivalents
        {
            get
            {
                return (adultEquivalent ?? 1) * Convert.ToDouble(Individuals, System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        /// <inheritdoc/>
        public new double? Value => null;

        /// <summary>
        /// Gets or sets the monthly dietary components.
        /// </summary>
        [JsonIgnore]
        public List<LabourDietComponent> DietaryComponentList { get; set; }

        /// <summary>
        /// Calculates the details of the current intake.
        /// </summary>
        /// <param name="metric">The name of the metric to report.</param>
        /// <returns>The value.</returns>
        public double GetDietDetails(string metric)
        {
            double value = 0;
            if (DietaryComponentList != null)
            {
                foreach (LabourDietComponent dietComponent in DietaryComponentList)
                {
                    value += dietComponent.GetTotal(metric);
                }
            }

            return value;
        }

        /// <summary>
        /// Calculates the amount consumed.
        /// </summary>
        /// <returns>The <see cref="double"/> value.</returns>
        public double GetAmountConsumed()
        {
            if (DietaryComponentList is null)
            {
                return 0;
            }
            else
            {
                return DietaryComponentList.Sum(a => a.AmountConsumed);
            }
        }

        /// <summary>
        /// Provides the details of the current intake from a specific food type.
        /// </summary>
        /// <param name="foodTypeName">Name of the food type.</param>
        /// <returns>The amount consumed.</returns>
        public double GetAmountConsumed(string foodTypeName)
        {
            if (DietaryComponentList is null)
            {
                return 0;
            }
            else
            {
                return DietaryComponentList.Where(a => a.FoodStore?.Name == foodTypeName).Sum(a => a.AmountConsumed);
            }
        }

        /// <summary>
        /// Gets or sets the amount of feed eaten during the feed to target activity processing.
        /// </summary>
        [JsonIgnore]
        public double FeedToTargetIntake { get; set; }

        /// <summary>
        /// Gets or sets the number of individuals.
        /// </summary>
        [Description("Number of individuals")]
        [Required, GreaterThanEqualValue(0)]
        public decimal Individuals { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether the person is hired labour.
        /// </summary>
        [Description("Hired labour")]
        [FilterByProperty]
        public bool IsHired { get; set; }

        /// <summary>
        /// Gets or sets the unique id of the last activity request for this labour type.
        /// </summary>
        [JsonIgnore]
        public Guid[] LastActivityRequestID { get; set; } = new Guid[2];

        /// <summary>
        /// Gets the number of days provided to the current activity.
        /// </summary>
        [JsonIgnore]
        public double[] LastActivityLabour { get; set; } = new double[2];

        /// <summary>
        /// Gets the available Labour (in days) in the current month.
        /// </summary>
        [JsonIgnore]
        [FilterByProperty]
        public double AvailableDays { get; private set; }

        /// <summary>
        /// Gets or sets the link to the current labour availability for this person.
        /// </summary>
        [JsonIgnore]
        public ILabourSpecificationItem LabourAvailability { get; set; }

        /// <summary>
        /// Gets or sets a proportion (0-1) to limit available labour. This may be from financial shortfall for hired labour.
        /// </summary>
        [JsonIgnore]
        public double AvailabilityLimiter { get; set; }

        /// <summary>
        /// Initialises a new instance of the <see cref="LabourType"/> class.
        /// </summary>
        public LabourType()
        {
        }

        /// <summary>
        /// Determines the amount of labour up to a max available for the specified Activity.
        /// </summary>
        /// <param name="activityID">Unique activity ID.</param>
        /// <param name="maxLabourAllowed">Max labour allowed.</param>
        /// <param name="takeMode">
        /// A value Logical specifying whether this is a availability check or resource take request.
        /// </param>
        /// <returns>The amount of labour currently available for the activity.</returns>
        public double LabourCurrentlyAvailableForActivity(Guid activityID, double maxLabourAllowed, bool takeMode)
        {
            int checkTakeIndex = Convert.ToInt32(takeMode);
            return Math.Min(Amount, maxLabourAllowed - ((activityID != LastActivityRequestID[checkTakeIndex]) ? 0 : LastActivityLabour[checkTakeIndex]));
        }

        /// <summary>
        /// Sets the available days for a given month.
        /// </summary>
        /// <param name="month">The month.</param>
        public void SetAvailableDays(int month)
        {
            AvailableDays = 0;
            if (LabourAvailability != null)
            {
                AvailableDays = Math.Min(30.4, LabourAvailability.GetAvailability(month - 1) * AvailabilityLimiter);
            }
        }

        /// <summary>
        /// Gets the pay rate of this individual.
        /// </summary>
        /// <returns>The pay rate.</returns>
        public double PayRate()
        {
            return (Parent as Labour).PayRate(this);
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            ageInMonths = InitialAge * 12;
        }

        #region Transactions

            /// <summary>
            /// Adds to the labour store of this type.
            /// </summary>
            /// <param name="resourceAmount">Object to add. This object can be double or contain additional information (e.g. Nitrogen) of food being added.</param>
            /// <param name="activity">Name of activity adding resource.</param>
            /// <param name="relatesToResource">Name of another resource that this transaction relates to.</param>
            /// <param name="category">The category.</param>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            if (resourceAmount.GetType().ToString() != "System.Double")
            {
                throw new Exception(String.Format("ResourceAmount object of type {0} does not support Add method in {1}", resourceAmount.GetType().ToString(), this.Name));
            }

            double amountAdded = (double)resourceAmount;

            if (amountAdded > 0)
            {
                this.AvailableDays += amountAdded;
                ReportTransaction(TransactionType.Gain, amountAdded, activity, relatesToResource, category, this);
            }
        }

        /// <summary>
        /// Adds intake to the DietaryComponents list.
        /// </summary>
        /// <param name="dietComponent">The dietComponent.</param>
        public void AddIntake(LabourDietComponent dietComponent)
        {
            DietaryComponentList ??= [];

            LabourDietComponent alreadyEaten = DietaryComponentList.Where(a => a.FoodStore != null && a.FoodStore.Name == dietComponent.FoodStore.Name).FirstOrDefault();
            if (alreadyEaten != null)
            {
                alreadyEaten.AmountConsumed += dietComponent.AmountConsumed;
            }
            else
            {
                DietaryComponentList.Add(dietComponent);
            }
        }

        /// <summary>
        /// Removes labour (days) from the store.
        /// </summary>
        /// <param name="request">Resource request class with details.</param>
        public new void RemoveFromResource(ResourceRequest request)
        {
            if (request.Required == 0)
            {
                return;
            }

            if (Individuals > 1)
            {
                throw new NotImplementedException("Cannot currently use labour transactions while using cohort-based style labour");
            }

            double amountRemoved = request.Required;
            // avoid taking too much
            amountRemoved = Math.Min(this.AvailableDays, amountRemoved);
            this.AvailableDays -= amountRemoved;
            request.Provided = amountRemoved;

            ReportTransaction(TransactionType.Loss, amountRemoved, request.ActivityModel, request.RelatesToResource, request.Category, this);
        }

        /// <summary>
        /// Sets the amount of available days for this labour type.
        /// </summary>
        /// <param name="newValue">New value to set available days to.</param>
        public new void Set(double newValue)
        {
            this.AvailableDays = newValue;
        }

        #endregion

        #region IResourceType

        /// <summary>
        /// Provides implemented Initialise method.
        /// </summary>
        public void Initialise()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Gets the current amount of labour available.
        /// </summary>
        public double Amount
        {
            get
            {
                return this.AvailableDays;
            }
        }

        #endregion
    }
}


