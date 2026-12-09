using Models.CLEM.Extras;
using Models.Core;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents holds all ruminant parameters sub-models.
    ///</summary> 
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(RuminantType))]
    [Description("Manages all ruminant parameters")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class RuminantParametersHolder: CLEMModel
    {
        /// <summary>
        /// Gets or sets a value specifying if summary ruminant parameters are displayed in the descriptive summary.
        /// </summary>
        [Description("Display summary parameters in descriptive summary")]
        [Category("Summary", "General")]
        public bool DisplaySummaryParameters { get; set; } = true;

    }
}
