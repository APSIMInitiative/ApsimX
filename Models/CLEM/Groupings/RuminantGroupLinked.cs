using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.CLEM.Reporting;
using Models.Core;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Groupings
{
    ///<summary>
    /// Provides a link to an existing ruminant group to identify individual ruminants.
    ///</summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(ReportRuminantHerd))]
    [ValidParent(ParentType = typeof(SummariseRuminantHerd))]
    [ValidParent(ParentType = typeof(RuminantActivityControlledMating))]
    [ValidParent(ParentType = typeof(RuminantActivityFeed))]
    [ValidParent(ParentType = typeof(RuminantActivityHerdCost))]
    [ValidParent(ParentType = typeof(RuminantActivityManage))]
    [ValidParent(ParentType = typeof(RuminantActivityMarkForSale))]
    [ValidParent(ParentType = typeof(RuminantActivityMilking))]
    [ValidParent(ParentType = typeof(RuminantActivityMove))]
    [ValidParent(ParentType = typeof(RuminantActivityPredictiveStocking))]
    [ValidParent(ParentType = typeof(RuminantActivityPredictiveStockingENSO))]
    [ValidParent(ParentType = typeof(RuminantActivityShear))]
    [ValidParent(ParentType = typeof(RuminantActivityTag))]
    [ValidParent(ParentType = typeof(RuminantActivityPurchase))]
    [ValidParent(ParentType = typeof(RuminantActivityWean))]
    [ValidParent(ParentType = typeof(TransmuteRuminant))]
    [ValidParent(ParentType = typeof(ReportRuminantAttributeSummary))]
    [Description("This filter group provides a link to an existing ruminant group")]
    [HelpUri(@"Content/Features/Filters/Groups/RuminantGroupLinked.htm")]
    public class RuminantGroupLinked : RuminantGroup, IValidatableObject
    {
        /// <summary>Cached collection of groups available.</summary>
        [NonSerialized]
        private IEnumerable<RuminantGroup> groupsAvailable;
        
        /// <summary>Cached value used for linked group.</summary>
        [NonSerialized]
        private RuminantGroup linkedGroup;

        /// <summary>
        /// Gets or sets the name of an existing ruminant group to use.
        /// </summary>
        [Description("Existing ruminant group to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetAllRuminantGroupNames")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "An existing group must be selected")]
        public string ExistingGroupName { get; set; }

        /// <summary>Retrieves all available ruminant groups.</summary>
        private void GetAllRuminantGroupsAvailable()
        {
            var zone = Structure.FindParent<Zone>(recurse: true);
            groupsAvailable = Structure.FindChildren<RuminantGroup>(relativeTo: zone, recurse: true).Where(a => a.Enabled);
        }
        
        /// <summary>Provides all available ruminant group names.</summary>
        /// <returns>Provides the available ruminant group names.</returns>
        private List<string> GetAllRuminantGroupNames()
        {
            GetAllRuminantGroupsAvailable();
            return [.. groupsAvailable.Cast<Model>().Select(a => $"{a.Parent.Name}.{a.Name}")];
        }

        /// <summary>An event handler responding to <c>CLEMInitialise</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialise")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            GetAllRuminantGroupsAvailable();
            linkedGroup = groupsAvailable.Cast<Model>().Where(a => $"{a.Parent.Name}.{a.Name}" == ExistingGroupName).FirstOrDefault() as RuminantGroup;
        }

        /// <inheritdoc/>
        public override IEnumerable<T> Filter<T>(IEnumerable<T> source)
        {
            return linkedGroup.Filter<T>(source);
        }

        ///<inheritdoc/>
        public override bool Filter<T>(T item)
        {
            return linkedGroup.Filter<T>(item);
        }

        #region validation

        /// <inheritdoc/>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (linkedGroup is null)
            {
                string errorMsg;
                if (ExistingGroupName is null)
                {
                    errorMsg = "No existing filter group has been specified";
                }
                else
                {
                    errorMsg = $"The filter group [f={ExistingGroupName}] could not be found.{Environment.NewLine}Ensure the name matches the name of an enabled group in the simulation tree below the same ZoneCLEM";
                }

                yield return new ValidationResult(errorMsg, ["Linked filter group"]);
            }
        }
        #endregion
    }
}


