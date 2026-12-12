using Models.CLEM.Extras;
using APSIM.Core;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using Models.Core.Run;
using Models.Storage;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq;
using System.Text;

namespace Models.CLEM.Reporting
{
    /// <summary>
    /// Provides utility to quickly summarise data from a report using a pivot table approach.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.CLEMView")]
    [PresenterName("UserInterface.Presenters.ReportPivotPresenter")]
    [ValidParent(ParentType = typeof(Report))]
    [Description("Generates a pivot table from a Report")]
    [Version(1, 0, 0, "")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ReportPivot : Model, ICLEMUI, IValidatableObject, IPostSimulationTool, IStructureDependency
    {
        /// <summary>Gets or sets the structure instance supplied by APSIM.core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        /// <summary>The data store being used.</summary>
        [Link]
        private readonly IDataStore datastore = null;

        /// <summary>
        /// Gets the SQL query generated.
        /// </summary>
        public string SQL { get; private set; }

        /// <summary>
        /// Gets or sets the name of the column providing the values.
        /// </summary>
        [Description("Values column")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetValueNames))]
        public string Value { get; set; }

        /// <summary>
        /// Populates the value filter.
        /// </summary>
        /// <returns>The available value column options.</returns>
        public string[] GetValueNames() => GetColumnPivotOptions(true);

        /// <summary>
        /// Gets or sets the name of the column to be used as rows.
        /// </summary>
        [Description("Rows column")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetRowNames))]
        public string Row { get; set; }

        /// <summary>
        /// Populates the row filter.
        /// </summary>
        /// <returns>The available row column options.</returns>
        public string[] GetRowNames() => GetColumnPivotOptions(false);

        /// <summary>
        /// Gets or sets the name of the columns to be used to provide columns.
        /// </summary>
        [Description("Columns columns")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetColumnNames))]
        public string Column { get; set; }

        /// <summary>
        /// Populates the column filter.
        /// </summary>
        /// <returns>The available column options.</returns>
        public string[] GetColumnNames() => GetColumnPivotOptions(false);

        /// <summary>
        /// Gets or sets the name of the column representing date.
        /// </summary>
        [Description("Time filter")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetTimes))]
        public string Time { get; set; }

        /// <summary>
        /// Populates the time filter.
        /// </summary>
        /// <returns>The available time grouping options.</returns>
        public static string[] GetTimes() => ["Day", "Month", "Year"];

        /// <summary>
        /// Gets or sets the column representing the aggregation.
        /// </summary>
        [Description("Aggregation method")]
        [Core.Display(Type = DisplayType.DropDown, Values = nameof(GetAggregators))]
        public string Aggregator { get; set; }

        /// <summary>
        /// Gets or sets a value specifying whether to include the value name in column names.
        /// </summary>
        [Description("Include values column name in column names")]
        public bool IncludeValueColumnNameOutputColumns { get; set; }

        /// <summary>
        /// Populates the aggregate filter.
        /// </summary>
        /// <returns>The available aggregation options.</returns>
        public static string[] GetAggregators() => ["SUM", "AVG", "MAX", "MIN", "COUNT"];

        /// <inheritdoc/>
        public string SelectedTab { get; set; }

        /// <summary>
        /// Searches the columns of the parent report for the pivot options.
        /// </summary>
        /// <param name="value"><see langword="true"/> if we are searching for value options.</param>
        /// <returns>The available column names that match the requested pivot option type.</returns>
        public string[] GetColumnPivotOptions(bool value)
        {
            // Find the data from the parent report
            var storage = Structure.Find<IDataStore>();
            var report = storage.Reader.GetData(Parent.Name);

            if (report is null)
            {
                return ["No available data"];
            }

            // Find the columns that meet our criteria
            var columns = report.Columns.Cast<DataColumn>();
            var result = columns.Where(c => !value ^ HasDataValues(c))
                .Select(c => c.ColumnName)
                .ToArray();

            return result;
        }

        /// <summary>Determines whether a column contains data values.</summary>
        /// <param name="col">The column being tested.</param>
        /// <returns>True if the column contains data values, otherwise false.</returns>
        private static bool HasDataValues(DataColumn col)
        {
            // Assume no value types are represented in string form
            if (col.DataType.Name == "String")
            {
                return false;
            }

            // We are looking for data values, not IDs
            if (col.ColumnName.EndsWith("ID"))
            {
                return false;
            }

            // DateTime is handled separately from other value types
            return col.DataType != typeof(DateTime);
        }

        /// <summary>
        /// Generates the pivot table.
        /// </summary>
        /// <returns>The generated pivot table.</returns>
        public DataTable GenerateTable()
        {
            var storage = Structure.Find<IDataStore>() ?? datastore;
            string viewSQL = storage.GetViewSQL(Name);
            return viewSQL != "" ? storage.Reader.GetData(Name) : new DataTable();
        }

        /// <summary>Creates or updates the pivot view in the data store.</summary>
        private void CreateView()
        {
            if (Name.Any(c => c == ' '))
                throw new ApsimXException(this, $"Invalid name: {Name}\nNames cannot contain spaces.");

            // Find the data
            var storage = Structure.Find<IDataStore>() ?? datastore;
            var report = storage.Reader.GetData(Parent.Name);

            if (report is null)
            {
                storage.Refresh();
            }

            report = storage.Reader.GetData(Parent.Name);

            // Check sensibility
            if (report is null || Row is null || Column is null || Value is null || Aggregator is null)
            {
                return;
            }

            if (report.Columns.Count == 0)
            {
                return;
            }

            // Set up date handling
            bool isDate = report.Columns[Column].DataType == typeof(DateTime);
            var cs_format = Time == "Year" ? "yyyy-01-01" : Time == "Month" ? "yyyy-MM-01" : "yyyy-MM-dd";
            var sql_format = Time == "Year" ? "%Y-01-01 12:00" : Time == "Month" ? "%Y-%m-01 12:00" : "%Y-%m-%d 12:00";

            string test = isDate
                ? Time == "Day" ? $"[{Column}]" : $"datetime(strftime('{sql_format}', [{Column}]))"
                : $"[{Column}]";

            // Set up the columns in the pivot
            var cols = report
                .AsEnumerable()
                .Select(r => isDate ? ((DateTime)r[Column]).ToString(cs_format) : r[Column])
                .Distinct()
                .Select(o => $"{Aggregator}(CASE WHEN {test} == '{o}' THEN {Value} ELSE 0 END) AS '{o}{((IncludeValueColumnNameOutputColumns) ? ".{Value}" : "")}'");

            // Set up the rows in the pivot
            var rows = $"[{Row}]";
            if (report.Columns[Row].DataType == typeof(DateTime))
            {
                rows = Time == "Day" ? $"[{Row}]" : $"datetime(strftime('{sql_format}', [{Row}]))";
            }

            // Construct the SQL statement
            var builder = new StringBuilder();
            builder.AppendLine($"SELECT CheckpointID, SimulationID, Zone, {rows} AS {Row},");
            builder.AppendLine(string.Join(",\n", cols));
            builder.AppendLine($"FROM [{Parent.Name}] GROUP BY {rows}");

            // check if the query already exists in the datastore

            string viewSQL = storage.GetViewSQL(Name);
            if (!viewSQL.EndsWith(builder.ToString().TrimEnd(['\r', '\n'])))
            {
                // Execute the query
                SQL = builder.ToString();
                storage.AddView($"{Name}", SQL);
            }
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Structure.FindAll<ReportPivot>().Where(a => a.Name == Name).Skip(1).Any())
            {
                yield return new ValidationResult("This report cannot have the same name as another [PivotReport] as the component name is used as the View name in the database", ["Duplicate report name"]);
            }
        }

        /// <inheritdoc/>
        public void Run() => CreateView();
        #endregion

    }
}
