using System;
using System.Collections.Generic;
using System.Windows.Forms;
using QLTN.Forms;
using QLTN.Models;

namespace QLTN.Services
{
    /// <summary>
    /// Trung tâm điều phối việc chọn nhà, đảm bảo mọi form cập nhật đồng bộ.
    /// </summary>
    public static class HouseSelectionManager
    {
        private static readonly List<Action> cleanupHandlers = new List<Action>();
        private static House currentHouse;

        /// <summary>
        /// Raised when the current house changes.
        /// </summary>
        public static event Action<House> HouseChanged;

        /// <summary>
        /// Raised when the list of houses should be reloaded (create/update/delete).
        /// </summary>
        public static event Action HousesChanged;

        public static House CurrentHouse => currentHouse;

        public static void SetSelectedHouse(House house)
        {
            currentHouse = house;
            HouseChanged?.Invoke(currentHouse);
        }

        public static void NotifyHouseListChanged()
        {
            HousesChanged?.Invoke();
        }

        public static void Register(Form owner, IHouseAware observer)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (observer == null)
            {
                throw new ArgumentNullException(nameof(observer));
            }

            void OnChanged(House house) => observer.OnHouseChanged(house);
            HouseChanged += OnChanged;
            observer.OnHouseChanged(currentHouse);

            void Cleanup(object _, EventArgs __)
            {
                HouseChanged -= OnChanged;
                if (observer.WantsHouseListNotifications)
                {
                    HousesChanged -= observer.OnHouseListChanged;
                }
                owner.FormClosed -= Cleanup;
                owner.Disposed -= Cleanup;
            }

            if (observer.WantsHouseListNotifications)
            {
                HousesChanged += observer.OnHouseListChanged;
            }

            owner.FormClosed += Cleanup;
            owner.Disposed += Cleanup;
            cleanupHandlers.Add(() => Cleanup(null, EventArgs.Empty));
        }

        public static void Reset()
        {
            foreach (Action cleanup in cleanupHandlers)
            {
                cleanup();
            }

            cleanupHandlers.Clear();
            currentHouse = null;
        }
    }
}
