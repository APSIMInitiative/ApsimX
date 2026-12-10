using Models.CLEM.Reporting;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents the resource group that manages all <see cref="GrazeFoodStoreType"/> instances available on the farm.
    /// </summary>
    /// <remarks>
    /// This represents all the paddocks availabe to be managed and grazed.
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ResourcesHolder))]
    [Description("Resource group for all graze food store types (pastures) in the simulation.")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Resources/Graze food store/GrazeFoodStore.htm")]
    public class GrazeFoodStore : ResourceBaseWithTransactions
    {
        /// <summary>
        /// A list of the <see cref="GrazeFoodStoreType"/> managed.
        /// </summary>
        [JsonIgnore]
        public List<GrazeFoodStoreType> Items;

        /// <summary>
        /// Ecological indicators calculated event.
        /// </summary>
        public event EventHandler EcologicalIndicatorsCalculated;

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        private new void OnSimulationCommencing(object sender, EventArgs e)
        {
            Items = [];

            foreach (IModel childModel in Structure.FindChildren<IModel>())
            {
                switch (childModel.GetType().ToString())
                {
                    case "Models.CLEM.Resources.GrazeFoodStoreType":
                        GrazeFoodStoreType grazefood = childModel as GrazeFoodStoreType;
                        grazefood.EcologicalIndicatorsCalculated += Resource_EcologicalIndicatorsCalculated;
                        Items.Add(grazefood);
                        break;
                    default:
                        break;
                }
            }
        }

        /// <summary>An event handler responding to <c>Completed</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The e.</param>
        [EventSubscribe("Completed")]
        private new void OnSimulationCompleted(object sender, EventArgs e)
        {
            foreach (GrazeFoodStoreType childModel in Structure.FindChildren<GrazeFoodStoreType>())
            {
                childModel.EcologicalIndicatorsCalculated -= Resource_EcologicalIndicatorsCalculated;
            }

            Items?.Clear();
            Items = null;
        }

        #region Ecological Indicators calculated

        /// <summary>Handles ecological indicator calculation updates.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The Event Arguments to use.</param>
        private void Resource_EcologicalIndicatorsCalculated(object sender, EventArgs e)
        {
            LastEcologicalIndicators = (e as EcolIndicatorsEventArgs).Indicators;
            OnEcologicalIndicatorsCalculated(e);
        }

        /// <summary>
        /// Provides an ecological indicators calculated event.
        /// </summary>
        /// <param name="e">The Event Arguments to use.</param>
        protected void OnEcologicalIndicatorsCalculated(EventArgs e)
        {
            EcologicalIndicatorsCalculated?.Invoke(this, e);
        }

        /// <summary>
        /// Gets or sets the last calculation of ecological indicators.
        /// </summary>
        [JsonIgnore]
        public EcologicalIndicators LastEcologicalIndicators { get; set; }

        #endregion
    }
}


