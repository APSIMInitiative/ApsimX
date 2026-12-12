using DocumentFormat.OpenXml.Wordprocessing;
using Models.CLEM.Interfaces;
using Models.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Groupings;

/// <summary>
/// Represents generic provider base for filters.
/// </summary>
public abstract class FilterSummaryBase<TModel> : DescriptiveSummaryProvider, IDescriptiveSummaryProvider<TModel>
    where TModel : IModel
{
    /// <summary>
    /// Initialises a new instance of the <see cref="FilterSummaryBase{TModel}"/> class with the specified parameters.
    /// </summary>
    /// <param name="model">The model for this provider.</param>
    public FilterSummaryBase(TModel model)
    {
        // call base helper to store model
        base.SetModel(model);
    }

    /// <summary>
    /// Initialises a new instance of the <see cref="FilterSummaryBase{TModel}"/> class.
    /// </summary>
    public FilterSummaryBase() 
    {
        SummaryStyle = HTMLSummaryStyle.Filter;
    }

    /// <summary>
    /// Gets the strongly-typed accessor for the model that the provider is summarising Performs a checked cast and throws a clear exception if the stored Model is not the expected type.
    /// </summary>
    protected TModel ModelTyped
    {
        get
        {
            if (Model is TModel typed)
                return typed;

            string actual = Model?.GetType().FullName ?? "null";
            throw new InvalidOperationException($"DescriptiveSummaryProviderBase<{typeof(TModel).FullName}>: stored Model is not of the expected type. Actual: {actual}");
        }
    }

    /// <summary>
    /// Provides convert sort to string.
    /// </summary>
    /// <returns>The <see cref="string"/> value.</returns>
    public override string ToString()
    {
        return FilterString();
    }

    /// <summary>
    /// Provides convert filter to html string.
    /// </summary>
    /// <returns>The <see cref="string"/> value.</returns>
    public string ToHTMLString()
    {
        return FilterString();
    }

    /// <summary>
    /// Provides convert a filter into html snippet.
    /// </summary>
    /// <returns>The <see cref="string"/> value.</returns>
    public virtual string FilterString()
    {
        return $"UNKNOWN";
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        generator.AddBlockWithText(FilterString(), styleString: ((CLEMModel.Enabled) ? "" : "disabled"), classString: "entryValue filterItem floatLeft");
    }

    /// <inheritdoc/>
    public override void CreateSummaryClosingBlocks()
    {
    }

    /// <inheritdoc/>
    public override void CreateSummaryOpeningBlocks()
    {
    }


}
