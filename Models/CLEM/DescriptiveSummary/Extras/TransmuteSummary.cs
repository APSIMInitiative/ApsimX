using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.CLEM.DescriptiveSummary.Extras;

/// <summary>
/// Represents descriptive summary provider for transmutation.
/// </summary>
public class TransmuteSummary : DescriptiveSummaryProviderBase<Transmute>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="TransmuteSummary"/> class with the specified parameters.
    /// </summary>
    public TransmuteSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubResource;
    }

    ///<inheritdoc/>
    public override string GetSummaryNameTypeHeaderText()
    {
        return GenerateTransmuteHeaderText(ModelTyped);
    }

    /// <summary>
    /// Provides generate a transmute header text.
    /// </summary>
    /// <param name="model">Transmute model to use.</param>
    /// <returns>The <see cref="string"/> value.</returns>
    public static string GenerateTransmuteHeaderText(ITransmute model)
    {
        using StringWriter htmlWriter = new();
        htmlWriter.WriteLine((model as IModel).Name);
        if (model.TransmuteStyle == TransmuteStyle.Direct)
        {
            htmlWriter.WriteLine(": B&#8594;A");
        }
        else
        {
            if (model.FinanceTypeForTransactionsName != null && model.FinanceTypeForTransactionsName != "")
            {
                htmlWriter.WriteLine(": B&#8594;$ $&#8594;A");
            }
            else
            {
                htmlWriter.WriteLine(": B&#8594;$&#8594;A");
            }
        }
        return htmlWriter.ToString();
    }

    /// <inheritdoc/>
    public override void BuildSummary()
    {
        using StringWriter htmlWriter = new();
        if (ModelTyped.TransmuteStyle == TransmuteStyle.Direct && ModelTyped.AmountPerPacket > 0)
        {
            htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.AmountPerPacket)} x ");
        }

        if (ModelTyped.TransmuteResourceTypeName != null && ModelTyped.TransmuteResourceTypeName != "")
        {
            htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.TransmuteResourceTypeName, entryStyle: HTMLSummaryStyle.Resource)}");
        }
        else
        {
            htmlWriter.Write($"{DescriptiveSummaryGenerator.DisplayErrorSnippet("No Transmute resource (B) set")}");
        }

        if (ModelTyped.TransmuteStyle == TransmuteStyle.UsePricing)
        {
            htmlWriter.Write($" using the resource pricing details");
            if (ModelTyped.FinanceTypeForTransactionsName != null && ModelTyped.FinanceTypeForTransactionsName != "")
            {
                htmlWriter.Write($" and all financial Transactions of sales and purchases using {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.FinanceTypeForTransactionsName, entryStyle: HTMLSummaryStyle.Resource)}");
            }
        }
        generator.AddBlockWithText(htmlWriter.ToString());
    }

}
