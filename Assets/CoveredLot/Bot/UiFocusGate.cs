using System;
using System.Reflection;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// What lets the bot's touches past UI Toolkit's focus check in the editor. UI Toolkit's default event system drops
    /// every input event while the application has no focus on a desktop, and a batch-mode editor never has it; the Input
    /// System takes the touches whatever has the focus (the finger's settings), so without the gate they would reach no
    /// screen. The event system lets input through while it hears that an editor remote (Unity Remote) is connected, which
    /// it asks through a hook of its own, DefaultEventSystem.IsEditorRemoteConnected, internal to UnityEngine.UIElementsModule:
    /// while the gate is open, the hook says one is, and the touches take the rest of the game's own path. Dispose puts the
    /// editor's own hook back, which the bot's tests check after each run. A Unity without the hook throws when the gate
    /// opens, so no run plays a game that takes no press. A phone's game has the focus while it plays, so in a build the
    /// gate does nothing.
    /// </summary>
    internal sealed class UiFocusGate : IDisposable
    {
        private const string EventSystemType = "UnityEngine.UIElements.DefaultEventSystem";
        private const string HookName = "IsEditorRemoteConnected";

        /// <summary>The event system's hook, opened; None in a build.</summary>
        private readonly Option<OpenedHook> _opened;

        private UiFocusGate(Option<OpenedHook> opened) => _opened = opened;

        public static UiFocusGate Open()
        {
#if UNITY_EDITOR
            FieldInfo hook = Hook();
            var opened = new OpenedHook(hook, hook.GetValue(null));
            hook.SetValue(null, (Func<bool>)(() => true));
            return new UiFocusGate(Option.Some(opened));
#else
            return new UiFocusGate(Option.None<OpenedHook>());
#endif
        }

#if UNITY_EDITOR
        /// <summary>The value the event system's hook holds now: the editor's own while no gate is open.</summary>
        public static object? HookValue() => Hook().GetValue(null);

        /// <summary>The event system's hook; a Unity without it throws.</summary>
        private static FieldInfo Hook()
        {
            Type? eventSystem = typeof(VisualElement).Assembly.GetType(EventSystemType);
            FieldInfo? hook = eventSystem?.GetField(HookName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (hook is null || hook.FieldType != typeof(Func<bool>))
            {
                throw new InvalidOperationException(
                    "This Unity's UI Toolkit has no hook " + EventSystemType + "." + HookName + ", which the bot opens in the editor so that its touches reach the screens; see " + nameof(UiFocusGate) + ".");
            }

            return hook;
        }
#endif

        public void Dispose()
        {
            if (_opened.TryGet(out OpenedHook? opened))
            {
                opened.Hook.SetValue(null, opened.Before);
            }
        }

        /// <summary>The event system's hook, with the editor's own value of it, which Dispose puts back.</summary>
        private sealed class OpenedHook
        {
            public OpenedHook(FieldInfo hook, object? before)
            {
                Hook = hook;
                Before = before;
            }

            public FieldInfo Hook { get; }

            public object? Before { get; }
        }
    }
}
