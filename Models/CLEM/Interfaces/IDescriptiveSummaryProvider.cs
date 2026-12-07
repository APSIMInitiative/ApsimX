using DocumentFormat.OpenXml.EMMA;
using Models.CLEM.DescriptiveSummary;
using Models.Core;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Models.CLEM.Interfaces;

/// <summary>
/// Defines a contract for components that provide descriptive summaries for CLEM components.
/// </summary>
public interface IDescriptiveSummaryProvider
{
    /// <summary>
    /// Gets or sets a value specifying the style to use for the HTML summary.
    /// </summary>
    HTMLSummaryStyle SummaryStyle { get; set; }

    /// <summary>
    /// Gets or sets the list of parent component types before this component.
    /// </summary>
    [JsonIgnore]
    List<string> CurrentAncestorList { get; set; }

    /// <summary>
    /// Gets a value indicating whether this description is being produced for a parent component.
    /// </summary>
    bool FormatForParentControl { get; }

    /// <summary>
    /// Gets or sets the nested level of the component.
    /// </summary>
    int NestedLevel { get; set; }

    /// <summary>
    /// Gets or sets a value specifying whether child components are contained within the component border.
    /// </summary>
    public bool WrapChildren { get; set; }

    /// <summary>
    /// Gets or sets a value specifying the memo reporting style for this component.
    /// </summary>
    DescriptiveSummaryMemoReportingType ReportMemosType { get; set; }

    /// <summary>
    /// Provides the closing blocks for the summary.
    /// </summary>
    void CreateSummaryClosingBlocks();

    /// <summary>
    /// Provides the opening blocks for the summary.
    /// </summary>
    void CreateSummaryOpeningBlocks();

    /// <summary>
    /// Provides the closing inner blocks for the summary.
    /// </summary>
    /// <param name="group">The child component group.</param>
    void CreateSummaryInnerClosingBlocks(ChildComponentGroup group);

    /// <summary>
    /// Provides the opening inner blocks for the summary.
    /// </summary>
    /// <param name="group">The child component group.</param>
    void CreateSummaryInnerOpeningBlocks(ChildComponentGroup group);

    /// <summary>
    /// Provides any blocks occurring prior to the summary but inside opening blocks.
    /// </summary>
    void CreateSummaryInnerOpeningBlocksBeforeSummary();

    /// <summary>
    /// Generates the header blocks for the summary.
    /// </summary>
    /// <param name="disabled">A value indicating whether the component is disabled.</param>
    void GetSummaryNameTypeHeader(bool disabled);

    /// <summary>
    /// Provides the text to place in the component summary header row.
    /// </summary>
    /// <returns>Header row text.</returns>
    string GetSummaryNameTypeHeaderText();

    /// <summary>
    /// Builds a summary description based on the component.
    /// </summary>
    void BuildSummary();

    /// <summary>
    /// Set the descriptive summary generator for the provider to use.
    /// </summary>
    /// <param name="generator">The descriptive summary generator.</param>
    void SetGenerator(DescriptiveSummaryGenerator generator);

    /// <summary>
    /// Provides grouped lists of child components to summarise.
    /// </summary>
    /// <returns>A list of child groups with display metadata for summary output.</returns>
    List<ChildComponentGroup> GetChildrenInSummary();

    /// <summary>
    /// Handles the list of child types to include or ignore from summary for the current component.
    /// </summary>
    /// <returns>A list of child groups with display metadata for summary output.</returns>
    IEnumerable<ChildComponentGroup> HandleChildrenInSummary();

    /// <summary>
    /// Determines the opacity level to apply for summary display based on enabled state.
    /// </summary>
    /// <returns>The opacity level for summary display.</returns>
    double SummaryOpacity();

    /// <summary>
    /// Gets or sets the component that this provider summarises.
    /// </summary>
    IModel Model { get; set; }
}

/// <summary>
/// Defines a contract for typed providers that build descriptive summaries for specific CLEM component types.
/// </summary>
public interface IDescriptiveSummaryProvider<TModel>
    where TModel : IModel
{
    /// <inheritdoc/>
    void BuildSummary();
}

/// <summary>
/// Defines a contract for components that provide ruminant parameter summary values.
/// </summary>
public interface IRuminantParameterSummaryProvider
{
    /// <summary>
    /// Provides summary parameters for a ruminant parameter type.
    /// </summary>
    /// <returns>The list of parameters with component name and category for display.</returns>
    List<(string componentName, string propertyName, string category, string description, string value)> GetSummaryParameters();

    /// <summary>
    /// Provides a value indicating whether the parameter component is needed in the simulation.
    /// </summary>
    /// <returns>True if the component is needed in the simulation, otherwise false.</returns>
    bool IsNeeded();
}
