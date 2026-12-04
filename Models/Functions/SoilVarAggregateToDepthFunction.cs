using APSIM.Core;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Interfaces;
using Models.Soils;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Models.Functions
{
    /// <summary>
    /// Return child function value aggregated to a specified depth (mm).
    /// The layer structure should match the simulations [Soil].Physical component.
    /// No partial layers are considered - the entire layer containing the bottom 
    /// depth is used.
    /// </summary>
    [Serializable]
    [Description("Return child function value aggregated to a specified depth.")]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class SoilVarAggregateToDepthFunction : Model, IFunction
    {
        [Link]
        IPhysical soilPhysical = null;

        /// <summary>The child functions</summary>
        [Link(Type = LinkType.Child)]
        IFunction ValueInLayer = null;

        /// <summary>The depth of the bottom of the slice</summary>
        [Units("mm")]
        [Description("Depth of the bottom of profile slice to aggregate")]
        public double BottomDepth { get; set; }

        /// <summary>Method used to aggregate sub daily values</summary>
        [Description("Method used to aggregate sub daily temperature function")]
        public AggregationMethod aggregationMethod { get; set; }

        /// <summary>Method used to aggregate sub daily values</summary>
        public enum AggregationMethod
        {
            /// <summary>Return average of sub daily values</summary>
            Average,
            /// <summary>Return sum of sub daily values</summary>
            Sum
        }

        private int bottomLayer = 0;

        [EventSubscribe("StartOfSimulation")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            if (BottomDepth < 0)
            {
                throw new ArgumentException($"{Name}: Depth must be greater than 0 (found {BottomDepth} mm).");
            }
            bottomLayer = SoilUtilities.LayerIndexOfDepth(soilPhysical.Thickness, BottomDepth);
        }

        /// <summary>Gets the value.</summary>
        /// <value>The value.</value>
        /// <exception cref="System.Exception">
        /// </exception>
        public double Value(int arrayIndex = -1)
        {
            if (aggregationMethod == AggregationMethod.Average)
            {
                double depthWeightedSum = 0;
                double accumDepth = 0;

                for (int i = 0; i <= bottomLayer; i++)
                {
                    accumDepth += soilPhysical.Thickness[i];
                    if (accumDepth > BottomDepth)
                    {
                        var frac = (accumDepth - BottomDepth) / soilPhysical.Thickness[i];
                        depthWeightedSum += ValueInLayer.Value(i) * soilPhysical.Thickness[i] * frac;
                    } else
                    {
                        depthWeightedSum += ValueInLayer.Value(i) * soilPhysical.Thickness[i];
                    }
                }
                return depthWeightedSum / accumDepth;
            }

            if (aggregationMethod == AggregationMethod.Sum)
            {
                double accumVar = 0;
                for (int i = 0; i <= bottomLayer; i++)
                {
                    accumVar += ValueInLayer.Value(i);
                }
                return accumVar;
            }

            else { throw new Exception("Select aggregation method"); }
        }
    }
}
