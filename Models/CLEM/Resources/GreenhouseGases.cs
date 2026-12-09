using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="GreenhouseGasTypes"/> storing emissions on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all greehouse gas types in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Greenhouse gases/GreenhouseGases.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class GreenhouseGases : ResourceBaseWithTransactions
    {

    }
}
