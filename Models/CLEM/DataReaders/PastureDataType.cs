using System;

namespace Models.CLEM.DataReaders;

/// <summary>
/// Provides details for a row entry from a pasture input file.
/// </summary>
[Serializable]
public struct PastureDataType
{
    /// <summary>
    /// Climatic Region Number.
    /// </summary>
    public int Region;

    /// <summary>
    /// Soil or Land id number.
    /// </summary>
    public int Soil;

    /// <summary>
    /// Forage Number.
    /// </summary>
    /// <remarks>
    /// Nb. This column is to be ignored.
    /// </remarks>
    public int ForageNo;

    /// <summary>
    /// Grass Basal Area.
    /// </summary>
    public int GrassBA;

    /// <summary>
    /// Land Condition.
    /// </summary>
    public int LandCon;

    /// <summary>
    /// Stocking Rate.
    /// </summary>
    public int StkRate;

    /// <summary>
    /// Year Number (counting from start of simulation ?).
    /// </summary>
    public int YearNum;

    /// <summary>
    /// Year (eg. 2017).
    /// </summary>
    public int Year;

    /// <summary>
    /// Cut number in this year.
    /// </summary>
    public int CutNum;

    /// <summary>
    /// Month (eg. 1 is Jan, 2 is Feb).
    /// </summary>
    public int Month;

    /// <summary>
    /// Amount (kg) of new biomass.
    /// </summary>
    public double Growth;

    /// <summary>
    /// Amount (kg) of By Product 1 of the production of this pasture.
    /// </summary>
    public double BP1;

    /// <summary>
    /// Amount (kg) of By Product 2 of the production of this pasture.
    /// </summary>
    public double BP2;

    /// <summary>
    /// Utilisation.
    /// </summary>
    public double Utilisn;

    /// <summary>
    /// Soil Loss.
    /// </summary>
    public double SoilLoss;

    /// <summary>
    /// Cover.
    /// </summary>
    public double Cover;

    /// <summary>
    /// Tree Basal Area.
    /// </summary>
    public double TreeBA;

    /// <summary>
    /// Rainfall.
    /// </summary>
    public double Rainfall;

    /// <summary>
    /// Runoff.
    /// </summary>
    public double Runoff;

    /// <summary>
    /// Combined Year and Month to create a DateTime where Day is set to the 1st of the month.
    /// </summary>
    public DateTime CutDate;
}
