using System.Collections.Generic;
using System.Data;
using APSIM.Documentation.Tag;
using APSIM.Shared.Utilities;
using Markdig;
using Models.Core;
using Models.Functions;
using SkiaSharp;

namespace APSIM.Documentation.Models.Types
{
    /// <summary>
    /// Documentation class for a Wang and Engel temperature response function.
    /// Writes the model summary, then a graph of the response f(T) against temperature
    /// and a table of its cardinal temperatures, so readers can see the curve the model uses.
    /// </summary>
    public class DocWangEngelTempFunction : DocGeneric
    {
        /// <summary>Number of temperature steps used to draw the curve.</summary>
        private const int numberOfPoints = 200;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocWangEngelTempFunction" /> class.
        /// </summary>
        public DocWangEngelTempFunction(IModel model) : base(model) { }

        /// <summary>
        /// Document the model: summary text, then the response curve and parameter table.
        /// </summary>
        public override List<ITag> Document(int none = 0)
        {
            Section section = GetSummaryAndRemarksSection(model);
            section.Add(new Paragraph(GetGraphAndTableHtml(), model));
            return new List<ITag>() { section };
        }

        /// <summary>
        /// Builds the HTML for the response curve (left) and the parameter table (right),
        /// laid out the same way as the XY pairs graphs.
        /// </summary>
        private string GetGraphAndTableHtml()
        {
            WangEngelTempFunction function = model as WangEngelTempFunction;

            // Table of the cardinal temperatures and shape parameters.
            DataTable table = new DataTable(model.Name);
            table.Columns.Add("Parameter", typeof(string));
            table.Columns.Add("Value", typeof(string));
            table.Rows.Add("Minimum temperature (°C)", function.MinTemp.ToString("0.0##"));
            table.Rows.Add("Optimum temperature (°C)", function.OptTemp.ToString("0.0##"));
            table.Rows.Add("Maximum temperature (°C)", function.MaxTemp.ToString("0.0##"));
            if (function.RefTemp > function.MinTemp && function.RefTemp < function.MaxTemp)
                table.Rows.Add("Reference temperature (°C)", function.RefTemp.ToString("0.0##"));
            else
                table.Rows.Add("Reference temperature (°C)", "not used");
            table.Rows.Add("Beta", function.Beta.ToString("0.0##"));

            Table tableTag = new Table(table, model);
            string tableMarkdown = WebDocs.ConvertToMarkdown(new List<ITag> { tableTag }, "", model, model);

            SKImage graphImage = WebDocs.GetGraphImage(CreateGraph(function), 600, 600, 192);
            string imgMarkdown = WebDocs.GetMarkdownImageFromSKImage(graphImage);

            string markdown = imgMarkdown + "\n" + tableMarkdown;

            MarkdownPipeline pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
            string html = Markdown.ToHtml(markdown, pipeline);
            html = html.Replace("<p>", "");
            html = html.Replace("</p>", "");

            html = WebDocs.AddCSSClasses(html);
            html = html.Replace("<img ", "<img style=\"width:40%;float:left;padding:0px;padding-left:6%;padding-right:4%\" ");
            html = html.Replace("<table ", "<table style=\"width:40%;float:left;margin-top:60px\" ");

            return $"<div class=\"docs-table-container\" style=\"margin-top:-50px\">\n{html}</div>\n";
        }

        /// <summary>
        /// Calculates f(T) from just below the minimum to just above the maximum temperature,
        /// using the model's own equation (ValueIndexed), so the graph always matches the model.
        /// </summary>
        private Graph CreateGraph(WangEngelTempFunction function)
        {
            // Extend the x axis a little either side so the zero values outside Tmin..Tmax are visible.
            double margin = 0.05 * (function.MaxTemp - function.MinTemp);
            double start = function.MinTemp - margin;
            double end = function.MaxTemp + margin;
            double step = (end - start) / numberOfPoints;

            double[] temperatures = new double[numberOfPoints + 1];
            double[] responses = new double[numberOfPoints + 1];
            for (int i = 0; i <= numberOfPoints; i++)
            {
                temperatures[i] = start + i * step;
                responses[i] = function.ValueIndexed(temperatures[i]);
            }

            string xName = "Temperature (°C)";
            string yName = "Relative rate f(T)";

            var series = new APSIM.Shared.Graphing.Series[1];
            series[0] = new APSIM.Shared.Graphing.LineSeries(model.Name,
                ColourUtilities.ChooseColour(4),
                false,
                temperatures,
                responses,
                new APSIM.Shared.Graphing.Line(APSIM.Shared.Graphing.LineType.Solid, APSIM.Shared.Graphing.LineThickness.Normal),
                new APSIM.Shared.Graphing.Marker(APSIM.Shared.Graphing.MarkerType.None, APSIM.Shared.Graphing.MarkerSize.Normal, 1),
                xName,
                yName
            );
            var xAxis = new APSIM.Shared.Graphing.Axis(xName, APSIM.Shared.Graphing.AxisPosition.Bottom, false, false);
            var yAxis = new APSIM.Shared.Graphing.Axis(yName, APSIM.Shared.Graphing.AxisPosition.Left, false, false);
            var legend = new APSIM.Shared.Graphing.LegendConfiguration(APSIM.Shared.Graphing.LegendOrientation.Vertical, APSIM.Shared.Graphing.LegendPosition.TopLeft, true);
            return new Graph("", model.FullPath, series, xAxis, yAxis, legend);
        }
    }
}
