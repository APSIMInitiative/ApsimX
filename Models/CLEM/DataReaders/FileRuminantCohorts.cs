using APSIM.Shared.Utilities;
using Models.CLEM.Resources;
using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.IO;

namespace Models.CLEM.DataReaders;

/// <summary>
/// Represents performs the importing of ruminant cohorts from a file to provide cohorts at the start of the simulation.
/// </summary>
[Serializable]
[ViewName("UserInterface.Views.PropertyView")]
[PresenterName("UserInterface.Presenters.PropertyPresenter")]
[ValidParent(ParentType = typeof(RuminantInitialCohorts))]
[Description("Access to a ruminant cohorts input file")]
[Version(1, 0, 1, "")]
[HelpUri(@"Content/Features/DataReaders/ResourceRuminantCohorts.htm")]
[MinimumTimeStepPermitted(TimeStepTypes.Daily)]
public class FileRuminantCohorts : CLEMModel, IValidatableObject
{
    /// <summary>
    /// Gets or sets the file name.
    /// </summary>
    [Summary]
    [Description("File name")]
    [Models.Core.Display(Type = DisplayType.FileName)]
    [Required(AllowEmptyStrings = false, ErrorMessage = "File name must be supplied")]
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the WorkSheet Name if data retrieved from an Excel file.
    /// </summary>
    [Summary]
    [Description("Worksheet name if spreadsheet")]
    public string ExcelWorkSheetName { get; set; }

    /// <summary>
    /// Gets or sets the name of cohort column.
    /// </summary>
    [Summary]
    [Description("Column name for name of cohort")]
    public string NameColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of sex column.
    /// </summary>
    [Summary]
    [Description("Column name for sex of individual")]
    [Required(AllowEmptyStrings = false, ErrorMessage = "Sex column name must be supplied")]
    public string SexColumnName { get; set; } = "Sex";

    /// <summary>
    /// Gets or sets the name of age column.
    /// </summary>
    [Summary]
    [Description("Column name for age")]
    public string AgeColumnName { get; set; } = "Age";

    /// <summary>
    /// Gets or sets the name of age standard deviation column.
    /// </summary>
    [Summary]
    [Description("Column name for age standard deviation")]
    public string AgeSDColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of number of individuals column.
    /// </summary>
    [Summary]
    [Description("Column name for number of individuals")]
    public string NumberColumnName { get; set; } = "Number";

    /// <summary>
    /// Gets or sets the name of weight column.
    /// </summary>
    [Summary]
    [Description("Column name for live weight (kg)")]
    public string WeightColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of weight standard deviation column.
    /// </summary>
    [Summary]
    [Description("Column name for weight standard deviation")]
    public string WeightSDColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of initial fat protein allocation style column.
    /// </summary>
    [Summary]
    [Description("Column name for fat & protein allocation style")]
    public string FatProteinAllocationColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of initial fat protein values column.
    /// </summary>
    [Summary]
    [Description("Column name for fat & protein values")]
    public string FatProteinColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of sire status column.
    /// </summary>
    [Summary]
    [Description("Column name for sire status")]
    public string SireColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of suckling status column.
    /// </summary>
    [Summary]
    [Description("Column name for suckling status")]
    public string SucklingColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of castration status column.
    /// </summary>
    [Summary]
    [Description("Column name for castration status")]
    public string CastratedColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of proportion of fleece column.
    /// </summary>
    [Summary]
    [Description("Column name for proportion of fleece")]
    public string ProportionFleeceColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of number of days pregnant column for breeders.
    /// </summary>
    [Summary]
    [Description("Column name for number days pregnant")]
    public string DaysPregnantColumnName { get; set; }

    /// <summary>
    /// Gets or sets the name of location column where individuals are to be placed when created.
    /// </summary>
    [Summary]
    [Description("Column name for location")]
    public string LocationColumnName { get; set; }

    /// <summary>
    /// Gets the full file name.
    /// </summary>
    [JsonIgnore]
    public string FullFileName
    {
        get
        {
            if ((FileName == null) || (FileName == ""))
            {
                return "";
            }
            else
            {
                Simulation simulation = Structure.FindParent<Simulation>(recurse: true);
                if (simulation != null)
                {
                    return PathUtilities.GetAbsolutePath(FileName, simulation.FileName);
                }
                else
                {
                    return FileName;
                }
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the file exists.
    /// </summary>
    public bool FileExists
    {
        get { return File.Exists(FullFileName); }
    }

    /// <summary>
    /// Provides an error message to display if something is wrong.
    /// </summary>
    [JsonIgnore]
    public string ErrorMessage = string.Empty;

    /// <summary>
    /// Reads the specified file.
    /// </summary>
    /// <returns>List of RuminantTypeCohort to use.</returns>
    public List<RuminantTypeCohort> ReadCohortsFromFile()
    {
        string fileName = FullFileName;
        if (!FileExists)
        {
            if (fileName == "")
            {
                fileName = "Not set";
            }

            string errorMsg = $"Could not locate file [o={fileName}] for [x={Name}]";
            throw new ApsimXException(this, errorMsg);
        }

        var result = new List<RuminantTypeCohort>();
        DataTable table;
        int rowCount = 1;

        if (fileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            // Excel file
            if (string.IsNullOrWhiteSpace(ExcelWorkSheetName))
            {
                throw new ApsimXException(this, $"Worksheet name must be specified for Excel file: {fileName}");
            }

            table = ExcelUtilities.ReadExcelFileData(fileName, ExcelWorkSheetName, true);
            // not using APSIM excel reader as it will convert columns to dates and break the age specifiers.
        }
        else
        {
            // CSV or text file
            table = ApsimTextFile.ToTable(fileName);
        }

        if (table == null || table.Rows.Count == 0)
        {
            throw new ApsimXException(this, $"No data found in file: {fileName}");
        }

        // Check required columns
        // Number will default to 1 if not provided.
        // Weight will use normalised weight for age if not provided.

        // Read each row and create a cohort
        foreach (DataRow row in table.Rows)
        {
            rowCount++;
            RuminantTypeCohort cohort = new();
            APSIM.Core.Node.Create(cohort);
            Sex sex = Sex.Male;

            // Name (Optional) - will be assigned "FileCohort" if not provided
            if (!string.IsNullOrWhiteSpace(NameColumnName) && table.Columns.Contains(NameColumnName))
            {
                if (row[NameColumnName] is not null && (row[NameColumnName]?.ToString()??"") != "")
                {
                    cohort.Name = row[NameColumnName]?.ToString() ?? "";
                }
                else
                {
                    cohort.Name = $"FileCohort";
                }
            }

            // Sex (Required field)
            if (!table.Columns.Contains(SexColumnName))
            {
                throw new ApsimXException(this, $"Missing required column '{SexColumnName}' in file: {fileName} {ExcelWorkSheetName}");
            }

            if (row[SexColumnName] is string sexStr && Enum.TryParse<Sex>(sexStr, true, out sex))
            {
                cohort.Sex = sex;
            }
            else if (row[SexColumnName] is Sex sexEnum)
            {
                cohort.Sex = sexEnum;
            }
            else
            {
                throw new ApsimXException(this, $"Invalid value for '{SexColumnName}' in file: {fileName} at line: {rowCount}");
            }

            // Age (Required field)
            if (!table.Columns.Contains(AgeColumnName))
            {
                throw new ApsimXException(this, $"Missing required column '{AgeColumnName}' in file: {fileName} {ExcelWorkSheetName}");
            }

            if (!string.IsNullOrWhiteSpace(AgeColumnName) && table.Columns.Contains(AgeColumnName))
            {
                if (TryParseIntArray(row[AgeColumnName]?.ToString(), out int[] age, true))
                {
                    cohort.AgeDetails.Parts = age;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{AgeColumnName}' in file: {fileName} at line: {rowCount}. Expecting {{y,m,d}}");
                }
            }

            // Age SD (optional)
            if (!string.IsNullOrWhiteSpace(AgeSDColumnName) && table.Columns.Contains(AgeSDColumnName))
            {
                if (double.TryParse(row[AgeSDColumnName]?.ToString(), out double ageSD))
                {
                    cohort.AgeSD = ageSD;
                }
            }

            // Number (optional) will be assigned 1 by default if not provided.
            if (!string.IsNullOrWhiteSpace(NumberColumnName) && table.Columns.Contains(NumberColumnName))
            {
                if (int.TryParse(row[NumberColumnName]?.ToString(), out int number))
                {
                    cohort.Number = number;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{NumberColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }
            else
            {
                cohort.Number = 1;
            }

            // Weight (optional) - if missing CLEM moved to using normalised weight for age.
            if (!string.IsNullOrWhiteSpace(WeightColumnName) && table.Columns.Contains(WeightColumnName))
            {
                if (double.TryParse(row[WeightColumnName]?.ToString(), out double weight))
                {
                    cohort.Weight = weight;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{WeightColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }

            // Weight SD (optional)
            if (!string.IsNullOrWhiteSpace(WeightSDColumnName) && table.Columns.Contains(WeightSDColumnName))
            {
                if (double.TryParse(row[WeightSDColumnName]?.ToString(), out double weightsd))
                {
                    cohort.WeightSD = weightsd;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{WeightSDColumnName}' in file: {fileName} at line: {rowCount}. Expecting array of fat and protein (see user guide)");
                }
            }

            // FatProteinAllocation (optional) - assumes estimated from relative condition if missing as this is best case for activities requiring fat and protein and usual style for initial herd
            if (!string.IsNullOrWhiteSpace(FatProteinAllocationColumnName) && table.Columns.Contains(FatProteinAllocationColumnName))
            {
                if (Enum.TryParse<InitialiseFatProteinAssignmentStyle>(row[FatProteinAllocationColumnName]?.ToString(), true, out var fpassignment))
                {
                    cohort.InitialFatProteinStyle = fpassignment;
                }
            }
            else
            {
                cohort.InitialFatProteinStyle = InitialiseFatProteinAssignmentStyle.EstimateFromRelativeCondition;
            }

            // FatProtein (optional) - will be needed if other allocation styles set
            if (!string.IsNullOrWhiteSpace(FatProteinColumnName) && table.Columns.Contains(FatProteinColumnName))
            {
                double[] fatProtein = null;
                if (TryParseDoubleArray(row[FatProteinColumnName]?.ToString(), out double[] fatprotein))
                {
                    cohort.InitialFatProteinValues = fatProtein;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{FatProteinColumnName}' in file: {fileName} at line: {rowCount}. Expecting array of fat and protein (see user guide)");
                }
            }

            // Sire (optional)
            if (!string.IsNullOrWhiteSpace(SireColumnName) && table.Columns.Contains(SireColumnName))
            {
                if (Boolean.TryParse(row[SireColumnName]?.ToString(), out var sireStatus))
                {
                    cohort.Sire = sireStatus;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{SireColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }

            // Suckling (optional)
            if (!string.IsNullOrWhiteSpace(SucklingColumnName) && table.Columns.Contains(SucklingColumnName))
            {
                if (Boolean.TryParse(row[SucklingColumnName]?.ToString(), out var sucklingStatus))
                {
                    cohort.Suckling = sucklingStatus;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{SucklingColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }

            // ProportionFleece (optional) - default is 1 and not considered for breeds with no fleece
            if (!string.IsNullOrWhiteSpace(ProportionFleeceColumnName) && table.Columns.Contains(ProportionFleeceColumnName))
            {
                if (double.TryParse(row[ProportionFleeceColumnName]?.ToString(), out double fleece))
                {
                    cohort.ProportionFleecePresent = fleece;
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{ProportionFleeceColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }
            else
            {
                cohort.ProportionFleecePresent = 1.0; // Default to 100% if not specified
            }

            // Location (optional)
            if (!string.IsNullOrWhiteSpace(LocationColumnName) && table.Columns.Contains(LocationColumnName))
            {
                if (row[ProportionFleeceColumnName]?.ToString() != "")
                {
                    cohort.ManagedPastureName = row[LocationColumnName]?.ToString();
                }
            }

            // Castrated (optional)
            if (!string.IsNullOrWhiteSpace(CastratedColumnName) && table.Columns.Contains(CastratedColumnName))
            {
                if (Boolean.TryParse(row[CastratedColumnName]?.ToString(), out var castratedStatus))
                {
                    if (castratedStatus)
                    {
                        SetAttributeWithValue castrate = new()
                        {
                            AttributeName = "Castrated",
                            Category = RuminantAttributeCategoryTypes.Sterilise_Castrate
                        };
                        APSIM.Core.Node.Create(castrate);
                        cohort.Node.AddChild(castrate);
                    }
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{SireColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }

            // Days pregnant (optional) - provides the SetConception component functionality
            if (!string.IsNullOrWhiteSpace(DaysPregnantColumnName) && table.Columns.Contains(DaysPregnantColumnName) && sex == Sex.Female)
            {
                if (int.TryParse(row[DaysPregnantColumnName]?.ToString(), out int daysPregnant))
                {
                    if (daysPregnant > 0)
                    {
                        SetPreviousConception prevconcep = new()
                        {
                            NumberDaysPregnant = daysPregnant
                        };
                        APSIM.Core.Node.Create(prevconcep);
                        cohort.Node.AddChild(prevconcep);
                        //Core.ApsimFile.Structure.Add(prevconcep, cohort);
                    }
                }
                else
                {
                    throw new ApsimXException(this, $"Invalid value for '{DaysPregnantColumnName}' in file: {fileName} at line: {rowCount}");
                }
            }
            result.Add(cohort);
        }
        FileRuminantCohorts.EnsureUniqueCohortNames(result);
        return result;
    }

    /// <summary>Parses a delimited text value into an array of integers.</summary>
    /// <param name="input">The delimited text value to parse.</param>
    /// <param name="result">The parsed integer values when parsing succeeds.</param>
    /// <param name="isAgeSpecifier">A value specifying whether parsing should enforce age-specifier segment limits.</param>
    /// <returns>True if parsing succeeds, otherwise false.</returns>
    private static bool TryParseIntArray(string input, out int[] result, bool isAgeSpecifier = false)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var parts = input.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (isAgeSpecifier && parts.Length == 0 || parts.Length > 3)
        {
            return false;
        }

        var temp = new List<int>();
        foreach (var part in parts)
        {
            if (int.TryParse(part.Trim(), out int value))
            {
                temp.Add(value);
            }
            else
            {
                return false;
            }
        }
        while (isAgeSpecifier && temp.Count < 3)
        {
            temp.Insert(0, 0);
        }

        result = [.. temp];
        return true;
    }

    /// <summary>Parses a delimited text value into an array of double values.</summary>
    /// <param name="input">The delimited text value to parse.</param>
    /// <param name="result">The parsed double values when parsing succeeds.</param>
    /// <returns>True if parsing succeeds, otherwise false.</returns>
    private static bool TryParseDoubleArray(string input, out double[] result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var parts = input.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries);
        var temp = new List<double>();
        foreach (var part in parts)
        {
            if (double.TryParse(part.Trim(), out double value))
            {
                temp.Add(value);
            }
            else
            {
                return false;
            }
        }
        result = [.. temp];
        return true;
    }

    /// <summary>
    /// Ensures all cohort names are unique by appending a number to duplicates.
    /// </summary>
    /// <param name="cohorts">List of RuminantTypeCohort objects to process.</param>
    public static void EnsureUniqueCohortNames(List<RuminantTypeCohort> cohorts)
    {
        if (cohorts == null)
        {
            return;
        }

        var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cohort in cohorts)
        {
            if (string.IsNullOrWhiteSpace(cohort.Name))
            {
                cohort.Name = "FileCohort";
            }

            var baseName = cohort.Name;
            if (!nameCounts.TryGetValue(baseName, out int value))
            {
                nameCounts[baseName] = 1;
                if (cohort.Name == "FileCohort")
                {
                    cohort.Name = $"{baseName}_{nameCounts[baseName]}";
                }
            }
            else
            {
                nameCounts[baseName] = ++value;
                cohort.Name = $"{baseName}_{value}";
            }
        }
    }

    #region validation

    /// <inheritdoc/>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FileName.ToLower().EndsWith("xlsx") && (ExcelWorkSheetName == null || ExcelWorkSheetName == ""))
        {
            yield return new ValidationResult("You must specify a worksheet name containing the data when reading an Excel spreadsheet", ["WorksheetName"]);
        }
    } 

    #endregion
}
