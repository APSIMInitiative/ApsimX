using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters relating specifically to RuminantActivityGrow for a ruminant type.
    /// </summary>
    /// <remarks>
    /// Default values for properties represent the _Bos taurus_ cattle breed.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("Ruminant growth parameters specific to RuminantActivityGrow")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrow.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersGrow: CLEMModel, ISubParameters, ICloneable
    {
        /// <summary>
        /// Gets or sets the base annual mortality rate.
        /// </summary>
        [Category("Farm:Summary", "Survival")]
        [Description("Base annual mortality rate")]
        [Required, Proportion]
        [Units("animals/year")]
        public double MortalityBase { get; set; } = 0.03;

        /// <summary>
        /// Gets the daily base mortality rate.
        /// </summary>
        public double MortalityBaseDaily { get { return MortalityBase / 365.0; } }

        /// <summary>
        /// Gets or sets the intercept #1 for energy needed per kg empty body gain.
        /// </summary>
        /// <remarks>
        /// (a, see p37 Table 1.11 Nutrient Requirements of domesticated ruminants).
        /// </remarks>
        [Category("Breed", "Growth")]
        [Description("Energy per kg empty body gain intercept #1")]
        [Required, GreaterThanValue(0)]
        public double GrowthEnergyIntercept1 { get; set; } = 6.7;

        /// <summary>
        /// Gets or sets the intercept #2 for energy needed per kg empty body gain.
        /// </summary>
        /// <remarks>
        /// (b, see p37 Table 1.11 Nutrient Requirements of domesticated ruminants).
        /// </remarks>
        [Category("Breed", "Growth")]
        [Description("Energy per kg empty body gain intercept #2")]
        [Required, GreaterThanValue(0)]
        public double GrowthEnergyIntercept2 { get; set; } = 20.3;

        /// <summary>
        /// Gets or sets the slope on MD/GE for calculating maintenance efficiency (kmaint, km).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Slope for calculating maintenance efficiency coefficient")]
        [Required, GreaterThanValue(0)]
        public double EMaintEfficiencyCoefficient { get; set; } = 0.368;
        
        /// <summary>
        /// Gets or sets the intercept for calculating maintenance efficiency (kmaint, km).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Intercept for calculating maintenance efficiency coefficient")]
        [Required, GreaterThanValue(0)]
        public double EMaintEfficiencyIntercept { get; set; } = 0.503;
        
        /// <summary>
        /// Gets or sets the slope on MD/GE for calculating growth efficiency (kgain, kg).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Slope for calculating growth efficiency coefficient")]
        [Required, GreaterThanValue(0)]
        public double EGrowthEfficiencyCoefficient { get; set; } = 1.16;
        
        /// <summary>
        /// Gets or sets the intercept for calculating growth efficiency (kgain, kg).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Intercept for calculating growth efficiency coefficient")]
        [Required]
        public double EGrowthEfficiencyIntercept { get; set; } = -0.308;
        
        /// <summary>
        /// Gets or sets the slope on MD/GE for calculating lactation efficiency (klact, kl).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Slope for calculating lactation efficiency coefficient")]
        [Required, GreaterThanValue(0)]
        public double ELactationEfficiencyCoefficient { get; set; } = 0.35;
        
        /// <summary>
        /// Gets or sets the intercept for calculating lactation efficiency (klact, kl).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Intercept for calculating lactation efficiency coefficient")]
        [Required, GreaterThanValue(0)]
        public double ELactationEfficiencyIntercept { get; set; } = 0.42;
        
        /// <summary>
        /// Gets or sets the exponent on age for maintenance.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Energy maintenance exponent")]
        [Required, GreaterThanValue(0)]
        public double EMaintExponent { get; set; } = 8.2E-05;

        /// <summary>
        /// Gets or sets the visceral Energy Adjustment on MEI for Maintenance (intercept).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Intercept for calculating maintenance energy")]
        [Required, GreaterThanValue(0)]
        public double EMaintIntercept { get; set; } = 0.09;

        /// <summary>
        /// Gets or sets the basal metabolic rate for calculating maintenance (coefficient).
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Coefficient for calculating maintenance energy")]
        [Required, GreaterThanValue(0)]
        [Units("MJ/kg LWT^0.75")]
        public double EMaintCoefficient { get; set; } = 0.26;
        
        /// <summary>
        /// Gets or sets the maximum age for energy maintenance calculation.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Maximum age for energy maintenance calculation")]
        [Units("days")]
        public AgeSpecifier EnergyMaintenanceMaximumAge { get; set; } = new int[] { 6, 0, 0 };

        /// <summary>
        /// Gets or sets the breed factor for maintenence energy.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Breed factor for maintenence energy")]
        [Required, GreaterThanValue(0)]
        public double Kme { get; set; } = 1.2;

        /// <summary>
        /// Gets or sets the growth efficiency term.
        /// </summary>
        [Category("Breed", "Growth")]
        [Description("Growth efficiency term")]
        [Required, GreaterThanValue(0)]
        public double GrowthEfficiency { get; set; } = 1.0;

        /// <summary>
        /// Gets or sets the intake coefficient relative to live weight.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Intake coefficient relative to live weight")]
        [Required, GreaterThanValue(0)]
        [Units("/kg LWT")]
        public double IntakeCoefficient { get; set; } = 0.02425;

        /// <summary>
        /// Gets or sets the intake intercept relative to standard reference weight (SRW).
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Intake intercept relative to SRW")]
        [Required, GreaterThanValue(0)]
        [Units("/kg SRW")]
        public double IntakeIntercept { get; set; } = 1.7;

        /// <summary>
        /// Gets or sets the protein requirement coefficient.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Protein requirement coefficient")]
        [Required, GreaterThanValue(0)]
        [Units("g/kg feed")]
        public double ProteinCoefficient { get; set; } = 130;

        /// <summary>
        /// Gets or sets the protein degradability term.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Protein degradability term")]
        [Required, GreaterThanValue(0)]
        public double ProteinDegradability { get; set; } = 0.9;

        /// <summary>
        /// Gets or sets the coefficient of juvenile milk intake.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Coefficient of juvenile milk intake")]
        [Required, GreaterThanValue(0)]
        [Units("/kg LWT")]
        public double MilkIntakeCoefficient { get; set; } = 0.1206;
        
        /// <summary>
        /// Gets or sets the intercept of juvenile milk intake.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Intercept of juvenile milk intake")]
        [Required, GreaterThanValue(0)]
        [Units("kg/day")]
        public double MilkIntakeIntercept { get; set; } = 3.8146;
        
        /// <summary>
        /// Gets or sets the maximum juvenile milk intake.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Maximum juvenile milk intake")]
        [Required, GreaterThanValue(0)]
        [Units("kg/day")]
        public double MilkIntakeMaximum { get; set; } = 20;
        
        /// <summary>
        /// Gets or sets the milk as proportion of LWT for fodder substitution.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Milk as proportion of LWT for fodder substitution")]
        [Required, Proportion]
        [Units("proportion of LWT")]
        public double MilkLWTFodderSubstitutionProportion { get; set; } = 0.2;
        
        /// <summary>
        /// Gets or sets the max juvenile (suckling) intake as proportion of LWT.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Max juvenile (suckling) intake as proportion of LWT")]
        [Required, GreaterThanValue(0)]
        [Units("proportion of LWT")]
        public double MaxJuvenileIntake { get; set; } = 0.03;
        
        /// <summary>
        /// Gets or sets the proportional discount to intake due to milk intake.
        /// </summary>
        [Category("Breed", "Diet")]
        [Description("Proportional discount to intake due to milk intake")]
        [Required, Proportion]
        [Units("proportion")]
        public double ProportionalDiscountDueToMilk { get; set; } = 0.3;

        /// <summary>
        /// Gets or sets the wool coefficient.
        /// </summary>
        [Category("Breed", "Products")]
        [Description("Wool coefficient")]
        [Required]
        public double WoolCoefficient { get; set; } = 0;

        /// <summary>
        /// Gets or sets the cashmere coefficient.
        /// </summary>
        [Category("Breed", "Products")]
        [Description("Cashmere coefficient")]
        [Required]
        public double CashmereCoefficient { get; set; } = 0;

        /// <summary>
        /// Gets or sets the lactating Potential intake modifier Coefficient A.
        /// </summary>
        [Category("Breed", "Lactation")]
        [Description("Lactating potential intake modifier coefficient A")]
        [Required, GreaterThanValue(0)]
        public double LactatingPotentialModifierConstantA { get; set; } = 0.32;
        
        /// <summary>
        /// Gets or sets the lactating Potential intake modifier Coefficient B.
        /// </summary>
        [Category("Breed", "Lactation")]
        [Description("Lactating potential intake modifier coefficient B")]
        [Required, GreaterThanValue(0)]
        public double LactatingPotentialModifierConstantB { get; set; } = 61;
        
        /// <summary>
        /// Gets or sets the lactating Potential intake modifier Coefficient C.
        /// </summary>
        [Category("Breed", "Lactation")]
        [Description("Lactating potential intake modifier coefficient C")]
        [Required, GreaterThanValue(0)]
        public double LactatingPotentialModifierConstantC { get; set; } = 1.7;

        /// <summary>
        /// Provides create a copy of the class.
        /// </summary>
        /// <returns>A new RuminantParametersGrow.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            RuminantParametersGrow clonedParameters = new()
            {
                CashmereCoefficient = CashmereCoefficient,
                EGrowthEfficiencyCoefficient = EGrowthEfficiencyCoefficient,
                EGrowthEfficiencyIntercept = EGrowthEfficiencyIntercept,
                ELactationEfficiencyCoefficient = ELactationEfficiencyCoefficient,
                ELactationEfficiencyIntercept = ELactationEfficiencyIntercept,
                EMaintCoefficient = EMaintCoefficient,
                EMaintEfficiencyCoefficient = EMaintEfficiencyCoefficient,
                EMaintEfficiencyIntercept = EMaintEfficiencyIntercept,
                EMaintExponent = EMaintExponent,
                EMaintIntercept = EMaintIntercept,
                EnergyMaintenanceMaximumAge = EnergyMaintenanceMaximumAge.Clone() as AgeSpecifier,
                GrowthEfficiency = GrowthEfficiency,
                GrowthEnergyIntercept1 = GrowthEnergyIntercept1,
                GrowthEnergyIntercept2 = GrowthEnergyIntercept2,
                IntakeCoefficient = IntakeCoefficient,
                IntakeIntercept = IntakeIntercept,
                //MaximumSizeOfIndividual = MaximumSizeOfIndividual,
                MaxJuvenileIntake = MaxJuvenileIntake,
                MilkIntakeCoefficient = MilkIntakeCoefficient,
                MilkIntakeIntercept = MilkIntakeIntercept,
                MilkIntakeMaximum = MilkIntakeMaximum,
                MilkLWTFodderSubstitutionProportion = MilkLWTFodderSubstitutionProportion,
                MortalityBase = MortalityBase,
                Kme = Kme,
                LactatingPotentialModifierConstantA = LactatingPotentialModifierConstantA,
                LactatingPotentialModifierConstantB = LactatingPotentialModifierConstantB,
                LactatingPotentialModifierConstantC = LactatingPotentialModifierConstantC,
                ProportionalDiscountDueToMilk = ProportionalDiscountDueToMilk,
                ProteinCoefficient = ProteinCoefficient,
                ProteinDegradability = ProteinDegradability,
                WoolCoefficient = WoolCoefficient,
            };
            return clonedParameters;
        }
    }
}
