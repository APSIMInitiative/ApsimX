using Models.CLEM.Resources;
using System.IO;
using System.Linq;

namespace Models.CLEM.DescriptiveSummary.Resources;

/// <summary>
/// Represents a descriptive summary provider for resource pricing sub-resource components.
/// </summary>
public class ResourcePricingSummary : DescriptiveSummaryProviderBase<ResourcePricing>
{
    /// <summary>
    /// Initialises a new instance of the <see cref="ResourcePricingSummary"/> class.
    /// </summary>
    public ResourcePricingSummary()
    {
        SummaryStyle = HTMLSummaryStyle.SubResourceLevel2;
    }

    /// <inheritdoc/>
    public override void CreateSummaryOpeningBlocks()
    {
        string name = "";
        if (!Model.Name.Contains(GetType().Name.Split('.').Last()))
        {
            name = Model.Name;
        }
        generator.AddBlockWithText(name, "childTitle resource", disabled: !Model.Enabled);
        generator.OpenBlock("childgroupborder resourcegroup clearfix", "", id: "priceDetails");
    }

    /// <inheritdoc/>
    public override void CreateSummaryClosingBlocks()
    {
        generator.CloseMostRecentBlock("priceDetails");
    }


    /// <inheritdoc/>
    public override void BuildSummary()
    {
        string output = "";
        switch (ModelTyped.PurchaseOrSale)
        {
            case PurchaseOrSalePricingStyleType.Both:
                output = "purchase and sell";
                break;
            case PurchaseOrSalePricingStyleType.Purchase:
                output = "purchase";
                break;
            case PurchaseOrSalePricingStyleType.Sale:
                output = "sell";
                break;
            default:
                break;
        }

        generator.AddBlockWithText($"This is a {output} price.");
        output = "This resource is managed ";

        if (ModelTyped.UseWholePackets)
            output += "only in whole packets ";
        else
            output += "in packets ";
        output += $"{DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.PacketSize, warnZero: true)}";

        output += $" unit {((ModelTyped.PacketSize == 1) ? "" : "s")} in size";
        generator.AddBlockWithText(output);

        generator.AddBlockWithText($"Each packet is worth {DescriptiveSummaryGenerator.DisplaySummaryValueSnippet(ModelTyped.PricePerPacket, warnZero: true)}.");
    }
}