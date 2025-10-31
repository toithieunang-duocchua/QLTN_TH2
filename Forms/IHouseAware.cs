using QLTN.Models;

namespace QLTN.Forms
{
    public interface IHouseAware
    {
        /// <summary>
        /// Called when the selected house changes.
        /// </summary>
        void OnHouseChanged(House selectedHouse);

        /// <summary>
        /// Should return true if the implementer wants to be notified when the house list changes.
        /// </summary>
        bool WantsHouseListNotifications { get; }

        /// <summary>
        /// Called when the list of houses is refreshed (create/update/delete).
        /// </summary>
        void OnHouseListChanged();
    }
}
