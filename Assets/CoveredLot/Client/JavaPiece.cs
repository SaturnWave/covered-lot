using System;
using System.Linq;
using System.Threading;
using CoveredLot.Core;
using PuzzleCore.Json;
using UnityEngine;
using UnityEngine.Android;

namespace CoveredLot.Client
{
    /// <summary>
    /// A piece of the game's own Java that speaks with a library of Google's, and what it says. The game makes it once and has it
    /// for as long as it runs, so nothing lets go of it. It says each answer as a line of JSON on Android's main thread, to a
    /// listener whose type, an interface named Listener, its class declares; the game hears it on its own thread, in its next
    /// frame.
    /// </summary>
    /// <typeparam name="TAnswer">What it says, as the game reads it.</typeparam>
    internal sealed class JavaPiece<TAnswer>
        where TAnswer : class
    {
        private readonly string _javaClass;
        private readonly Func<string, FileLoadResult<TAnswer>> _read;
        private readonly Action<TAnswer> _heard;
        private readonly AndroidJavaObject _piece;

        /// <summary>Makes the piece, from the game's thread.</summary>
        /// <param name="javaClass">Its class.</param>
        /// <param name="read">Reads an answer from the line it is said as.</param>
        /// <param name="heard">Takes each answer, on the game's thread.</param>
        /// <param name="arguments">What its constructor takes between the game's activity, which comes first, and the listener, which comes last.</param>
        public JavaPiece(string javaClass, Func<string, FileLoadResult<TAnswer>> read, Action<TAnswer> heard, params object[] arguments)
        {
            SynchronizationContext game = SynchronizationContext.Current
                ?? throw new InvalidOperationException("The game's thread makes the pieces of Java that speak with Google's libraries.");
            _javaClass = javaClass;
            _read = read;
            _heard = heard;
            var listener = new JavaListener(javaClass + "$Listener", line => game.Post(_ => Hear(line), null));
            _piece = new AndroidJavaObject(javaClass, arguments.Prepend(AndroidApplication.currentActivity).Append(listener).ToArray());
        }

        public void Call(string method, params object[] arguments) => _piece.Call(method, arguments);

        private void Hear(string line)
        {
            FileLoadResult<TAnswer> answer = _read(line);
            switch (answer)
            {
                case FileLoadResult<TAnswer>.Loaded loaded:
                    _heard(loaded.Value);
                    break;
                case FileLoadResult<TAnswer>.Invalid invalid:
                    Debug.LogError(_javaClass + " wrote what the game does not read, at " + string.Join(", ", invalid.Problems.Select(problem => problem.Path)) + ".");
                    break;
                default:
                    throw new UnknownEngineCaseException(answer);
            }
        }
    }
}
