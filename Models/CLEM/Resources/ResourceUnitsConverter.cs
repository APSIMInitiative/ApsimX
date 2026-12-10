using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.IO;

namespace Models.CLEM.Resources
{
    ///<summary>
    /// Represents the details needed to convert units of a resource type.
    ///</summary> 
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(AnimalFoodStoreType))]
    [ValidParent(ParentType = typeof(EquipmentType))]
    [ValidParent(ParentType = typeof(GrazeFoodStoreType))]
    [ValidParent(ParentType = typeof(GreenhouseGasesType))]
    [ValidParent(ParentType = typeof(HumanFoodStoreType))]
    [ValidParent(ParentType = typeof(LandType))]
    [ValidParent(ParentType = typeof(OtherAnimalsType))]
    [ValidParent(ParentType = typeof(ProductStoreType))]
    [ValidParent(ParentType = typeof(ProductStoreTypeManure))]
    [ValidParent(ParentType = typeof(WaterType))]
    [Description("Provides details to convert resource type to different units")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/UnitsConverter.htm")]

    public class ResourceUnitsConverter : CLEMModel
    {
        /// <summary>
        /// Gets or sets the conversion factor.
        /// </summary>
        [Description("Conversion factor")]
        public double Factor { get; set; }

        /// <summary>
        /// Gets or sets the units of converted resource.
        /// </summary>
        [Description("Units")]
        public string Units { get; set; }

    }
}
