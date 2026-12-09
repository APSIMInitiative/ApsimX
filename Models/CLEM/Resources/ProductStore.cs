using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="ProductStoreType"/> instances available on the farm.
    /// </summary>
    /// <remarks>
    /// These could include products stores such as manure, cotton, wool.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all products store types (e.g. wool, timber, manure) in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Products/ProductStore.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class ProductStore : ResourceBaseWithTransactions
    {

    }
}
