using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// Keeps up the copy of the player's progress that their phones share, while Google Play Games is connected (Q114,
    /// docs/play-games.md): it sends what they have come to on this phone, and takes in what they have come to on the others.
    /// <list type="bullet">
    /// <item><description>A phone that has just been linked asks first what is kept, and takes it in. Only then does it send
    /// anything.</description></item>
    /// <item><description>It calls when the player comes to the game, as the answer brings what the others sent: at every
    /// start, and when they come back with something changed or half an hour after the last call. What has changed goes out
    /// when they leave the game too, once they have bought something, and while they play for long, every half hour as they
    /// come home.</description></item>
    /// <item><description>What comes is taken in at home (<see cref="TakeIn"/>), where nothing the player is in the middle of
    /// changes under their hands. Until then the desk holds it.</description></item>
    /// <item><description>The phone's share in the gold lies in the save before it goes out, so that the server never knows more
    /// of the phone than the phone does. Where it does all the same, the phone has lost its last save: it goes on under a new
    /// name, and what it had added before stays the player's under the old one.</description></item>
    /// </list>
    /// </summary>
    public sealed class ProgressDesk
    {
        /// <summary>How long after a call, in seconds, it is a call's turn again: half an hour.</summary>
        private const long BetweenCalls = 30 * 60;

        private readonly ILinkBooks _books;
        private readonly IProgressServer _server;
        private readonly ProgressHere _here;
        private readonly Func<UtcInstant> _now;
        private readonly Func<PhoneId> _newPhone;

        private LinkBook _book;

        /// <summary>What the server last said is kept of the player, until the phone has taken it in at home; None when there is nothing to take in.</summary>
        private Option<ProgressCopy> _kept = Option.None<ProgressCopy>();

        /// <summary>The number of the call under way, whose answer alone is heard; None when none is.</summary>
        private Option<int> _underWay = Option.None<int>();

        private int _calls;

        /// <summary>When the last call went out; None in a game that has made none yet.</summary>
        private Option<UtcInstant> _lastCall = Option.None<UtcInstant>();

        /// <summary>The fingerprint of the phone's own copy as the server has it; None until it has answered in this game.</summary>
        private Option<string> _sent = Option.None<string>();

        /// <summary>Whether something is not to wait for its turn: a purchase, or the phone's first copy.</summary>
        private bool _isPressing;

        /// <param name="books">Where the book is kept.</param>
        /// <param name="server">The game's module on Unity Cloud.</param>
        /// <param name="here">The progress as it lies on the phone.</param>
        /// <param name="now">The phone's clock.</param>
        /// <param name="newPhone">A name for a phone, drawn at random.</param>
        public ProgressDesk(ILinkBooks books, IProgressServer server, ProgressHere here, Func<UtcInstant> now, Func<PhoneId> newPhone)
        {
            _books = books;
            _server = server;
            _here = here;
            _now = now;
            _newPhone = newPhone;
            _book = books.Read().TryGet(out LinkBook? kept) ? kept : LinkBook.Empty;
        }

        /// <summary>What to do when the server has answered: at home, what it said can be taken in (<see cref="TakeIn"/>). Nothing by default.</summary>
        public Action Answered { get; set; } = () => { };

        /// <summary>Whether the phone keeps up a copy of the player's progress.</summary>
        public bool IsLinked => _book.State != LinkState.NotLinked;

        /// <summary>The player's account online is linked with their Google Play Games from now on: the phone asks what is kept there.</summary>
        public void Linked(TestSave save)
        {
            ForgetTheCalls();
            Keep(LinkBook.LinkedAs(_book.Phone.TryGet(out PhoneId? known) ? known : _newPhone()));
            Call(save);
        }

        /// <summary>
        /// The servers hold nothing of the player any more, at their own wish (Q115), and the link went with the account. All
        /// that the phone has stays, what came from the others too.
        /// </summary>
        public void OnlineDataDeleted()
        {
            if (IsLinked)
            {
                ForgetTheCalls();
                Keep(_book.WithoutLink());
            }
        }

        /// <summary>The player comes to the game: the phone calls when something has changed, and when it is its turn in any case.</summary>
        public void ComesToTheFront(TestSave save)
        {
            if (IsLinked && (IsItsTurn || HasChanged(save)))
            {
                Call(save);
            }
        }

        /// <summary>The player leaves the game, which may be stopped from then on: what has changed is sent.</summary>
        public void GoesToTheBackground(TestSave save)
        {
            if (IsLinked && HasChanged(save))
            {
                Call(save);
            }
        }

        /// <summary>The player has paid for something, and has it: this is sent at once, or as soon as the call under way is back and they are home.</summary>
        public void Paid(TestSave save)
        {
            if (IsLinked)
            {
                _isPressing = true;
                Call(save);
            }
        }

        /// <summary>The player is at home: what has changed is sent when it is its turn, or when it is not to wait for one.</summary>
        public void ComesHome(TestSave save)
        {
            if (IsLinked && (_isPressing || IsItsTurn) && HasChanged(save))
            {
                Call(save);
            }
        }

        /// <summary>
        /// The player is at home: takes in what the server said is kept, with what the phone has as it is now. Returns the save to
        /// play on from; None when nothing came that the phone did not have.
        /// </summary>
        public Option<TestSave> TakeIn(TestSave save)
        {
            if (!_kept.TryGet(out ProgressCopy? kept) || !_here.Of(save).TryGet(out PhoneProgress? phone))
            {
                return Option.None<TestSave>();
            }

            _kept = Option.None<ProgressCopy>();
            if (phone.IsBehind(kept, Phone))
            {
                phone = phone.WithoutShareOf(Phone);
                Keep(LinkBook.LinkedAs(_newPhone()));
            }

            // A copy that has the phone's share already is not new to it, whatever became of the book since.
            ProgressCopy own = phone.CopyOf(Phone);
            bool isNew = _book.State == LinkState.NotMet && !kept.Phones.Of(Phone).HasValue;
            ProgressCopy joined = isNew ? phone.JoinedAnew(kept, Phone) : own.JoinedWith(kept);
            if (!joined.Phones.AreFewEnough)
            {
                return Option.None<TestSave>();
            }

            Option<TestSave> taken = joined.SaysTheSameAs(own) ? Option.None<TestSave>() : Option.Some(_here.TakeIn(save, joined, Phone));
            if (_book.State == LinkState.NotMet)
            {
                // Last of all: a game stopped before this takes the same copy in once more, which changes nothing.
                Meets();
            }

            NoteWhatTheServerHas(taken.Or(save), kept);
            return taken;
        }

        /// <summary>Whether the last call is long enough ago: so it is in a game that has made none yet, and once the clock was set back.</summary>
        private bool IsItsTurn
        {
            get
            {
                long now = _now().UnixSeconds;
                bool isRecent = _lastCall.TryGet(out UtcInstant last) && now >= last.UnixSeconds && now - last.UnixSeconds < BetweenCalls;
                return !isRecent;
            }
        }

        /// <summary>The name the phone goes by, which every phone that is linked has.</summary>
        private PhoneId Phone => _book.Phone.TryGet(out PhoneId? phone) ? phone : throw new InvalidOperationException("A phone that is linked has a name.");

        /// <summary>Whether the phone has other things to tell than the server has of it, as far as this game knows.</summary>
        private bool HasChanged(TestSave save) =>
            _here.Of(save).TryGet(out PhoneProgress? phone) && _sent != Option.Some(ProgressCopyJson.Fingerprint(phone.CopyOf(Phone)));

        /// <summary>Calls the server, unless a call is under way: a phone that has not met the copy yet asks for it, and any other sends its own.</summary>
        private void Call(TestSave save)
        {
            if (_underWay.HasValue || !_here.Of(save).TryGet(out PhoneProgress? phone))
            {
                return;
            }

            if (_book.State == LinkState.NotMet)
            {
                int asking = Begin();
                _server.GetProgress(answer => Hear(asking, answer, ToldWhatIsKept));
                return;
            }

            ProgressCopy copy = phone.CopyOf(Phone);
            if (!copy.Phones.AreFewEnough)
            {
                return;
            }

            if (copy.Phones.Of(Phone) != phone.Known.Phones.Of(Phone))
            {
                // The share first, so that whatever becomes of the call the server knows no more of the phone than it does itself.
                _here.Keep(save, copy.Phones);
            }

            _isPressing = false;
            int sending = Begin();
            _server.KeepProgress(copy, answer => Hear(sending, answer, given =>
            {
                _sent = Option.Some(ProgressCopyJson.Fingerprint(copy));
                _kept = given.Copy;
            }));
        }

        private int Begin()
        {
            _calls++;
            _underWay = Option.Some(_calls);
            _lastCall = Option.Some(_now());
            return _calls;
        }

        /// <summary>The answer to the call of this number. One to a call made over an earlier link says nothing of this one, and is not heard.</summary>
        private void Hear(int call, Option<ProgressAnswer> answer, Action<ProgressAnswer> isGiven)
        {
            if (_underWay != Option.Some(call))
            {
                return;
            }

            _underWay = Option.None<int>();
            if (answer.TryGet(out ProgressAnswer? given))
            {
                isGiven(given);
                Answered();
            }
        }

        /// <summary>What is kept of the player waits to be taken in. Where nothing is, there is nothing to meet: the phone's own copy is the first.</summary>
        private void ToldWhatIsKept(ProgressAnswer given)
        {
            _kept = given.Copy;
            if (!_kept.HasValue)
            {
                Meets();
            }
        }

        /// <summary>The phone has its part in the copy, and has yet to tell the server of it.</summary>
        private void Meets()
        {
            Keep(_book.WithMet());
            _isPressing = true;
        }

        /// <summary>
        /// Once a copy is taken in, the phone tells of all that is in it, and its own copy reads otherwise than the one it sent.
        /// Where the server has all it tells of, there is nothing to send.
        /// </summary>
        private void NoteWhatTheServerHas(TestSave save, ProgressCopy kept)
        {
            if (!_here.Of(save).TryGet(out PhoneProgress? phone))
            {
                return;
            }

            ProgressCopy own = phone.CopyOf(Phone);
            if (own.JoinedWith(kept).SaysTheSameAs(kept))
            {
                _sent = Option.Some(ProgressCopyJson.Fingerprint(own));
            }
        }

        /// <summary>What was said over an earlier link, or is still to be, is of no use any more.</summary>
        private void ForgetTheCalls()
        {
            _kept = Option.None<ProgressCopy>();
            _underWay = Option.None<int>();
            _sent = Option.None<string>();
            _isPressing = false;
        }

        private void Keep(LinkBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
