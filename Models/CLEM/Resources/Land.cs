using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="LandType"/> instances available on the farm.
    /// </summary>
    /// <remarks>
    /// Note: The different LandTypes represent different soil or land classification that may result in different
    /// production outcomes. These do not neccessarily relate to different land uses by activities (i.e. paddocks,
    /// fields) as these can be provided from a single LandType.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all land types in the simulation")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Land/Land.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class Land : ResourceBaseWithTransactions
    {
        /// <summary>The change occurred value.</summary>
        private bool changeOccurred = false;

        /// <summary>
        /// Gets or sets the unit of area to be used in this simulation.
        /// </summary>
        [Description("Unit of area to be used in this simulation")]
        [Required]
        public string UnitsOfArea { get; set; } = "hectares";

        /// <summary>
        /// Gets or sets the conversion of unit of area to hectares (10,000 square metres).
        /// </summary>
        [Description("Unit of area conversion to hectares")]
        [Required, GreaterThanEqualValue(0)]
        public double UnitsOfAreaToHaConversion { get; set; } = 1;

        /// <summary>
        /// Provides a method with argument to test.
        /// </summary>
        /// <param name="txt">The txt.</param>
        /// <param name="intarg">The intarg.</param>
        /// <param name="doublearg">The doublearg.</param>
        /// <returns>The <see cref="string"/> value.</returns>
        public static string TestMethod(string txt, int intarg, double doublearg)
        {
            return "string:" + txt + "_int:" + intarg.ToString() + "_double:" + doublearg.ToString();
        }

        /// <summary>
        /// Initialises a new instance of the <see cref="Land"/> class with the specified parameters.
        /// </summary>
        public Land()
        {
            ReportedLandAllocation = new LandActivityAllocation();
        }

        /// <summary>
        /// Gets or sets the land allocation details for reporting.
        /// </summary>
        [JsonIgnore]
        public LandActivityAllocation ReportedLandAllocation { get; set; }

        /// <summary>An event handler responding to <c>CLEMStartOfTimeStep</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("CLEMStartOfTimeStep")]
        private void OnCLEMStartOfTimeStep(object sender, EventArgs e)
        {
            foreach (LandType childModel in Structure.FindChildren<LandType>())
            {
                double total = 0;
                if (childModel.AllocatedActivitiesList != null)
                {
                    foreach (LandActivityAllocation item in childModel.AllocatedActivitiesList)
                    {
                        ReportedLandAllocation = item;
                        if (changeOccurred)
                            OnAllocationReported(new EventArgs());
                    }
                    total = childModel.AllocatedActivitiesList.Sum(a => a.LandAllocated);
                }
                if (changeOccurred && childModel.LandArea - total > 0)
                {
                    ReportedLandAllocation = new LandActivityAllocation()
                    {
                        ActivityName = "Unallocated",
                        LandName = childModel.Name,
                        LandAllocated = childModel.LandArea - total
                    };
                    OnAllocationReported(new EventArgs());
                }
            }
            changeOccurred = false;
        }

        /// <summary>
        /// Provides override base event.
        /// </summary>
        /// <param name="e">The e.</param>
        protected void OnAllocationReported(EventArgs e)
        {
            AllocationReported?.Invoke(this, e);
        }

        /// <summary>
        /// Override base event.
        /// </summary>
        public event EventHandler AllocationReported;
    }
}


