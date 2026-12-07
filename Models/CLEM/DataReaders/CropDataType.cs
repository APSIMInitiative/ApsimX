using System;

namespace Models.CLEM.DataReaders;

/// <summary>
/// Provides details for a row entry from a crop input file.
/// </summary>
[Serializable]
public class CropDataType
{
    /// <summary>The land or soil Id.</summary>
    public string SoilNum;

    /// <summary>
    /// Name of Crop.
    /// </summary>
    public string CropName;

    /// <summary>
    /// Year (eg. 2017).
    /// </summary>
    public int Year;

    /// <summary>
    /// Month (eg. 1 is Jan, 2 is Feb).
    /// </summary>
    public int Month;

    /// <summary>
    /// Day if provided.
    /// </summary>
    public int Day = 1;

    /// <summary>
    /// Amount in kg (perHa or perTree) .
    /// </summary>
    public double AmtKg;

    /// <summary>
    /// Nitrogen content (%).
    /// </summary>
    public double Npct;

    /// <summary>
    /// Crude Protein content (%).
    /// </summary>
    public double CPpct;

    /// <summary>
    /// Dry Matter Digestibility Percentage (%).
    /// </summary>
    public double DMDpct;

    /// <summary>
    /// Metabalisable energy content (%).
    /// </summary>
    public double MD;

    /// <summary>
    /// The harvest date.
    /// </summary>
    public DateTime HarvestDate;

    /// <summary>
    /// Harvest type identifier.
    /// </summary>
    public string HarvestType;
}
