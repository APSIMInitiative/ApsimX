using Models.CLEM.Extras;
using Models.CLEM.Activities;
using Models.Core;
using Models.Core.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Provides a link to an existing labour group to identify individuals from <c href="Labour">Labour</c>.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(LabourRequirement))]
    [ValidParent(ParentType = typeof(LabourRequirementNoUnitSize))]
    [ValidParent(ParentType = typeof(LabourGroup))]
    [ValidParent(ParentType = typeof(TransmuteLabour))]
    [Description("This filter group provides a link to an existing labour group")]
    [Version(1, 0, 1, "")]
    [HelpUri(@"Content/Features/Filters/Groups/LabourGroupLinked.htm")]
    public class LabourGroupLinked : LabourGroup, IValidatableObject
    {
        /// <summary>Cached collection of groups available.</summary>
        [NonSerialized]
        private IEnumerable<LabourGroup> groupsAvailable;
        
        /// <summary>Cached value used for linked group.</summary>
        [NonSerialized]
        private LabourGroup linkedGroup;

        /// <summary>
        /// Gets or sets the name of an existing labour group to use.
        /// </summary>
        [Description("Existing labour group to use")]
        [Core.Display(Type = DisplayType.DropDown, Values = "GetAllLabourGroupNames")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "An existing group must be selected")]
        public string ExistingGroupName { get; set; }

        /// <summary>Retrieves all available labour groups.</summary>
        private void GetAllLabourGroupsAvailable()
        {
            var zone = Structure.FindParent<Zone>(recurse: true);
            groupsAvailable = Structure.FindChildren<LabourGroup>(relativeTo: zone, recurse: true).Where(a => a.Enabled);
        }

        /// <summary>Provides all available labour group names.</summary>
        /// <returns>Provides the available labour group names.</returns>
        private List<string> GetAllLabourGroupNames()
        {
            GetAllLabourGroupsAvailable();
            return [.. groupsAvailable.Cast<Model>().Select(a => $"{a.Parent.Name}.{a.Name}")];
        }

        /// <summary>An event handler responding to <c>CLEMInitialiseActivity</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("CLEMInitialiseActivity")]
        private void OnCLEMInitialiseActivity(object sender, EventArgs e)
        {
            GetAllLabourGroupsAvailable();
            linkedGroup = groupsAvailable.Cast<Model>().Where(a => $"{a.Parent.Name}.{a.Name}" == ExistingGroupName).FirstOrDefault() as LabourGroup;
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
                    errorMsg = $"The filter group [f={ExistingGroupName}] could not be found.{Environment.NewLine}Ensure the name matches the name of an enabled group in the simulation tree below the same [ZoneCLEM]";
                }

                yield return new ValidationResult(errorMsg, ["Linked filter group"]);
            }
        }
        #endregion

    }
}


