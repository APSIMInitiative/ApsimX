using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="HumanFoodStoreType"/> providing the food designated
    /// for household to eat (eg. grain, tree crops etc.) on the farm.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all human food store types in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Human food store/HumanFoodStore.htm")]
    public class HumanFoodStore : ResourceBaseWithTransactions
    {

    }

}
