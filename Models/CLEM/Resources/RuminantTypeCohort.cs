using APSIM.Numerics;
using DocumentFormat.OpenXml.Bibliography;
using Models.CLEM.Activities;
using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace Models.CLEM.Resources
{

    /// <summary>
    /// Represents a cohort of individual ruminants.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantInitialCohorts))]
    [ValidParent(ParentType = typeof(SpecifyRuminant))]
    [Description("Cohort component for specifying an individual during simulation or initalising the herd at the start")]
    [Version(1, 0, 3, "Includes set previous conception specification")]
    [Version(1, 0, 2, "Includes attribute specification")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantInitialCohort.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGeneral)], associationStyles: [ModelAssociationStyle.DescendentOfRuminantType])]
    public class RuminantTypeCohort : CLEMModel, IValidatableObject
    {
        /// <summary>The set previous conception value.</summary>
        private SetPreviousConception setPreviousConception = null;
        
        /// <summary>The ruminant herd component.</summary>
        [Link]
        private readonly RuminantHerd ruminantHerd = null;
        
        /// <summary>The resources holder component.</summary>
        [Link]
        private readonly ResourcesHolder resources = null;

        /// <summary>
        /// Gets the associated Ruminant Herd.
        /// </summary>
        public RuminantHerd AssociatedHerd { get { return ruminantHerd; } }

        /// <summary>
        /// Gets or sets a value specifying the sex.
        /// </summary>
        [Description("Sex")]
        [Required]
        public Sex Sex { get; set; }

        /// <summary>
        /// Gets or sets the age of the cohort.
        /// </summary>
        [Description("Age")]
        public AgeSpecifier AgeDetails { get; set; } = new int[] { 0, 12, 0 };

        /// <summary>
        /// Gets or sets the standard deviation of starting age.
        /// </summary>
        /// <remarks>
        /// Use 0 to use age specified only.
        /// </remarks>
        [Description("Standard deviation of age (0 Age only)")]
        [Required, GreaterThanEqualValue(0)]
        public double AgeSD { get; set; }

        /// <summary>
        /// Gets the age in days.
        /// </summary>
        [JsonIgnore]
        public int Age 
        {
            get
            {
                if ((AgeDetails?.Parts??null) is not null)
                    return AgeDetails.InDays;
                return 0;
            }
        }

        /// <summary>
        /// Gets or sets the number of individuals.
        /// </summary>
        [Description("Number of individuals")]
        [Required, GreaterThanEqualValue(0)]
        [Core.Display(VisibleCallback = "DisplayNumber")]
        public double Number { get; set; } = 1;

        /// <summary>
        /// Gets or sets the live weight.
        /// </summary>
        [Description("Live weight (kg)")]
        [Units("kg")]
        [Required, GreaterThanEqualValue(0)]
        public double Weight { get; set; }

        /// <summary>
        /// Gets or sets the standard deviation of live weight.
        /// </summary>
        /// <remarks>
        /// Use 0 to use live weight only.
        /// </remarks>
        [Description("Standard deviation of weight (0 weight only)")]
        [Required, GreaterThanEqualValue(0)]
        public double WeightSD { get; set; }

        /// <summary>
        /// Gets or sets a value specifying the style of calculating the initial fat and protein mass of the individual.
        /// </summary>
        [Description("Style of assigning initial fat and protein")]
        [Required, GreaterThanEqualValue(0)]
        public InitialiseFatProteinAssignmentStyle InitialFatProteinStyle { get; set; } = InitialiseFatProteinAssignmentStyle.NotProvided;

        /// <summary>
        /// Gets or sets the values to use in initialising initial fat and protein mass.
        /// </summary>
        /// <remarks>
        /// Fat, muscle protein, visceral protein (optional).
        /// </remarks>
        [Description("Values for assigning initial fat and protein")]
        public double[] InitialFatProteinValues { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether the individuals are suckling.
        /// </summary>
        [Description("Still suckling")]
        [Required]
        public bool Suckling { get; set; } = false;

        /// <summary>
        /// Gets or sets a value specifying whether the individuals are breeding sires.
        /// </summary>
        [Description("Breeding sire?")]
        [Required]
        public bool Sire { get; set; } = false;

        /// <summary>
        /// Gets a value indicating whether this cohort belongs to an initial cohorts list.
        /// </summary>
        public bool DisplayNumber { get { return Parent is RuminantInitialCohorts; } }

        /// <summary>
        /// Gets or sets the proportion of fleece to include at creation.
        /// </summary>
        [Description("Proportion of size adjusted standard fleece weight present")]
        [Required, Proportion]
        public double ProportionFleecePresent { get; set; }

        /// <summary>
        /// Gets or sets the managed pasture in which to place individuals when created.
        /// </summary>
        [Description("Pasture to place on")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetResourcesAvailableByName", ValuesArgs = new object[] { new object[] { "Not specified", typeof(GrazeFoodStore) } })]
        public string ManagedPastureName { get; set; } = "Not specified";

        /// <summary>
        /// Gets or sets the managed pasture component where individals are placed.
        /// </summary>
        public GrazeFoodStoreType ManagedPasture { get; set; }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnCLEMInitialiseWeight(object sender, EventArgs e)
        {
            // if weight = 0 then calculate weight from ruminant based on normalised weight for age
            if (Weight == 0)
            {
                RuminantType parentRum = this.Node.FindParent<RuminantType>(recurse: true);
                if (parentRum is null)
                    return;

                Ruminant ruminant;
                if (Sex == Sex.Female)
                    ruminant = new RuminantFemale(new DateTime(1900, 1, 1), parentRum.Parameters, Age, 0, 0, this);
                else
                    ruminant = new RuminantMale(new DateTime(1900, 1, 1), parentRum.Parameters, Age, 0, 0, this);

                Weight = ruminant.Weight.NormalisedForAge;
            }
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseResource")]
        private void OnCLEMInitialiseResource(object sender, EventArgs e)
        {
            setPreviousConception = Structure.FindChild<SetPreviousConception>();

            if (ManagedPastureName is not null && ManagedPastureName != "" && ManagedPastureName.StartsWith("Not specified") == false)
            {
                ManagedPasture = resources.FindResourceType<ResourceBaseWithTransactions, IResourceType>(this, ManagedPastureName, OnMissingResourceActionTypes.ReportErrorAndStop, OnMissingResourceActionTypes.ReportErrorAndStop) as GrazeFoodStoreType;
            }
        }

        /// <summary>
        /// Creates the individual ruminants using the cohort details.
        /// </summary>
        /// <param name="initialAttributes">The initial attributes found from parent.</param>
        /// <param name="date">The date these individuals are created.</param>
        /// <param name="ruminantType">The breed parameters if overwritten.</param>
        /// <returns>List of ruminants.</returns>
        public List<Ruminant> CreateIndividuals(List<ISetAttribute> initialAttributes, DateTime date, RuminantType ruminantType = null)
        {
            List<ISetAttribute> localAttributes = [];
            // add any whole herd attributes
            if (initialAttributes != null)
                localAttributes.AddRange(initialAttributes);
            // Add any attributes defined at the cohort level
            localAttributes.AddRange([.. Structure.FindChildren<ISetAttribute>()]);

            return CreateIndividuals(Convert.ToInt32(this.Number, CultureInfo.InvariantCulture), localAttributes, date, ruminantType);
        }

        /// <summary>
        /// Creates the individual ruminants using the cohort details and assigning unique ids.
        /// </summary>
        /// <param name="number">The number of individuals to create.</param>
        /// <param name="initialAttributes">The initial attributes found from parent and this cohort.</param>
        /// <param name="date">The date these individuals are created.</param>
        /// <param name="ruminantType">The breed parameters if overwritten.</param>
        /// <param name="getUniqueID">
        /// A value specifying if a unique id is assigned. Not needed when added to purchase list.
        /// </param>
        /// <returns>List of ruminants.</returns>
        public List<Ruminant> CreateIndividuals(int number, List<ISetAttribute> initialAttributes, DateTime date, RuminantType ruminantType = null, bool getUniqueID = true)
        {
            if (number <= 0) 
                return [];

            List<Ruminant> individuals = [];
            initialAttributes ??= [];
            setPreviousConception = Structure.FindChild<SetPreviousConception>();

            RuminantType parent = ruminantType;
            parent ??= Structure.FindParent<RuminantType>(recurse: true);

            for (int i = 1; i <= number; i++)
            {
                double weight = GetWeightFromNormalDistribution(Weight, WeightSD);
                int age = Convert.ToInt32(Math.Round(GetWeightFromNormalDistribution(Age, AgeSD)));

                int? id = (getUniqueID)? ruminantHerd.NextUniqueID : null;
                Ruminant newIndividual = Ruminant.Create(Sex, date, parent.Parameters, age, weight, id, this, initialAttributes, setPreviousConception);
                // set location if specified by a managed pasture 
                if (ManagedPasture is not null)
                {
                    newIndividual.Location = ManagedPasture.Name;
                }
                else
                {
                    if (this.Parent is RuminantInitialCohorts initCohorts && initCohorts.NameOfManagedPastureForLocation != "")
                    {
                        newIndividual.Location = initCohorts.NameOfManagedPastureForLocation;
                    }
                }
                individuals.Add(newIndividual);
            }

            // add any mandatory attributes to the list on the ruminant type
            foreach (var mattrib in initialAttributes.Where(a => a.Mandatory))
                parent.AddMandatoryAttribute(mattrib.AttributeName);

            return individuals;
        }

        /// <summary>Selects a weight from a normal distribution.</summary>
        /// <param name="mean">The mean weight.</param>
        /// <param name="sd">The standard deviation.</param>
        /// <returns>A weight to use.</returns>
        private double GetWeightFromNormalDistribution(double mean, double sd)
        {
            if (sd == 0)
                return mean;    
            // if weight is 0 then the normalised weight will be applied in Ruminant constructor.
            double u1 = RandomNumberGenerator.Generator.NextDouble();
            double u2 = RandomNumberGenerator.Generator.NextDouble();
            double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                            Math.Sin(2.0 * Math.PI * u2);
            double result = mean + sd * randStdNormal;
            if (MathUtilities.IsNegative(result))
            {
                string warn = $"A negative initial weight was calculated for [r={NameWithParent}] given mean [{mean}] and sd [{sd}]. Mean weight was used.";
                Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
                return mean;

            }
            return result;
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Age == 0)
                yield return new ValidationResult($"New born individuals [Age = 0] are not permitted in initial herd for [r={NameWithParent}]", ["AgeDetails"]);

            string[] valueLabels = ["Fat", "Muscle protein", "Visceral protein"];
            if (ruminantHerd.RuminantGrowActivity.IncludeFatAndProtein == false)
                yield break; 

            if(InitialFatProteinStyle == InitialiseFatProteinAssignmentStyle.NotProvided)
            {
                yield return new ValidationResult($"Initial fat and protein values are required in all [r=RuminantTypeCohort] for the specified ruminant growth model.{Environment.NewLine}Set the Style of assigning initial fat and protein in all [r=Cohorts] of [r=InitialCohortList] and [SpecifyRuminant] components.", ["InitialFatProteinValues"]);
            }

            if (InitialFatProteinValues is null)
            {
                if (InitialFatProteinStyle == InitialiseFatProteinAssignmentStyle.EstimateFromRelativeCondition)
                    yield break;
                yield return new ValidationResult("Initial fat and protein values are required in all [r=RuminantTypeCohort] for the specified ruminant growth model", ["InitialFatProteinValues"]);
                yield break;
            }

            int entries;
            if (ruminantHerd.RuminantGrowActivity.IncludeVisceralProteinMass)
            {
                entries = 3;
            }
            else
            {
                entries = 2;
                if ((InitialFatProteinValues?.Length??0) == 2)
                {
                    valueLabels[1] = "Protein";
                }
            }

            if (InitialFatProteinValues is not null && InitialFatProteinValues.Length < entries)
            {
                yield return new ValidationResult($"Insufficient values provided for initial fat and protein mass. {entries} values are required for specified ruminant growth model", ["InitialFatProteinValues"]);
            }

            // if proportion check all values are 0-1
            if (InitialFatProteinStyle == InitialiseFatProteinAssignmentStyle.ProportionOfEmptyBodyMass)
            {
                for(int i = 0; i < InitialFatProteinValues.Length; i++)
                {
                    if (InitialFatProteinValues[i] < 0 | InitialFatProteinValues[i] > 1)
                    {
                        yield return new ValidationResult($"Value for initial [{valueLabels[i]}] proportion of empty body weight must be between 0 and 1", ["InitialFatProteinValues"]);
                    }
                }
            }
            // ToDo check that fleece prop hasn't been set when no wool growth included.
        }

        #endregion

    }
}






