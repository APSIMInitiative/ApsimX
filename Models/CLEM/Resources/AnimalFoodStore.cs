using Models.CLEM.Extras;
using Models.Core;
using Models.Core.Attributes;
using System;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="AnimalFoodStoreType"/> instances available on the farm.
    /// </summary>
    /// <remarks>
    /// This component is supplied as a child of the <see cref="ResourcesHolder"/> in the simulation tree structure.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all animal food store types in the simulation")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/AnimalFoodStore/AnimalFoodStore.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    public class AnimalFoodStore : ResourceBaseWithTransactions
    {

    }
}
