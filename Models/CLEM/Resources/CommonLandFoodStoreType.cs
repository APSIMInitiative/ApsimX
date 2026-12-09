using Models.CLEM.Extras;
using DocumentFormat.OpenXml.Vml.Spreadsheet;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Threading;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents a common land store associated with a GrazeFoodStoreType or AnimalFoodStoreType.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(GrazeFoodStore))]
    [ValidParent(ParentType = typeof(AnimalFoodStore))]
    [Description("This resource represents the pasture on common land")]
    [Version(1, 0, 1, "Beta build")]
    [Version(1, 0, 2, "Link to GrazeFoodStore implemented")]
    [HelpUri(@"Content/Features/Resources/AnimalFoodStore/CommonLandStoreType.htm")]
    public class CommonLandFoodStoreType : CLEMResourceTypeBase, IResourceWithTransactionType, IValidatableObject, IResourceType, IGrazeFoodStoreType
    {
        /// <summary>The resources value.</summary>
        [Link(IsOptional = true)]
        private readonly ResourcesHolder resources = null;

        /// <inheritdoc/>
        [JsonIgnore]
        public ResourceRequest CurrentGrazingRequest { get; set; } = null;

        /// <summary>Provides the linked FoodStore component.</summary>
        [NonSerialized]
        private object pasture = new();

        /// <summary>The Dry Matter Digestibility (DMD) value.</summary>
        private double dryMatterDigestibility;

        /// <inheritdoc/>
        [Description("Units (nominal)")]
        public string Units { get; set; } = "kg";

        /// <summary>
        /// Gets or sets the coefficient to convert N% to DMD%.
        /// </summary>
        [Description("Coefficient to convert N% to DMD%")]
        [Required]
        public double NToDMDCoefficient { get; set; }

        /// <summary>
        /// Gets or sets the intercept to convert N% to DMD%.
        /// </summary>
        [Description("Intercept to convert N% to DMD%")]
        [Required]
        public double NToDMDIntercept { get; set; }

        /// <summary>
        /// Gets or sets the nitrogen of common land pasture (%).
        /// </summary>
        [Description("Nitrogen of common land pasture")]
        [Required, Percentage]
        [Units("%")]
        public double Nitrogen { get; set; }

        /// <summary>
        /// Gets or sets the minimum Nitrogen %.
        /// </summary>
        [Description("Minimum Nitrogen")]
        [Required, Percentage]
        [Units("%")]
        public double MinimumNitrogen { get; set; }

        /// <summary>
        /// Gets or sets the minimum Dry Matter Digestibility.
        /// </summary>
        [Description("Minimum Dry Matter Digestibility")]
        [Required, Percentage]
        [Units("%")]
        public double MinimumDMD { get; set; }

        /// <summary>
        /// Gets or sets the name of an AnimalFoodStore or GrazeFoodStore for pasture details.
        /// </summary>
        [Description("AnimalFoodStore or GrazeFoodStore type for pasture details")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Not specified - general yards", typeof(GrazeFoodStore) } })]
        [System.ComponentModel.DefaultValue("Not specified - general yards")]
        public string PastureLink { get; set; }

        /// <summary>
        /// Gets or sets the proportional reduction of N% from linked pasture.
        /// </summary>
        [Description("Proportional reduction of N% from linked pasture")]
        [Required, Proportion]
        public double NitrogenReductionFromPasture { get; set; }

        /// <summary>
        /// Gets the amount (kg).
        /// </summary>
        [JsonIgnore]
        public static double Amount
        {
            // ToDo: this needs to be brought up to speed with the new Amounts from IResourceType and allow pending removals from grazing.
            get
            {
                // this is a virtual pool of forage outside the farm
                // it requires labour to create (cut and carry) it.
                return double.PositiveInfinity;
            }
        }

        /// <inheritdoc/>
        public double CalculateGutFill(double dmd)
        {
            throw new NotImplementedException("Cannot currently calculate GutFill for a Common Land Pasture.");
        }


        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        private void OnSimulationCommencing(object sender, EventArgs e)
        {
            // TODO: find and link pasture
            if (pasture == null)
            {
                dryMatterDigestibility = Nitrogen * NToDMDCoefficient + NToDMDIntercept;
                dryMatterDigestibility = Math.Max(MinimumDMD, dryMatterDigestibility);
            }
        }

        /// <summary>An event handler responding to <c>CLEMPastureReady</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMPastureReady")]
        private void ONCLEMPastureReady(object sender, EventArgs e)
        {
            if (pasture != null)
            {
                // using linked pasture so get details from pasture for timestep
                switch (pasture.GetType().ToString())
                {
                    case "AnimalFoodStoreType":
                        Nitrogen = (pasture as AnimalFoodStoreType).NitrogenPercent;
                        Nitrogen *= NitrogenReductionFromPasture;
                        Nitrogen = Math.Max(MinimumNitrogen, Nitrogen);
                        // calculate DMD from N%
                        dryMatterDigestibility = Nitrogen * NToDMDCoefficient + NToDMDIntercept;
                        dryMatterDigestibility = Math.Max(MinimumDMD, dryMatterDigestibility);
                        break;
                    case "GrazeFoodStoreType":
                        Nitrogen = (pasture as GrazeFoodStoreType).NitrogenPercent;
                        Nitrogen *= NitrogenReductionFromPasture;
                        Nitrogen = Math.Max(MinimumNitrogen, Nitrogen);
                        // calculate DMD from N%
                        dryMatterDigestibility = Nitrogen * NToDMDCoefficient + NToDMDIntercept;
                        dryMatterDigestibility = Math.Max(MinimumDMD, dryMatterDigestibility);
                        break;
                    default:
                        break;
                }
            }
        }

        /// <summary>
        /// Ecological indicators have been calculated.
        /// </summary>
        public event EventHandler EcologicalIndicatorsCalculated;

        /// <summary>
        /// Provides ecological indicators calculated.
        /// </summary>
        /// <param name="e">The e.</param>
        protected virtual void OnEcologicalIndicatorsCalculated(EventArgs e)
        {
            EcologicalIndicatorsCalculated?.Invoke(this, e);
            CurrentEcologicalIndicators.Reset();
        }

        /// <summary>
        /// Gets or sets the ecological indicators of this pasture.
        /// </summary>
        [JsonIgnore]
        public EcologicalIndicators CurrentEcologicalIndicators { get; set; }

        /// <inheritdoc/>
        public double KilogramsPerHa => throw new NotImplementedException();

        /// <inheritdoc/>
        public double TonnesPerHectareStartOfTimeStep { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        /// <summary>
        /// Gets or sets the collection of digestible pasture pool groups available as food resources.
        /// </summary>
        public IEnumerable<FoodResourceStore> DigestiblePasturePoolGroups { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Structure.FindChildren<Transmutation>().Any())
            {
                string[] memberNames = ["Transmutations"];
                yield return new ValidationResult("Transmutations are not available for the CommonLandFoodStoreType (" + this.Name + ")", memberNames);
            }

            pasture = new object();

            // check that either a AnimalFoodStoreType or a GrazeFoodStoreType can be found if link required.
            if (PastureLink != null && !PastureLink.StartsWith("Not specified"))
            {
                // check animalFoodStoreType
                pasture = resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, PastureLink, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop);
                if (pasture == null)
                {
                    string[] memberNames = ["Pasture link"];
                    yield return new ValidationResult("A link to an animal food store or graze food store type must be supplied to link to common land (" + this.Name + ")", memberNames);
                }
            }

            if (PastureLink != null && PastureLink.StartsWith("Not specified"))
            {
                // no link so need to ensure values are all supplied.
                List<string> missing = [];
                if (NToDMDCoefficient == 0)
                    missing.Add("NToDMDCoefficient");

                if (NToDMDIntercept == 0)
                {
                    missing.Add("NToDMDIntercept");
                }

                if (missing.Count > 0)
                {
                    foreach (var item in missing)
                    {
                        string[] memberNames = [item];
                        yield return new ValidationResult("The common land [r=" + this.Name + "] requires [o=" + item + "] as it is not linked to an on-farm pasture", memberNames);
                    }
                }
            }
        }
        #endregion

        #region transactions

        /// <inheritdoc/>
        public new void AddToResource(object resourceAmount, CLEMModel activity, string relatesToResource, string category)
        {
            // expecting a GrazeFoodStoreResource (PastureManage) or FoodResourcePacket (CropManage)
            if (!(resourceAmount.GetType() == typeof(GrazeFoodStorePool) || resourceAmount.GetType() != typeof(FoodResourcePacket)))
                throw new Exception(String.Format("ResourceAmount object of type {0} is not supported in Add method in {1}", resourceAmount.GetType().ToString(), this.Name));

            GrazeFoodStorePool pool;
            if (resourceAmount.GetType() == typeof(GrazeFoodStorePool))
                pool = resourceAmount as GrazeFoodStorePool;
            else
            {
                FoodResourcePacket packet = resourceAmount as FoodResourcePacket;
                pool = new(packet.Amount, null)
                {
                    NitrogenPercent = packet.NitrogenPercent,
                    DryMatterDigestibility = packet.DryMatterDigestibility
                };
            }

            if (pool.Amount > 0)
            {
                ReportTransaction(TransactionType.Gain, pool.Amount, activity, relatesToResource, category, this);
            }
        }

        /// <inheritdoc/>
        public void Remove(ResourceRequest request)
        {
            // grazing or feeding from store treated the same way
            // grazing does not access pools by breed but gets all it needs of this quality common pasture
            // common pasture quality can be linked to a real pasture or foodstore and this has already been done.

            FoodResourcePacket additionalDetails = new(request.Required)
            {
                NitrogenPercent = this.Nitrogen,
                DryMatterDigestibility = this.dryMatterDigestibility,
            };
            request.AdditionalDetails = additionalDetails;

            // other non grazing activities requesting common land pasture
            request.Provided = request.Required;

            ReportTransaction(TransactionType.Loss, request.Provided, request.ActivityModel, request.RelatesToResource, request.Category, this);
        }

        /// <inheritdoc/>
        public new void Set(double newAmount)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public void SetCurrentBiomass()
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public static void ApplyDailyIntakeReduction(double _)
        {
        }

        /// <inheritdoc/>
        public List<FoodResourceStore> GenerateIntakeGroups(int numberOfTimesteps, int greenAge = -1, int dmdStep = 10)
        {
            throw new NotImplementedException();
        }

        /// <inheritdoc/>
        public void DecreasePendingByStore(ResourceRequest request, FoodResourceStore store, double amount)
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}


