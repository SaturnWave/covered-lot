using System;
using System.Collections.Generic;
using CoveredLot.Core.Accounts;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>What the phone keeps of the player's account online, in memory as its texts, so that every read goes through the text as on the phone.</summary>
    internal sealed class MemoryAccountBooks : IAccountBooks
    {
        /// <summary>Every text written, in order; the last one is kept.</summary>
        public List<string> Written { get; } = new();

        public Option<AccountBook> Read() => Written.Count == 0
            ? Option.None<AccountBook>()
            : Option.Some(Assert.IsType<FileLoadResult<AccountBook>.Loaded>(AccountBookJson.Read(Written[^1])).Value);

        public void Write(AccountBook book) => Written.Add(AccountBookJson.Write(book));
    }

    /// <summary>
    /// The game's servers for the player's account, as the test wants them: it writes down what it is asked, answers that what it
    /// is to delete is gone, or that it had no answer, and can hold its answers back to let them come later.
    /// </summary>
    internal sealed class ScriptedAccountServer : IAccountServer
    {
        public const string SignedIn = "sign in";
        public const string Data = "delete the data";
        public const string Account = "delete the account";

        private readonly Queue<Action> _held = new();

        /// <param name="told">Where it writes down what it is asked, which others may share, so that the test reads all in the order told.</param>
        public ScriptedAccountServer(List<string> told) => Told = told;

        public List<string> Told { get; }

        /// <summary>What has no answer while it is in here: <see cref="Data"/>, <see cref="Account"/> or both.</summary>
        public HashSet<string> Unanswered { get; } = new(StringComparer.Ordinal);

        /// <summary>Whether the answers wait for <see cref="LetOneAnswerCome"/>.</summary>
        public bool HoldsAnswers { get; set; }

        /// <summary>What becomes of a sign-in to the account that the phone has. Nothing by default.</summary>
        public Action SigningIn { get; set; } = () => { };

        /// <summary>The answer that has waited longest comes.</summary>
        public void LetOneAnswerCome() => _held.Dequeue()();

        public void SignIn()
        {
            Told.Add(SignedIn);
            SigningIn();
        }

        public void DeleteData(Action<bool> answered) => Answer(Data, answered);

        public void DeleteAccount(Action<bool> answered) => Answer(Account, answered);

        private void Answer(string asked, Action<bool> answered)
        {
            Told.Add(asked);
            bool isGone = !Unanswered.Contains(asked);
            if (HoldsAnswers)
            {
                _held.Enqueue(() => answered(isGone));
            }
            else
            {
                answered(isGone);
            }
        }
    }
}
