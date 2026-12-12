using Models.Core;
using System;
using APSIM.Core;

namespace Models.CLEM.Extras
{
    /// <summary>
    /// Represents a CLEM specific folder component that transfers CLEM logic and functionality through the simulation tree structure.
    /// </summary>
    [ViewName("UserInterface.Views.FolderView")]
    [PresenterName("UserInterface.Presenters.FolderPresenter")]
    [Serializable]
    [ValidParent(ParentType = typeof(ZoneCLEM))]
    public class CLEMFolder: Folder, IScopedModel
    {
    }
}
