using Models.CLEM.Extras;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Models.Core.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models.CLEM.Activities
{
    /// <summary>Provides grazing for all ruminants.</summary>
    /// <remarks>
    /// <para>This activity will manage all grazing by dynamically creating the range of <c>
    /// RuminantActivityGrazePastureHerd</c> activities needed to represent the system.</para>
    /// <para>Individuals will graze based on their location defined by other activities such as <c>
    /// RuminantActivityMove</c>.</para>
    /// </remarks>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(CLEMActivityBase))]
    [ValidParent(ParentType = typeof(ActivitiesHolder))]
    [ValidParent(ParentType = typeof(ActivityFolder))]
    [Description("Perform grazing of all herds and pastures (paddocks)")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Activities/Ruminant/RuminantGraze.htm")]
    public class RuminantActivityGrazeAll : CLEMRuminantActivityBase, IValidatableObject
    {
        /// <summary>
        /// Gets or sets number of hours grazed.
        /// </summary>
        /// <remarks>
        /// Number of hours grazed based on 8 hour grazing days.
        /// </remarks>
        [Description("Number of hours grazed")]
        [Required, Range(0, 8, ErrorMessage = "Value based on maximum 8 hour grazing day"), GreaterThanValue(0)]
        public double HoursGrazed { get; set; } = 8;

        /// <summary>
        /// An event handler responding to <c>Commencing</c> for the dynamic creation of paddock grazing activity
        /// components.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        /// <remarks>
        /// This is performed early in the model initialisation process during the <c>Clock.Commencing</c> event to
        /// ensure components are created before needing to be initialised.
        /// </remarks>
        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            GrazeFoodStore grazeFoodStore = Resources.FindResourceGroup<GrazeFoodStore>();
            if (grazeFoodStore is null)
            {
                Summary.WriteMessage(this, $"No GrazeFoodStore is available for the ruminant grazing activity [a={Name}]!", MessageType.Error);
                return;
            }

            // create activity for each pasture type (not common land) and breed at startup
            bool newPastureAdded = false;
            Guid nextUID = ActivitiesHolder.AddToGuID(this.UniqueID, 1);
            foreach (IGrazeFoodStoreType pastureType in Structure.FindChildren<IGrazeFoodStoreType>(relativeTo: grazeFoodStore).Where(a => a is not CommonLandFoodStoreType))  //grazeFoodStore.Children.Where(a => a.GetType().isin == typeof(IGrazeFoodStoreType) || a.GetType() == typeof(CommonLandFoodStoreType)))
            {
                newPastureAdded = true;
                var newGrazePasture = new RuminantActivityGrazePasture(this, pastureType, "", nextUID)
                {
                    OnPartialResourcesAvailableAction = OnPartialResourcesAvailableAction
                };
                Structure.AddChild(newGrazePasture);
                Links links = new();
                links.Resolve(newGrazePasture as IModel, true, recurse: false);
                var apsimEvents = new Events(newGrazePasture);
                apsimEvents.ConnectEvents();
                apsimEvents.PublishToModelAndChildren("Commencing", [newGrazePasture, new EventArgs()]);
                nextUID = ActivitiesHolder.AddToGuID(nextUID, 1);
            }

            if (newPastureAdded)
            {
                var activities = Structure.FindParent<Simulation>(recurse: true);
                var apsimEvents = new Events(activities);
                apsimEvents.ReconnectEvents("CLEMEvents", "CLEMGetResourcesRequired");
            }
        }

        /// <inheritdoc/>
        /// <param name="argument">Provides the argument value.</param>
        public override void PerformTasksForTimestep(double argument = 0)
        {
            if (Status != ActivityStatus.Partial && Status != ActivityStatus.Critical)
            {
                Status = ActivityStatus.NoTask;
            }

            return;
        }

        #region validation
        /// <inheritdoc/>
        /// <param name="validationContext">Provides the validationContext value.</param>
        /// <returns>Provides the resulting value.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // single grazeall
            if(Structure.FindChildren<RuminantActivityGrazeAll>(relativeTo: ActivitiesHolder, recurse: true).Count() > 1)
            {
                yield return new ValidationResult($"Only one [a=RuminantActivityGrazeAll] is permitted per [CLEM] component{Environment.NewLine}The GrazeAll activity will manage all possible grazing on the farm", ["Ruminant graze all activity"]);
            }
        }
        #endregion
    }
}
