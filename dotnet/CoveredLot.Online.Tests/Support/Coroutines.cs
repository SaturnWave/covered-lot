using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The coroutines of one run of a phone's game, stepped as Unity does it: each goes on at once until it has to wait for
    /// something, and then once that has come.
    /// </summary>
    internal sealed class Coroutines
    {
        /// <summary>Each coroutine that waits: the ones it is within, and on top what it waits for.</summary>
        private readonly List<Stack<object>> _waiting = new();

        public void Run(IEnumerator routine) => Step(new Stack<object>(new[] { routine }));

        /// <summary>Something has come that one of them may have waited for.</summary>
        public void GoOn()
        {
            foreach (Stack<object> routine in _waiting.ToList())
            {
                // Another one's step may have taken it further meanwhile.
                if (_waiting.Remove(routine))
                {
                    Step(routine);
                }
            }
        }

        private void Step(Stack<object> routine)
        {
            while (routine.TryPeek(out object? innermost))
            {
                switch (innermost)
                {
                    case YieldInstruction { IsOver: false }:
                        _waiting.Add(routine);
                        return;
                    case YieldInstruction:
                        _ = routine.Pop();
                        break;
                    case IEnumerator within when !within.MoveNext():
                        _ = routine.Pop();
                        break;
                    case IEnumerator within:
                        routine.Push(within.Current ?? throw new XunitException("A coroutine waits for a frame, which nobody draws here."));
                        break;
                    default:
                        throw new XunitException("A coroutine waits for a " + innermost.GetType().Name + ".");
                }
            }
        }
    }
}
