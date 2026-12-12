using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="WaterType"/> instances available on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all water store types (e.g. tank, dam, bore) in the simulation")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Water/WaterStore.htm")]
    public class WaterStore : ResourceBaseWithTransactions
    {

    }
}
