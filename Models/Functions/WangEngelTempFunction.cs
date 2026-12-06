using System;
using APSIM.Core;
using Models.Core;
using Models.Interfaces;

namespace Models.Functions
{
    /// <summary>
    /// Calculated using a Wang and Engel beta function which has a value of zero
    /// below the specified minimum temperature, increasing to a maximum value at
    /// a given optimum temperature, and  decreasing to zero again at a given
    /// maximum temperature ([WangEngel1998]).
    /// </summary>
    [Serializable]
    [Description("Calculates relative temperature response")]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class WangEngelTempFunction : Model, IFunction, IIndexedFunction
    {

        /// <summary>Minimum Temperature.</summary>
        [Description("Minimum Temperature")]
        public double MinTemp { get; set; }
        /// <summary>Optimum Temperature</summary>
        [Description("Optimum Temperature")]
        public double OptTemp { get; set; }
        /// <summary>Maximum Temperature</summary>
        [Description("Maximum Temperature")]
        public double MaxTemp { get; set; }
        /// <summary>Reference temperature at which the function returns 1; ignored if outside MinTemp to MaxTemp.</summary>
        [Description("Reference Temperature (MinTemp<RefTemp<MaxTemp)")]
        public double RefTemp { get; set; }

        /// <summary>The beta. Result is raised to this power.</summary>
        [Description("Beta smoothing factor (0-1).")]
        public double Beta { get; set; } = 1.0;

        /// <summary>The met data</summary>
        [Link]
        protected IWeather MetData = null;

        /// <summary>The maximum temperature weighting</summary>
        [Description("Maximum Temperature Weighting")]
        public double MaximumTemperatureWeighting { get; set; }

        /// <summary>Gets the value.</summary>
        public double Value(int arrayIndex = -1)
        {
            double Tav = MaximumTemperatureWeighting * MetData.MaxT + (1 - MaximumTemperatureWeighting) * MetData.MinT;
            return ValueIndexed(Tav);
        }

        /// <summary>Gets the optional units</summary>
        [Description("The optional units of the constant")]
        public string Units { get; set; }

        /// <summary>
        /// returns result of Wang Eagle beta function for given temperature
        /// </summary>
        /// <param name="T">Given temperature</param>
        /// <returns></returns>
        public double ValueIndexed(double T)
        {
            double RelEff = 0.0;
            double RelEffRefTemp = 1.0;
            double p = 0.0;

            // Even if Beta is set to 0 we still want to return 0 if the T is out of range.
            if (T < MinTemp || T > MaxTemp)
                return 0;

            p = Math.Log(2.0) / Math.Log((MaxTemp - MinTemp) / (OptTemp - MinTemp));
            RelEff = (2 * Math.Pow(T - MinTemp, p) * Math.Pow(OptTemp - MinTemp, p) - Math.Pow(T - MinTemp, 2 * p)) / Math.Pow(OptTemp - MinTemp, 2 * p);

            if ((RefTemp > MinTemp) && (RefTemp < MaxTemp))
            {
                p = Math.Log(2.0) / Math.Log((MaxTemp - MinTemp) / (OptTemp - MinTemp));
                RelEffRefTemp = (2 * Math.Pow(RefTemp - MinTemp, p) * Math.Pow(OptTemp - MinTemp, p) - Math.Pow(RefTemp - MinTemp, 2 * p)) / Math.Pow(OptTemp - MinTemp, 2 * p);
            }

            return Math.Pow(RelEff / RelEffRefTemp, Beta);
        }
    }
}
