using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.IO;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the parameters for the Grow Protein and Fat activity.
    /// </summary>
    /// <remarks>
    /// All default values are provided for Bos taurus cattle with Bos indicus values provided as a comment.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyCategorisedView")]
    [PresenterName("UserInterface.Presenters.PropertyCategorisedPresenter")]
    [ValidParent(ParentType = typeof(RuminantParametersHolder))]
    [Description("Ruminant parameters holder for GrowPF parameters")]
    [HelpUri(@"Content/Features/Resources/Ruminants/RuminantParametersGrowPF.htm")]
    [MinimumTimeStepPermitted(TimeStepTypes.Daily)]
    [ModelAssociations(associatedModels: [typeof(RuminantParametersGrowPFCACRD), typeof(RuminantParametersGrowPFCD), typeof(RuminantParametersGrowPFCG), typeof(RuminantParametersGrowPFCI), typeof(RuminantParametersGrowPFCKCL), typeof(RuminantParametersGrowPFCM), typeof(RuminantParametersGrowPFCP)],
        associationStyles: [ModelAssociationStyle.Descendent, ModelAssociationStyle.Descendent, ModelAssociationStyle.Descendent, ModelAssociationStyle.Descendent, ModelAssociationStyle.Descendent, ModelAssociationStyle.Descendent, ModelAssociationStyle.Child],
        SingleInstance = true)]
    public class RuminantParametersGrowPF : CLEMModel, ICloneable, ISubParameters
    {
        /// <summary>
        /// Provides create copy of this class.
        /// </summary>
        /// <returns>The <see cref="object"/> value.</returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone()
        {
            throw new NotImplementedException();
        }
    }
}
