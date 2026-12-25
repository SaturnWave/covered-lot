using System;
using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// The player's account online as the phone knows it (Q114): the first step of the player's that needs the game's servers
    /// makes it, with no sign-in of theirs, and the phone keeps its code. The player can have it deleted with all that the
    /// servers hold of them (Q115): in the game (<see cref="Delete"/>), or outside it by its code, which the phone finds out as
    /// they come to the game (<see cref="ComesToTheFront"/>, <see cref="FoundNone"/>). No other is made in its place before what
    /// the phone keeps of it has begun anew.
    /// </summary>
    public sealed class AccountDesk
    {
        private readonly IAccountBooks _books;
        private readonly IAccountServer _server;
        private readonly CallGate _gate;

        /// <summary>Whether the account was found to be no more, while what the phone keeps of it has yet to begin anew.</summary>
        private bool _isGone;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="server">The game's servers.</param>
        /// <param name="gate">The gate by which every other call to them goes out.</param>
        public AccountDesk(IAccountBooks books, IAccountServer server, CallGate gate)
        {
            _books = books;
            _server = server;
            _gate = gate;
            Code = books.Read().TryGet(out AccountBook? kept) ? kept.Code : Option.None<PlayerCode>();
        }

        /// <summary>The account's code; None while the phone has no account, when the servers hold nothing of the player.</summary>
        public Option<PlayerCode> Code { get; private set; }

        /// <summary>Whether a deletion is on its way.</summary>
        public bool IsDeleting { get; private set; }

        /// <summary>
        /// What else goes with the player's online data, before anything of it does: how they play, if they share that. The
        /// statistics hold it under another id, and delete it by a call of their own (Q112, Q115). Nothing by default.
        /// </summary>
        public Action SharingEnds { get; set; } = () => { };

        /// <summary>
        /// What to do once the servers hold nothing of the player any more: what the phone keeps of it begins anew. Nothing by
        /// default.
        /// </summary>
        public Action DataDeleted { get; set; } = () => { };

        /// <summary>
        /// Whether what the phone keeps of an account that was deleted outside the game can begin anew now: not while a page
        /// shows it or a lot is played over it. By default it always can.
        /// </summary>
        public Func<bool> CanBeginAnew { get; set; } = () => true;

        /// <summary>The player is signed in to the account of this code, which the phone keeps from now on.</summary>
        public void SignedIn(PlayerCode code)
        {
            _isGone = false;
            if (Code != Option.Some(code))
            {
                Keep(Option.Some(code));
            }
        }

        /// <summary>
        /// Deletes all that the servers hold of the player, and says whether it is gone. It begins once every call on its way
        /// has come back, and none goes out until it is over. The account goes last: a deletion that had no answer on the way
        /// finds by it what is left when the player asks again. While one is on its way it changes nothing.
        /// </summary>
        public void Delete(Action<bool> answered)
        {
            if (IsDeleting)
            {
                return;
            }

            IsDeleting = true;
            SharingEnds();
            _gate.Alone(isOver => DeleteAll(isAllGone =>
            {
                IsDeleting = false;
                isOver();
                answered(isAllGone);
            }));
        }

        /// <summary>
        /// Makes the calls that no step of the player's asked for, as those at the game's start. They make no account: whoever had
        /// theirs deleted outside the game has none until they go to a page that needs the servers.
        /// </summary>
        public void CallUnasked(Action calls) => _gate.Unasked(calls);

        /// <summary>
        /// The player comes to the game. With an account on the phone they are signed in to it, though nothing else may have to go
        /// out: so the phone finds out when it was deleted outside the game. With none nothing goes out.
        /// </summary>
        public void ComesToTheFront()
        {
            if (Code.HasValue)
            {
                CallUnasked(_server.SignIn);
            }
        }

        /// <summary>
        /// A call found no account of the player's on the servers. When the phone has the code of one, it was deleted outside the
        /// game, and what the phone keeps of it begins anew as soon as that can be (<see cref="BeginAnewIfItIsGone"/>).
        /// </summary>
        public void FoundNone()
        {
            if (!IsDeleting && Code.HasValue)
            {
                _isGone = true;
                BeginAnewIfItIsGone();
            }
        }

        /// <summary>
        /// When the account was found to be no more: once every call on its way has come back, what the phone keeps of it begins
        /// anew and the code goes, as after a deletion in the game. While that can't be (<see cref="CanBeginAnew"/>) all stays
        /// until this is asked again. An account that the phone was signed in to meanwhile stays, with what it brought.
        /// </summary>
        public void BeginAnewIfItIsGone()
        {
            if (!_isGone)
            {
                return;
            }

            _gate.Alone(isOver =>
            {
                if (_isGone && CanBeginAnew())
                {
                    _isGone = false;
                    SharingEnds();
                    DataDeleted();
                    Keep(Option.None<PlayerCode>());
                }

                isOver();
            });
        }

        private void DeleteAll(Action<bool> answered) => _server.DeleteData(dataIsGone =>
        {
            if (!dataIsGone)
            {
                answered(false);
                return;
            }

            DataDeleted();
            _server.DeleteAccount(accountIsGone =>
            {
                if (accountIsGone)
                {
                    _isGone = false;
                    Keep(Option.None<PlayerCode>());
                }

                answered(accountIsGone);
            });
        });

        private void Keep(Option<PlayerCode> code)
        {
            Code = code;
            _books.Write(new AccountBook(code));
        }
    }
}
