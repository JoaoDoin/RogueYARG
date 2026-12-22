using System;
using System.Collections.Generic;
using YARG.Core.Input;
using YARG.Menu.Navigation;

namespace YargTourMode.UI
{
    /// <summary>
    /// Pushes/pops a dedicated NavigationScheme onto YARG's Navigator so guitar controllers
    /// (Strum Up/Down, Green/Red/Yellow/Blue/Orange) drive Tour Mode screens cleanly without leaking
    /// inputs to the underlying MainMenu.
    /// </summary>
    public static class TourNavigationHelper
    {
        private static bool _isPushed;
        private static Action _onUp;
        private static Action _onDown;
        private static Action _onLeft;
        private static Action _onRight;
        private static Action _onConfirm;
        private static Action _onBack;
        private static Action _onYellow;
        private static Action _onBlue;
        private static Action _onOrange;
        private static Action _globalOrange;

        private static bool _modalActive;
        private static Action _modalConfirm;
        private static Action _modalCancel;

        public static void SetHandlers(
            Action onUp = null,
            Action onDown = null,
            Action onLeft = null,
            Action onRight = null,
            Action onConfirm = null,
            Action onBack = null,
            Action onYellow = null,
            Action onBlue = null,
            Action onOrange = null)
        {
            _onUp = onUp;
            _onDown = onDown;
            _onLeft = onLeft;
            _onRight = onRight;
            _onConfirm = onConfirm;
            _onBack = onBack;
            _onYellow = onYellow;
            _onBlue = onBlue;
            _onOrange = onOrange;

            PushIfNeeded();
        }

        public static void SetGlobalOrangeHandler(Action handler)
        {
            _globalOrange = handler;
        }

        public static void PushModal(Action onConfirm, Action onCancel)
        {
            _modalActive = true;
            _modalConfirm = onConfirm;
            _modalCancel = onCancel;
            PushIfNeeded();
        }

        public static void PopModal()
        {
            _modalActive = false;
            _modalConfirm = null;
            _modalCancel = null;
        }

        public static void PushIfNeeded()
        {
            if (_isPushed || Navigator.Instance == null)
                return;

            var entries = new List<NavigationScheme.Entry>
            {
                new NavigationScheme.Entry(MenuAction.Up, "Up", () => { if (!_modalActive) _onUp?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Down, "Down", () => { if (!_modalActive) _onDown?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Left, "Left", () => { if (!_modalActive) _onLeft?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Right, "Right", () => { if (!_modalActive) _onRight?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Green, "Confirm", () => { if (_modalActive) _modalConfirm?.Invoke(); else _onConfirm?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Red, "Back", () => { if (_modalActive) _modalCancel?.Invoke(); else _onBack?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Yellow, "Action1", () => { if (!_modalActive) _onYellow?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Blue, "Action2", () => { if (!_modalActive) _onBlue?.Invoke(); }, null, null, 0f, true),
                new NavigationScheme.Entry(MenuAction.Orange, "Action3", () => { if (!_modalActive) (_onOrange ?? _globalOrange)?.Invoke(); }, null, null, 0f, true)
            };

            var scheme = new NavigationScheme(entries, allowsMusicPlayer: false, suppressHelpBar: true);
            Navigator.Instance.PushScheme(scheme);
            _isPushed = true;
        }

        public static void PopIfPushed()
        {
            if (!_isPushed) return;
            _isPushed = false;

            _onUp = null;
            _onDown = null;
            _onLeft = null;
            _onRight = null;
            _onConfirm = null;
            _onBack = null;
            _onYellow = null;
            _onBlue = null;
            _onOrange = null;
            _modalActive = false;
            _modalConfirm = null;
            _modalCancel = null;

            try
            {
                if (Navigator.Instance != null)
                    Navigator.Instance.PopScheme();
            }
            catch
            {
                // Ignore if Navigator is being destroyed during scene unload
            }
        }
    }
}
