using APSIM.Shared.Utilities;
using Models.CLEM.Activities;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.IO;
using System.Linq;

namespace Models.CLEM.DataReaders;

/// <summary>
/// Represents performs the importing of external pricing from a file and adjusts resource pricing as specified throughout the simulation.
/// </summary>
[Serializable]
[ViewName("UserInterface.Views.PropertyView")]
[PresenterName("UserInterface.Presenters.PropertyPresenter")]
[ValidParent(ParentType = typeof(ZoneCLEM))]
[ValidParent(ParentType = typeof(Market))]
[ValidParent(ParentType = typeof(ActivityFolder))]
[Description("Access to a pricing input file to manage prices")]
[Version(1, 0, 1, "")]
[HelpUri(@"Content/Features/DataReaders/PriceDataReader.htm")]
public class FilePricing : CLEMModel, IValidatableObject
{
    /// <summary>Represents the <c>events</c> value.</summary>
    [Link]
    private readonly CLEMEvents events = null;

    /// <summary>
    /// Gets or sets the file name.
    /// </summary>
    [Summary]
    [Description("File name")]
    [Core.Display(Type = DisplayType.FileName)]
    [Required(AllowEmptyStrings = false, ErrorMessage = "File name must be supplied")]
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the WorkSheet Name if data retrieved from an Excel file.
    /// </summary>
    [Summary]
    [Description("Worksheet name if spreadsheet")]
    public string ExcelWorkSheetName { get; set; }

    /// <summary>
    /// Gets or sets the name of column holding date data.
    /// </summary>
    [Summary]
    [Description("Column name for date")]
    [Required(AllowEmptyStrings = false, ErrorMessage = "Date column name must be supplied")]
    public string DateColumnName { get; set; } = "Date";

    /// <summary>A reference to the text file reader object.</summary>
    [NonSerialized]
    private ApsimTextFile reader = null;

    /// <summary>A collection of datarows provided.</summary>
    [NonSerialized]
    private DataRowCollection priceFileAsRows;

    /// <summary>A list of pricing components in the simulation.</summary>
    [NonSerialized]
    private List<IResourcePricing> pricingComponentsFound;

    /// <summary>
    /// Gets the full file name.
    /// </summary>
    [JsonIgnore]
    public string FullFileName
    {
        get
        {
            if ((this.FileName == null) || (this.FileName == ""))
            {
                return "";
            }
            else
            {
                Simulation simulation = Structure.FindParent<Simulation>(recurse: true);
                if (simulation != null)
                {
                    return PathUtilities.GetAbsolutePath(this.FileName, simulation.FileName);
                }
                else
                {
                    return this.FileName;
                }
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the file exists.
    /// </summary>
    public bool FileExists
    {
        get { return File.Exists(this.FullFileName); }
    }

    /// <summary>An event handler responding to <c>CLEMInitialiseResource</c> for handling the event.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    [EventSubscribe("CLEMInitialiseResource")]
    private void OnCLEMInitialiseResource(object sender, EventArgs e)
    {
        if (!this.FileExists)
        {
            string filename = FullFileName.Replace("\\", "\\&shy;");
            if (filename == "")
            {
                filename = "Not set";
            }

            string errorMsg = String.Format("Could not locate file [o={0}] for [x={1}]", filename, this.Name);
            throw new ApsimXException(this, errorMsg);
        }

        var resources = Structure.FindParents<Zone>().FirstOrDefault();
        if (resources != null)
        {
            pricingComponentsFound = [.. Structure.FindChildren<IResourcePricing>(relativeTo: resources, recurse: true)];
        }

        DataView dataView = new(GetAllData())
        {
            Sort = $"{DateColumnName} ASC"
        };
        priceFileAsRows = dataView.ToTable().Rows;

        UpdatePricingToDate(events.Clock.StartDate);
    }

    /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    [EventSubscribe("Completed")]
    private void OnSimulationCompleted(object sender, EventArgs e)
    {
        this.reader?.Close();
        this.reader = null;
    }

    /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    [EventSubscribe("CLEMStartOfTimeStep")]
    private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
    {
        // update all pricing this timestep
        // use last price provided for timestep
        UpdatePricingToDate(events.TimeStepEnd);
    }

    /// <summary>Updates pricing values up to the specified date.</summary>
    /// <param name="date">The date up to which pricing values are applied.</param>
    private void UpdatePricingToDate(DateTime date)
    {
        // work through to date
        while (priceFileAsRows.Count > 0 && (DateTime.Parse(priceFileAsRows[0][DateColumnName].ToString()) <= date))
        {
            int cnt = 0;
            foreach (var column in priceFileAsRows[0].Table.Columns)
            {
                if (!column.ToString().Equals(DateColumnName, StringComparison.OrdinalIgnoreCase) && double.TryParse(priceFileAsRows[0][cnt].ToString(), out double res))
                {
                    // update
                    var components = pricingComponentsFound.Where(a => (a as IModel).Parent.Name == column.ToString());
                    if (components.Count() > 1)
                    {
                        string warn = $"Multiple resource [r=PricingComponents] named [{column}] were found when applying pricing by [a={this.Name}]. \r\n Ensure input price applies to all these components or provide unique component names";
                        Warnings.CheckAndWrite(warn, Summary, this, MessageType.Warning);
                    }
                    foreach (IResourcePricing resourcePricing in components)
                    {
                        resourcePricing.SetPrice(res, this);
                    }
                }
                cnt++;
            }
            priceFileAsRows.RemoveAt(0);
        }
    }

    /// <summary>
    /// Provides an error message to display if something is wrong.
    /// </summary>
    /// <remarks>
    /// Used by the UserInterface to give a warning of what is wrong.
    /// </remarks>
    [JsonIgnore]
    public string ErrorMessage = string.Empty;

    /// <summary>
    /// Provides provide the DataTable with all data.
    /// </summary>
    /// <returns>The DataTable.</returns>
    public DataTable GetAllData()
    {
        this.reader = null;

        if (this.OpenDataFile())
        {
            List<string> pricingColumns =
            [
                DateColumnName, .. pricingComponentsFound.Select(a => (a as IModel).Name).Distinct()
            ];

            // Add all other column names

            DataTable table = this.reader.ToTable(pricingColumns);

            DataColumn[] primarykeys = new DataColumn[5];
            primarykeys[1] = table.Columns[DateColumnName];
            table.PrimaryKey = primarykeys;
            CloseDataFile();
            return table;
        }
        else
            return null;
    }

    /// <summary>
    /// Opens the data file.
    /// </summary>
    /// <returns>True if the file is opened successfully, otherwise false.</returns>
    public bool OpenDataFile()
    {
        if (File.Exists(FullFileName))
        {
            if (reader == null)
            {
                reader = new ApsimTextFile();
                reader.Open(FullFileName, ExcelWorkSheetName);

                if (reader.Headings == null)
                {
                    string fileType = "Text file";
                    string extra = "\r\nExpecting Header row followed by units row in brackets.\r\nHeading1      Heading2      Heading3\r\n( )         ( )        ( )";
                    if (reader.IsCSVFile)
                    {
                        fileType = "Comma delimited text file (csv)";
                    }

                    if (reader.IsExcelFile)
                    {
                        fileType = "Excel file";
                        extra = "";
                    }
                    throw new Exception($"Invalid {fileType} format of datafile [x={FullFileName.Replace("\\", "\\&shy;")}]{extra}");
                }

                if (StringUtilities.IndexOfCaseInsensitive(reader.Headings, DateColumnName) == -1)
                {
                    if (reader == null || reader.Constant(DateColumnName) == null)
                    {
                        throw new Exception($"Cannot find Date column [o={DateColumnName ?? "Empty"}] in Pricing file [x=" + FullFileName.Replace("\\", "\\&shy;") + "]" + $" for [x={this.Name}]");
                    }
                }
            }
            else
            {
                if (reader.IsExcelFile != true)
                {
                    reader.SeekToDate(reader.FirstDate);
                }
            }
            return true;
        }
        else
        {
            return false;
        }
    }

    /// <summary>Closes the datafile.</summary>
    public void CloseDataFile()
    {
        reader?.Close();
        reader = null;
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


