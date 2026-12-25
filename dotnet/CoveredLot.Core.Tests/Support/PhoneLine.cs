using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The phone's line to the game's module, which the stand-ins of its servers talk over (<see cref="ModuleDailyServer"/>,
    /// <see cref="ModuleLeagueServer"/>): the test takes the connection away, loses the answers, or holds them back to let
    /// them come later, and reads every call made, in order.
    /// </summary>
    internal sealed class PhoneLine
    {
        private readonly Queue<Action> _held = new();

        /// <summary>Whether the phone gets no answer, and the server no call, as without a connection.</summary>
        public bool IsOffline { get; set; }

        /// <summary>Whether the server takes the calls but its answers are lost on the way.</summary>
        public bool LosesAnswers { get; set; }

        /// <summary>Whether the answers wait for <see cref="LetOneAnswerCome"/>.</summary>
        public bool HoldsAnswers { get; set; }

        /// <summary>The functions called, in order, whether or not an answer came.</summary>
        public List<string> Calls { get; } = new();

        /// <summary>What the test does as a call goes out, told the function it calls. Nothing by default.</summary>
        public Action<string> CallGoesOut { get; set; } = _ => { };

        /// <summary>The gate the calls go out by, as the phone's do; None when nobody shuts one.</summary>
        public Option<CallGate> Gate { get; set; } = Option.None<CallGate>();

        /// <summary>The answer that has waited longest comes.</summary>
        public void LetOneAnswerCome() => _held.Dequeue()();

        /// <summary>Calls the function, whose answer comes, or not, as the line stands now. While the gate is shut nothing is called.</summary>
        public void Ask<T>(string function, Func<T> call, Action<Option<T>> answered)
        {
            if (!Gate.TryGet(out CallGate? gate))
            {
                CallOut(function, call, answered);
            }
            else if (gate.LetsOut())
            {
                CallOut(function, call, answer =>
                {
                    answered(answer);
                    gate.CameBack();
                });
            }
            else
            {
                answered(Option.None<T>());
            }
        }

        private void CallOut<T>(string function, Func<T> call, Action<Option<T>> answered)
        {
            Calls.Add(function);
            CallGoesOut(function);
            Option<T> answer = IsOffline ? Option.None<T>() : Option.Some(call());
            if (LosesAnswers)
            {
                answer = Option.None<T>();
            }

            if (HoldsAnswers)
            {
                _held.Enqueue(() => answered(answer));
            }
            else
            {
                answered(answer);
            }
        }

        /// <summary>The module's answer in Cloud Code's reply, as the phone receives it.</summary>
        public static string Reply(object answer) => "{\"output\":" + JsonConvert.SerializeObject(answer) + "}";

        /// <summary>The answer the phone's reader read.</summary>
        public static T Read<T>(FileLoadResult<T> read)
            where T : class =>
            read is FileLoadResult<T>.Loaded loaded ? loaded.Value : throw new XunitException("The module's answer does not read as the phone's.");
    }
}
