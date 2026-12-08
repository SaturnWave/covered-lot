using System;
using System.Collections.Generic;
using PuzzleCore;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;
using Object = UnityEngine.Object;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The bot's finger: a touchscreen of its own in the Input System, whose touches take the game's own input path, the
    /// project-wide UI actions that the Input System's UI Toolkit provider reads, as a finger on the phone does. While it
    /// lives, every other pointer (mouse, pen, a real touchscreen, one plugged in meanwhile) is disabled, so no real touch
    /// or click reaches the game; and the Input System keeps its devices whatever has the focus (IgnoreFocus) and, in the
    /// editor, gives the game every device's input whichever window is focused, as a batch-mode run has no Game view, and
    /// UI Toolkit takes the touches though the editor has no focus (<see cref="UiFocusGate"/>). The settings are changed on
    /// a copy of the project's, so no asset is touched. Each press is a new touch, with an id of
    /// its own; a queued touch reaches the game in the Input System's next update. Dispose takes the touchscreen away and
    /// puts the pointers and the settings back; when the project has no settings asset, the settings were the Input System's
    /// temporary defaults, which it destroys once they are replaced, so fresh defaults like them go back in their place.
    /// </summary>
    internal sealed class BotFinger : IDisposable
    {
        private const string DeviceName = "CoveredLotBotFinger";

        private readonly Touchscreen _touchscreen;
        private readonly InputSettings _settingsBefore;
        private readonly InputSettings _runSettings;
        private readonly List<InputDevice> _silenced;
        private readonly UiFocusGate _uiFocus;

        /// <summary>The id of the touch now or last down; the Input System reads id 0 as no touch, so the first is 1.</summary>
        private int _touchId;

        /// <summary>Where the finger is while it is down; None while it is up.</summary>
        private Option<TouchPoint> _held = Option.None<TouchPoint>();

        private bool _disposed;

        private BotFinger(Touchscreen touchscreen, InputSettings settingsBefore, InputSettings runSettings, List<InputDevice> silenced, UiFocusGate uiFocus)
        {
            _touchscreen = touchscreen;
            _settingsBefore = settingsBefore;
            _runSettings = runSettings;
            _silenced = silenced;
            _uiFocus = uiFocus;
        }

        public bool IsDown => _held.HasValue;

        /// <summary>
        /// Adds the finger's touchscreen, silencing every other pointer, under settings that let its touches through. The
        /// gate opens first, as it is the one step that may throw, so a throw leaves nothing changed.
        /// </summary>
        public static BotFinger Add()
        {
            UiFocusGate uiFocus = UiFocusGate.Open();
            InputSettings before = InputSystem.settings;
            InputSettings run = Object.Instantiate(before);
            run.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            run.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = run;

            var silenced = new List<InputDevice>();
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Pointer && device.enabled)
                {
                    InputSystem.DisableDevice(device);
                    silenced.Add(device);
                }
            }

            var finger = new BotFinger(InputSystem.AddDevice<Touchscreen>(DeviceName), before, run, silenced, uiFocus);
            InputSystem.onDeviceChange += finger.SilenceANewPointer;
            return finger;
        }

        /// <summary>Puts the finger down at the point: a new touch begins there.</summary>
        public void Down(TouchPoint at)
        {
            if (_held.HasValue)
            {
                throw new InvalidOperationException("The bot's finger is down already.");
            }

            _touchId++;
            Queue(at, InputTouchPhase.Began);
            _held = Option.Some(at);
        }

        /// <summary>Moves the finger, which is down, to the point.</summary>
        public void MoveTo(TouchPoint at)
        {
            if (!_held.HasValue)
            {
                throw new InvalidOperationException("The bot's finger moves only while it is down.");
            }

            Queue(at, InputTouchPhase.Moved);
            _held = Option.Some(at);
        }

        /// <summary>Lifts the finger, which is down, where it is: its touch ends.</summary>
        public void Up()
        {
            if (!_held.TryGet(out TouchPoint at))
            {
                throw new InvalidOperationException("The bot's finger is up already.");
            }

            Queue(at, InputTouchPhase.Ended);
            _held = Option.None<TouchPoint>();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            InputSystem.onDeviceChange -= SilenceANewPointer;
            if (_touchscreen.added)
            {
                InputSystem.RemoveDevice(_touchscreen);
            }

            foreach (InputDevice device in _silenced)
            {
                if (device.added)
                {
                    InputSystem.EnableDevice(device);
                }
            }

            InputSystem.settings = _settingsBefore != null ? _settingsBefore : TemporaryDefaults();
            if (_runSettings != null)
            {
                Object.Destroy(_runSettings);
            }

            _uiFocus.Dispose();
        }

        /// <summary>Settings as the Input System makes them when the project has none: defaults, hidden and never saved.</summary>
        private static InputSettings TemporaryDefaults()
        {
            InputSettings defaults = UnityEngine.ScriptableObject.CreateInstance<InputSettings>();
            defaults.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            return defaults;
        }

        private void Queue(TouchPoint at, InputTouchPhase phase) =>
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = _touchId, phase = phase, position = at.Value });

        /// <summary>A pointer plugged in or back while the finger lives is silenced too, and given back with the others.</summary>
        private void SilenceANewPointer(InputDevice device, InputDeviceChange change)
        {
            bool arrived = change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected;
            if (arrived && device is Pointer && device != _touchscreen && device.enabled)
            {
                InputSystem.DisableDevice(device);
                _silenced.Add(device);
            }
        }
    }
}
