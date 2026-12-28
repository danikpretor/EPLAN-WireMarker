using System;
using Eplan.EplApi.ApplicationFramework;
using Eplan.EplApi.Gui;

namespace WireMarker.Eplan.AddIn
{
    /// <summary>
    /// Точка входа Add-in EPLAN 2.9. Регистрирует действие диагностики и команду меню
    /// «WireMarker → Диагностика». Повторное добавление команды в одной сессии исключено.
    /// </summary>
    public sealed class WireMarkerAddIn : IEplAddIn
    {
        private static readonly object MenuSync = new object();
        private static uint? _menuCommandId;

        public bool OnRegister(ref bool bLoadOnStart)
        {
            bLoadOnStart = true;
            return true;
        }

        public bool OnUnregister()
        {
            RemoveMenu();
            return true;
        }

        public bool OnInit()
        {
            return true;
        }

        public bool OnInitGui()
        {
            EnsureMenu();
            return true;
        }

        public bool OnExit()
        {
            RemoveMenu();
            return true;
        }

        private static void EnsureMenu()
        {
            lock (MenuSync)
            {
                if (_menuCommandId.HasValue)
                {
                    return;
                }

                Menu menu = new Menu();
                try
                {
                    _menuCommandId = menu.AddMainMenu(
                        "WireMarker",
                        Menu.MainMenuName.eMainMenuUtilities,
                        "Диагностика",
                        WireMarkerActionNames.Diagnostics,
                        "Диагностика соединений WireMarker (только чтение)",
                        int.MaxValue);
                }
                finally
                {
                    menu.Dispose();
                }
            }
        }

        private static void RemoveMenu()
        {
            lock (MenuSync)
            {
                if (!_menuCommandId.HasValue)
                {
                    return;
                }

                uint commandId = _menuCommandId.Value;
                _menuCommandId = null;
                try
                {
                    Menu menu = new Menu();
                    try
                    {
                        menu.RemoveMenuItem(commandId);
                    }
                    finally
                    {
                        menu.Dispose();
                    }
                }
                catch
                {
                    // При завершении EPLAN меню может быть уже недоступно.
                }
            }
        }
    }
}
