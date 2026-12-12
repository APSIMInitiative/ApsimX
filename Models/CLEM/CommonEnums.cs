using Docker.DotNet.Models;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Office2013.Drawing.ChartStyle;
using Models.Core;

namespace Models.CLEM
{
    /// <summary>
    /// Represents status of an activity.
    /// </summary>
    public enum ActivityStatus
    {
        /// <summary>
        /// Performed with all resources available.
        /// </summary>
        Success,
        /// <summary>
        /// Performed with partial resources available.
        /// </summary>
        Partial,
        /// <summary>
        /// Insufficient resources so activity ignored.
        /// </summary>
        Ignored,
        /// <summary>
        /// Insufficient resources so simulation stopped.
        /// </summary>
        Critical,
        /// <summary>
        /// Indicates a timer occurred successfully.
        /// </summary>
        Timer,
        /// <summary>
        /// Indicates a calculation event occurred.
        /// </summary>
        Calculation,
        /// <summary>
        /// Indicates activity occurred but was not needed.
        /// </summary>
        NotNeeded,
        /// <summary>
        /// Indicates activity caused a warning while being performed.
        /// </summary>
        Warning,
        /// <summary>
        /// Indicates activity was a place holder or parent activity.
        /// </summary>
        NoTask,
        /// <summary>
        /// Insufficient resources so activity skipped.
        /// </summary>
        Skipped,
    }

    /// <summary>
    /// Represents the style of allocating resources for an activity.
    /// </summary>
    public enum ResourceAllocationStyle
    {
        /// <summary>
        /// Automatically perform in CLEMGetResourcesRequired.
        /// </summary>
        Automatic,
        /// <summary>
        /// Manually perform in activity code.
        /// </summary>
        Manual,
        /// <summary>
        /// Controlled by parent activity.
        /// </summary>
        ByParent,
    }

    /// <summary>
    /// Represents crop store style.
    /// </summary>
    public enum StoresForCrops
    {
        /// <summary>
        /// Food Store for Humans.
        /// </summary>
        HumanFoodStore,
        /// <summary>
        /// Food Store for Animals.
        /// </summary>
        AnimalFoodStore,
        /// <summary>
        /// Store for forage/pasture crops.
        /// </summary>
        GrazeFoodStore,
        /// <summary>
        /// Store for inedible crop products.
        /// </summary>
        ProductStore,
    }

    /// <summary>
    /// Represents reasons for a change in herd from an individual ruminant.
    /// </summary>
    public enum HerdChangeReason
    {
        /// <summary>
        /// This individual remains in herd.
        /// </summary>
        None,
        /// <summary>
        /// Individual died due to loss of weight.
        /// </summary>
        DiedUnderweight,
        /// <summary>
        /// Individual died due to mortality rate.
        /// </summary>
        DiedMortality,
        /// <summary>
        /// Individual born.
        /// </summary>
        Born,
        /// <summary>
        /// Individual sold as marked for sale.
        /// </summary>
        MarkedSale,
        /// <summary>
        /// Trade individual sold by weight/age.
        /// </summary>
        TradeSale,
        /// <summary>
        /// Dry breeder sold.
        /// </summary>
        DryBreederSale,
        /// <summary>
        /// Excess breeder sold.
        /// </summary>
        ExcessBreederSale,
        /// <summary>
        /// Excess heifer sold.
        /// </summary>
        ExcessPreBreederSale,
        /// <summary>
        /// Excess sire sold.
        /// </summary>
        ExcessSireSale,
        /// <summary>
        /// Individual reached maximum age and sold.
        /// </summary>
        MaxAgeSale,
        /// <summary>
        /// Individual reached sale weight or age.
        /// </summary>
        AgeWeightSale,
        /// <summary>
        /// Trade individual purchased.
        /// </summary>
        TradePurchase,
        /// <summary>
        /// Breeder purchased.
        /// </summary>
        BreederPurchase,
        /// <summary>
        /// Breeding sire purchased.
        /// </summary>
        SirePurchase,
        /// <summary>
        /// Individual consumed by household.
        /// </summary>
        Consumed,
        /// <summary>
        /// Destocking sale.
        /// </summary>
        DestockSale,
        /// <summary>
        /// Restocking purchase.
        /// </summary>
        RestockPurchase,
        /// <summary>
        /// Initial herd.
        /// </summary>
        InitialHerd,
        /// <summary>
        /// Fill initial herd to management levels.
        /// </summary>
        FillInitialHerd,
        /// <summary>
        /// Reduce initial herd to management levels.
        /// </summary>
        ReduceInitialHerd,
        /// <summary>
        /// Sale of weaner.
        /// </summary>
        WeanerSale,
        /// <summary>
        /// Died from dystocia.
        /// </summary>
        DiedDystocia,
        /// <summary>
        /// Died from toxaemia.
        /// </summary>
        DiedToxaemia
    }

    /// <summary>
    /// Represents animal pricing style.
    /// </summary>
    public enum PricingStyleType
    {
        /// <summary>
        /// Value per head.
        /// </summary>
        perHead,
        /// <summary>
        /// Value per kg live weight.
        /// </summary>
        perKg,
        /// <summary>
        /// Value per adult equivalent.
        /// </summary>
        perAE,
    }

    /// <summary>
    /// Represents animal purchase or sale price style.
    /// </summary>
    public enum PurchaseOrSalePricingStyleType
    {
        /// <summary>
        /// Both purchase and sale price.
        /// </summary>
        Both,
        /// <summary>
        /// Purchase price.
        /// </summary>
        Purchase,
        /// <summary>
        /// Sale price.
        /// </summary>
        Sale
    }

    /// <summary>
    /// Represents labour limit type calculation type.
    /// </summary>
    public enum LabourLimitType
    {
        /// <summary>
        /// Represents a rate or fixed days per units specified.
        /// </summary>
        AsRatePerUnitsAllowed,
        /// <summary>
        /// Relates to the total days allowed.
        /// </summary>
        AsTotalDaysAllowed,
        /// <summary>
        /// As proportion of the days required.
        /// </summary>
        ProportionOfDaysRequired
    }

    /// <summary>
    /// Represents the style to calculate hired labour payment.
    /// </summary>
    public enum PayHiredLabourCalculationStyle
    {
        /// <summary>
        /// Use labour available in LabourAvailability for all hired labour.
        /// </summary>
        ByAvailableLabour,
        /// <summary>
        /// Use the hired labour used in time step.
        /// </summary>
        ByLabourUsedInTimeStep
    }

    /// <summary>
    /// Represents ruminant feeding styles.
    /// </summary>
    public enum RuminantFeedActivityTypes
    {
        /// <summary>
        /// A specified amount fed daily to all individuals.
        /// </summary>
        SpecifiedDailyAmount,
        /// <summary>
        /// A specified amount fed daily to each individual.
        /// </summary>
        SpecifiedDailyAmountPerIndividual,
        /// <summary>
        /// The proportion of animal live weight.
        /// </summary>
        ProportionOfWeight,
        /// <summary>
        /// The proportion of potential intake.
        /// </summary>
        ProportionOfPotentialIntake,
        /// <summary>
        /// The proportion of remaining amount required.
        /// </summary>
        ProportionOfRemainingIntakeRequired,
        /// <summary>
        /// A proportion of the feed pool available.
        /// </summary>
        ProportionOfFeedAvailable
    }

    /// <summary>
    /// Represents other animals feeding styles.
    /// </summary>
    public enum OtherAnimalsFeedActivityTypes
    {
        /// <summary>
        /// A specified amount daily to all individuals.
        /// </summary>
        SpecifiedDailyAmount,
        /// <summary>
        /// A specified amount daily to each individual.
        /// </summary>
        SpecifiedDailyAmountPerIndividual,
        /// <summary>
        /// The proportion of animal weight in selected months.
        /// </summary>
        ProportionOfWeight,
    }

    /// <summary>
    /// Represents human (labour) feeding styles.
    /// </summary>
    public enum LabourFeedActivityTypes
    {
        /// <summary>
        /// Feed specified amount daily to each individual.
        /// </summary>
        SpecifiedDailyAmountPerIndividual,
        /// <summary>
        /// Feed specified amount daily per AE.
        /// </summary>
        SpecifiedDailyAmountPerAE,
    }

    /// <summary>
    /// Represents possible actions when only partial resources requested are available.
    /// </summary>
    public enum OnPartialResourcesAvailableActionTypes
    {
        /// <summary>
        /// Report error and stop simulation.
        /// </summary>
        ReportErrorAndStop,
        /// <summary>
        /// Do not perform activity in this time step.
        /// </summary>
        SkipActivity,
        /// <summary>
        /// Use available resources to perform activity.
        /// </summary>
        UseAvailableResources,
        /// <summary>
        /// Use available resources with shortfall influencing other activities.
        /// </summary>
        UseAvailableWithImplications,
    }

    /// <summary>
    /// Represents possible actions when only partial requested resources are available.
    /// </summary>
    public enum OnMissingResourceActionTypes
    {
        /// <summary>
        /// Report error and stop simulation.
        /// </summary>
        ReportErrorAndStop,
        /// <summary>
        /// Report warning to summary.
        /// </summary>
        ReportWarning,
        /// <summary>
        /// Ignore missing resources.
        /// </summary>
        Ignore
    }

    /// <summary>
    /// Represents style of HTML reporting.
    /// </summary>
    public enum HTMLSummaryStyle
    {
        /// <summary>
        /// Determine best match.
        /// </summary>
        Default,
        /// <summary>
        /// Main resource.
        /// </summary>
        Resource,
        /// <summary>
        /// Sub resource.
        /// </summary>
        SubResource,
        /// <summary>
        /// Sub resource nested.
        /// </summary>
        SubResourceLevel2,
        /// <summary>
        /// Main activity.
        /// </summary>
        Activity,
        /// <summary>
        /// Sub activity.
        /// </summary>
        SubActivity,
        /// <summary>
        /// Sub activity nested.
        /// </summary>
        SubActivityLevel2,
        /// <summary>
        /// Helper model.
        /// </summary>
        Helper,
        /// <summary>
        /// FileReader model.
        /// </summary>
        FileReader,
        /// <summary>
        /// Filter model.
        /// </summary>
        Filter
    }

    /// <summary>
    /// Represents format for descriptive summary.
    /// </summary>
    public enum DescriptiveSummaryFormat
    {
        /// <summary>
        /// Format with html tags.
        /// </summary>
        HTML,
        /// <summary>
        /// Format with markdown.
        /// </summary>
        Markdown,
        /// <summary>
        /// Plain text.
        /// </summary>
        Text,
    }


    /// <summary>
    /// Represents style of weaning rules.
    /// </summary>
    public enum WeaningStyle
    {
        /// <summary>
        /// Age or weight achieved.
        /// </summary>
        AgeOrWeight,
        /// <summary>
        /// Age achieved.
        /// </summary>
        AgeOnly,
        /// <summary>
        /// Weight achieved.
        /// </summary>
        WeightOnly
    }

    /// <summary>
    /// Represents the method of determining a value of y from a given x in relationships.
    /// </summary>
    public enum RelationshipCalculationMethod
    {
        /// <summary>
        /// Use fixed values.
        /// </summary>
        UseSpecifiedValues,
        /// <summary>
        /// Use linear interpolation.
        /// </summary>
        Interpolation
    }

    /// <summary>
    /// Represents months of the year.
    /// </summary>
    public enum MonthsOfYear
    {
        /// <summary>
        /// Not set.
        /// </summary>
        NotSet = 0,
        /// <summary>
        /// Janyary.
        /// </summary>
        January = 1,
        /// <summary>
        /// February.
        /// </summary>
        February = 2,
        /// <summary>
        /// March.
        /// </summary>
        March = 3,
        /// <summary>
        /// April.
        /// </summary>
        April = 4,
        /// <summary>
        /// May.
        /// </summary>
        May = 5,
        /// <summary>
        /// June.
        /// </summary>
        June = 6,
        /// <summary>
        /// July.
        /// </summary>
        July = 7,
        /// <summary>
        /// August.
        /// </summary>
        August = 8,
        /// <summary>
        /// September.
        /// </summary>
        September = 9,
        /// <summary>
        /// October.
        /// </summary>
        October = 10,
        /// <summary>
        /// November.
        /// </summary>
        November = 11,
        /// <summary>
        /// December.
        /// </summary>
        December = 12
    }

    /// <summary>
    /// Represents the selling resource style.
    /// </summary>
    public enum ResourceSellStyle
    {
        /// <summary>
        /// Specified amount.
        /// </summary>
        SpecifiedAmount,
        /// <summary>
        /// Proportion of store.
        /// </summary>
        ProportionOfStore,
        /// <summary>
        /// Proportion of last gain transaction.
        /// </summary>
        ProportionOfLastGain,
        /// <summary>
        /// Reserve amount.
        /// </summary>
        ReserveAmount,
        /// <summary>
        /// Reserve proportion.
        /// </summary>
        ReserveProportion
    }

    /// <summary>
    /// Represents style of ruminant tag application.
    /// </summary>
    public enum TagApplicationStyle
    {
        /// <summary>
        /// Add tag.
        /// </summary>
        Add,
        /// <summary>
        /// Remove tag.
        /// </summary>
        Remove
    }

    /// <summary>
    /// Represents the style to identify different ruminant groups needed by activities.
    /// </summary>
    public enum RuminantGroupStyleSecondary
    {
        /// <summary>
        /// No style specified.
        /// </summary>
        NotSpecified = 0,

        /// <summary>
        /// Select females to remove.
        /// </summary>
        Females = 100,

        /// <summary>
        /// Female pre-breeders to remove.
        /// </summary>
        FemalePreBreeders = 110,

        /// <summary>
        /// Female breeders to remove.
        /// </summary>
        FemaleBreeders = 120,

        /// <summary>
        /// Select males to remove.
        /// </summary>
        Males = 200,

        /// <summary>
        /// Male pre-breeders to remove.
        /// </summary>
        MalePreBreeders = 210,

        /// <summary>
        /// Male breeders to remove.
        /// </summary>
        MaleBreeders = 220,
    }

    /// <summary>
    /// Represents the style to identify different ruminant groups needed by activities.
    /// </summary>
    public enum RuminantGroupStyleTertiary
    {
        /// <summary>
        /// No style specified.
        /// </summary>
        NotSpecified = 0,

        /// <summary>
        /// From the specified herd available.
        /// </summary>
        FromHerd = 10,

        /// <summary>
        /// From only individuals flagged for sale.
        /// </summary>
        FromSales = 20,

        /// <summary>
        /// From the current list of potential purchases.
        /// </summary>
        FromPurchases = 30,
    }

    /// <summary>
    /// Represents style of inheriting ruminant attributes from parents.
    /// </summary>
    public enum AttributeInheritanceStyle
    {
        /// <summary>
        /// Not inherited.
        /// </summary>
        None = 0,
        /// <summary>
        /// From mother's value if present.
        /// </summary>
        Maternal = 5,
        /// <summary>
        /// From father's value if present.
        /// </summary>
        Paternal = 10,
        /// <summary>
        /// At least one parent has attribute or least of both parents.
        /// </summary>
        LeastParentValue = 15,
        /// <summary>
        /// At least one parent has attribute or greatest of both parents.
        /// </summary>
        GreatestParentValue = 20,
        /// <summary>
        /// Both parents must have attribute and the least value is used.
        /// </summary>
        LeastBothParents = 25,
        /// <summary>
        /// Both parents must have attribute and the greatest value is used.
        /// </summary>
        GreatestBothParents = 30,
        /// <summary>
        /// Mean of the attribute value of parents using zero for those without attribute.
        /// </summary>
        MeanValueZeroAbsent = 35,
        /// <summary>
        /// Mean of the attribute value of parents ignoring those without attribute.
        /// </summary>
        MeanValueIgnoreAbsent = 40,
        /// <summary>
        /// Rules for single genetic trait (punnett square).
        /// </summary>
        AsGeneticTrait = 45
    }

    /// <summary>
    /// Represents a type of ledger transaction.
    /// </summary>
    public enum TransactionType
    {
        /// <summary>
        /// Loss of resource.
        /// </summary>
        Loss = 0,
        /// <summary>
        /// Gain in resource.
        /// </summary>
        Gain = 1
    }

    /// <summary>
    /// Represents the style of transaction reporting in resource ledger.
    /// </summary>
    public enum ReportTransactionStyle
    {
        /// <summary>
        /// Reports the transaction type and amount.
        /// </summary>
        TypeAndAmountColumns = 1,
        /// <summary>
        /// Reports both gain and loss columns for the transaction.
        /// </summary>
        GainAndLossColumns = 0
    }

    /// <summary>
    /// Represents the style of assessing an Attribute for filtering.
    /// </summary>
    public enum AttributeFilterStyle
    {
        /// <summary>
        /// Use the value associated with the attribute.
        /// </summary>
        ByValue,
        /// <summary>
        /// Use boolean indicating whether the attribute exists on the individual.
        /// </summary>
        Exists
    }

    /// <summary>
    /// Represents the style of accessing date.
    /// </summary>
    public enum DateStyle
    {
        /// <summary>
        /// Accept single date stamp (CulturalInvariant).
        /// </summary>
        DateStamp,
        /// <summary>
        /// Use Year and Month entries.
        /// </summary>
        YearAndMonth
    }

    /// <summary>
    /// Represents style to report transactions involving individuals in herd.
    /// </summary>
    public enum RuminantTransactionsGroupingStyle
    {
        /// <summary>
        /// Combine all individuals.
        /// </summary>
        Combined,
        /// <summary>
        /// Grouped by pricing groups.
        /// </summary>
        ByPriceGroup,
        /// <summary>
        /// Grouped by class.
        /// </summary>
        ByClass,
        /// <summary>
        /// Grouped by class and sex.
        /// </summary>
        BySexAndClass,
        /// <summary>
        /// Grouped by full class details.
        /// </summary>
        ByFullClass,
        /// <summary>
        /// Grouped by full class details and sex.
        /// </summary>
        BySexAndFullClass,
    }

    /// <summary>
    /// Represents the style to report emissions from herd.
    /// </summary>
    public enum RuminantEmissionsGroupingStyle
    {
        /// <summary>
        /// Report as individuals.
        /// </summary>
        ByIndividual,
        /// <summary>
        /// Grouped by pricing groups.
        /// </summary>
        ByPriceGroup,
        /// <summary>
        /// Grouped by class.
        /// </summary>
        ByClass,
        /// <summary>
        /// Grouped by class and sex.
        /// </summary>
        BySexAndClass,
        /// <summary>
        /// Grouped by herd.
        /// </summary>
        ByHerd,
        /// <summary>
        /// Grouped by breed.
        /// </summary>
        ByBreed,
        /// <summary>
        /// Combine all individuals.
        /// </summary>
        Combined
    }

    /// <summary>
    /// Represents the general classes of ruminants.
    /// </summary>
    public enum RuminantClass
    {
        /// <summary>
        /// Suckling.
        /// </summary>
        Suckling,
        /// <summary>
        /// Weaner.
        /// </summary>
        Weaner,
        /// <summary>
        /// PreBreeder.
        /// </summary>
        PreBreeder,
        /// <summary>
        /// Breeder.
        /// </summary>
        Breeder,
    }

    /// <summary>
    /// Represents the Transmute style.
    /// </summary>
    public enum TransmuteStyle
    {
        /// <summary>
        /// Direct transmute resource (B) to shortfall resource (A) e.g. barter.
        /// </summary>
        Direct,
        /// <summary>
        /// Use pricing details of transmute resource (B) and shortfall resource (A) to calculate exchange rate.
        /// </summary>
        UsePricing
    }

    /// <summary>
    /// Represents the style for taking individuals from a filter group.
    /// </summary>
    public enum TakeFromFilterStyle
    {
        /// <summary>
        /// Take a proportion of the group selected.
        /// </summary>
        TakeProportion,
        /// <summary>
        /// Take a set number of individuals.
        /// </summary>
        TakeIndividuals,
        /// <summary>
        /// Skip a proportion of the group selected and return the remainder.
        /// </summary>
        SkipProportion,
        /// <summary>
        /// Skip a set number of individuals and return the remainder.
        /// </summary>
        SkipIndividuals
    }

    /// <summary>
    /// Represents position for reducing individuals from a filter group.
    /// </summary>
    public enum TakeFromFilteredPositionStyle
    {
        /// <summary>
        /// Take/Skip from start.
        /// </summary>
        Start,
        /// <summary>
        /// Take/Skip from end.
        /// </summary>
        End
    }

    /// <summary>
    /// Represents the overall style of ruminants required.
    /// </summary>
    public enum GetRuminantHerdSelectionStyle
    {
        /// <summary>
        /// All individuals currently in herd including marked for sale.
        /// </summary>
        AllOnFarm,
        /// <summary>
        /// Individuals in purchase list yet to be bought.
        /// </summary>
        ForPurchase,
        /// <summary>
        /// Individuals currently marked for sale in the herd.
        /// </summary>
        MarkedForSale,
        /// <summary>
        /// Individuals not marked for sale in the herd.
        /// </summary>
        NotMarkedForSale,
    }

    /// <summary>
    /// Represents the types of labels provided for use by companion models.
    /// </summary>
    public enum CompanionModelLabelType
    {
        /// <summary>
        /// The child identifiers available.
        /// </summary>
        Identifiers,
        /// <summary>
        /// The resource measures available.
        /// </summary>
        Measure
    }

    /// <summary>
    /// Represents reporting style for Memos in Descriptive summary.
    /// </summary>
    public enum DescriptiveSummaryMemoReportingType
    {
        /// <summary>
        /// Present where they occur in the tree structure.
        /// </summary>
        InPlace,
        /// <summary>
        /// Present at the top of the property list.
        /// </summary>
        AtTop,
        /// <summary>
        /// Present at the bottom of the property list.
        /// </summary>
        AtBottom,
        /// <summary>
        /// Do not present Memos.
        /// </summary>
        Ignore
    }


    /// <summary>
    /// Represents style of reporting age.
    /// </summary>
    public enum ReportAgeType
    {
        /// <summary>
        /// Do not report.
        /// </summary>
        None,
        /// <summary>
        /// Age in days.
        /// </summary>
        Days,
        /// <summary>
        /// Age in years with decimal fractions.
        /// </summary>
        FractionOfYears,
        /// <summary>
        /// Age in truncated whole years.
        /// </summary>
        WholeYears
    }

    /// <summary>
    /// Represents the style of calculation to use for the Activity Timer based on ruminant herd level.
    /// </summary>
    public enum ActivityTimerRuminantLevelStyle
    {
        /// <summary>
        /// Number of individuals selected.
        /// </summary>
        NumberOfIndividuals,
        /// <summary>
        /// Sum of property across all individuals selected.
        /// </summary>
        SumOfProperty,
        /// <summary>
        /// Mean of property across all individuals selected.
        /// </summary>
        MeanOfProperty,
        /// <summary>
        /// Minimum of property across all individuals selected.
        /// </summary>
        MinimumOfProperty,
        /// <summary>
        /// Maximum of property across all individuals selected.
        /// </summary>
        MaximumOfProperty
    }

    /// <summary>
    /// Represents the general type of feed for a feed packet.
    /// </summary>
    public enum FeedType
    {

        /// <summary>
        /// Concentrate style feed with Ether extract included in metabolisable energy content calculation.
        /// </summary>
        Concentrate,
        /// <summary>
        /// Hay and silage, e.g. non-grazed forage.
        /// </summary>
        HaySilage,
        /// <summary>
        /// Milk.
        /// </summary>
        Milk,
        /// <summary>
        /// Temperate pastures, grazed.
        /// </summary>
        PastureTemperate,
        /// <summary>
        /// Tropical pastures, grazed.
        /// </summary>
        PastureTropical
    }

    /// <summary>
    /// Represents approaches available to calculate additional mortality based on animal condition.
    /// </summary>
    public enum ConditionBasedCalculationStyle
    {
        /// <summary>
        /// Use weight as proportion of max weight cutoff (Depreciated).
        /// </summary>
        ProportionOfMaxWeightToSurvive,
        /// <summary>
        /// Use relative condition cutoff.
        /// </summary>
        RelativeCondition,
        /// <summary>
        /// Use Body Condition Score cutoff.
        /// </summary>
        BodyConditionScore,
        /// <summary>
        /// Proportion empty body weight that is fat.
        /// </summary>
        EmptyBodyFatProportion,
        /// <summary>
        /// No condition based calculation.
        /// </summary>
        None
    }

    /// <summary>
    /// Represents activity timing within time step.
    /// </summary>
    public enum WithinTimeStepTimingStyle
    {
        /// <summary>
        /// Early in the time step before related activities.
        /// </summary>
        Early,
        /// <summary>
        /// Perform at GetResourcesRequired with other competing activities.
        /// </summary>
        Normal,
        /// <summary>
        /// Late in the time step after related activities.
        /// </summary>
        Late
    }

    /// <summary>
    /// Represents time steps available.
    /// </summary>
    public enum TimeStepTypes
    {
        /// <summary>
        /// Every month.
        /// </summary>
        Monthly = 30,
        /// <summary>
        /// Every fortnight.
        /// </summary>
        Fortnightly = 14,
        /// <summary>
        /// Every week.
        /// </summary>
        Weekly = 7,
        /// <summary>
        /// Every day.
        /// </summary>
        Daily = 1,
        /// <summary>
        /// Manually specify time step in days.
        /// </summary>
        Custom = 0
    }

    /// <summary>
    /// Represents time step offset types.
    /// </summary>
    public enum TimeStepOffsetTypes
    {
        /// <summary>
        /// Start of time step.
        /// </summary>
        Start,
        /// <summary>
        /// Middle day of time step (rounded up).
        /// </summary>
        Middle,
        /// <summary>
        /// End of time step.
        /// </summary>
        End
    }

    /// <summary>
    /// Represents the types of time spans available for Ruminant.
    /// </summary>
    public enum RuminantTimeSpanTypes
    {
        /// <summary>
        /// Time since individual's birth.
        /// </summary>
        Birth,
        /// <summary>
        /// Time since weaning.
        /// </summary>
        Weaned,
        /// <summary>
        /// Entered simulation.
        /// </summary>
        EnteredSimulation,
        /// <summary>
        /// Purchased.
        /// </summary>
        Purchased,
        /// <summary>
        /// Time since last breeder conception.
        /// </summary>
        Conceived,
        /// <summary>
        /// Time since last breeder birth.
        /// </summary>
        GaveBirth
    }

    /// <summary>
    /// Represents types of greenhouse gases generated.
    /// </summary>
    public enum GreenhouseGasTypes
    {
        /// <summary>
        /// No type.
        /// </summary>
        None,
        /// <summary>
        /// Carbon dioxide.
        /// </summary>
        CO2,
        /// <summary>
        /// Methane.
        /// </summary>
        CH4,
        /// <summary>
        /// Nitrous oxide.
        /// </summary>
        N2O
    }

    /// <summary>
    /// Represents categories available for RuminantAttributes.
    /// </summary>
    public enum RuminantAttributeCategoryTypes
    {
        /// <summary>
        /// No category.
        /// </summary>
        None,
        /// <summary>
        /// Castration.
        /// </summary>
        Sterilise_Castrate,
        /// <summary>
        /// Female freemartin.
        /// </summary>
        Sterilise_Freemartin,
        /// <summary>
        /// Spay female.
        /// </summary>
        Sterilise_Spay,
        /// <summary>
        /// Webb female.
        /// </summary>
        Sterilise_Webb,
    }

    /// <summary>
    /// Represents style of providing the crude protein content of food packet.
    /// </summary>
    public enum CrudeProteinContentStyle
    {
        /// <summary>
        /// User specified value of content.
        /// </summary>
        SpecifyCrudeProteinContent,
        /// <summary>
        /// Estimate from nitrogen content supplied .
        /// </summary>
        EstimateFromNitrogenContent,
        /// <summary>
        /// No Crude Protein.
        /// </summary>
        NoCrudeProtein
    }

    /// <summary>
    /// Represents style of providing the DMD content of graze food packet.
    /// </summary>
    public enum DryMatterDigestibilityStyle
    {
        /// <summary>
        /// User specified new growth DMD, decay rate, and min DMD.
        /// </summary>
        SpecifyNewGrowthDMD,
        /// <summary>
        /// Estimate from nitrogen content.
        /// </summary>
        EstimateFromNitrogenContent,
    }

    /// <summary>
    /// Represents reasons for milk to be taken from female.
    /// </summary>
    public enum MilkUseReason
    {
        /// <summary>
        /// Consumed by sucklings.
        /// </summary>
        Suckling,
        /// <summary>
        /// Milked.
        /// </summary>
        Milked
    }

    /// <summary>
    /// Represents style of mating.
    /// </summary>
    public enum MatingStyle
    {
        /// <summary>
        /// Natural mating.
        /// </summary>
        Natural,
        /// <summary>
        /// Controlled mating.
        /// </summary>
        Controlled,
        /// <summary>
        /// Wild breeder.
        /// </summary>
        WildBreeder,
        /// <summary>
        /// Mating assigned at setup.
        /// </summary>
        PreSimulation,
        /// <summary>
        /// Individual not mated.
        /// </summary>
        NotMated
    }

    /// <summary>
    /// Represents the level of the current user for access to properties.
    /// </summary>
    public enum CLEMUserType
    {
        /// <summary>
        /// General user creating farm simulations.
        /// </summary>
        General,
        /// <summary>
        /// Advanced user creating components such as breeds.
        /// </summary>
        Creator,
        /// <summary>
        /// Expert user further developing the model.
        /// </summary>
        Developer
    }

    /// <summary>
    /// Represents ways allocation can be limited in growth.
    /// </summary>
    public enum LimitedByType
    {
        /// <summary>
        /// No limit.
        /// </summary>
        None,
        /// <summary>
        /// Available energy was the limit.
        /// </summary>
        Energy,
        /// <summary>
        /// Available protein was the limit.
        /// </summary>
        Protein,
    }

    /// <summary>
    /// Represents methods available to calculate the initial protein (muscle and optional visceral) and fat mass of an individual.
    /// </summary>
    public enum InitialiseFatProteinAssignmentStyle
    {
        /// <summary>
        /// Provide mass (kg) of fat, muscle protein and visceral protein.
        /// </summary>
        ProvideMassKg,
        /// <summary>
        /// Provide proportion of EBM for fat, muscle protein and visceral protein.
        /// </summary>
        ProportionOfEmptyBodyMass,
        /// <summary>
        /// Provide energy (MJ) of fat, muscle protein and visceral protein.
        /// </summary>
        ProvideEnergyMJ,
        /// <summary>
        /// Estimate fat and protein from relative condition.
        /// </summary>
        EstimateFromRelativeCondition,
        /// <summary>
        /// Fat and protein not provided.
        /// </summary>
        NotProvided
    }

    /// <summary>
    /// Represents destination types for mobilisation.
    /// </summary>
    public enum MobilisationReasonType
    {
        /// <summary>
        /// Energy shortfall.
        /// </summary>
        EnergyShortfall,
        /// <summary>
        /// Protein shortfall.
        /// </summary>
        ProteinShortfall,
        /// <summary>
        /// Energy needed for protein.
        /// </summary>
        EnergyForProtein,
        /// <summary>
        /// Lactation protein.
        /// </summary>
        LactationProtein,

    }
}
