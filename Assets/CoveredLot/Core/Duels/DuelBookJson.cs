using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// The player's duels as the phone keeps them (<see cref="DuelBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-duels", "formatVersion": 1, "pageSeen": true, "rating": 1586, "provisional": false,
    ///   "waiting": [ { "duel": "…", "kind": "rated", "mine": { … }, "since": "2026-12-22T14:20:07Z" } ],
    ///   "results": [ { "duel": "…", "kind": "rated", "outcome": "won", "mine": { … }, "theirs": { … }, "heard": "thanks", … } ],
    ///   "newLines": ["…"], "linesOff": true,
    ///   "try": { "state": "open", "attempt": { … }, "record": "…", "pencil": [0, 6, 0] }
    /// }
    /// </code>
    /// The rating, the waiting results, the past ones and the try's attempt are spelt as the server's answers spell them
    /// (<see cref="DuelAnswerJson"/>); a past result is "new" until the player has been shown it, and "newLines" names the duels
    /// in which they have not been shown the opponent's line. A try is open, with its record so far and the pencil marks of each
    /// vehicle, or ended, with its record and its result. A player the server has given no rating yet has neither "rating" nor
    /// "provisional", one with no try no "try", one with no such line no "newLines", and only one who has switched the lines off
    /// "linesOff". Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class DuelBookJson
    {
        public const string Format = "covered-lot-duels";
        public const int FormatVersion = 1;

        private const string PageSeenMember = "pageSeen";
        private const string NewLinesMember = "newLines";
        private const string LinesOffMember = "linesOff";
        private const string TryMember = "try";

        private const string OpenState = "open";
        private const string EndedState = "ended";

        public static string Write(DuelBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(PageSeenMember, BooleanOf(book.PageSeen)));
            members.Add(new JsonMember(DuelAnswerJson.WaitingMember, BookJson.ArrayOf(book.Waiting, JsonOf)));
            members.Add(new JsonMember(DuelAnswerJson.ResultsMember, BookJson.ArrayOf(book.Results, JsonOf)));
            if (book.Rating.TryGet(out ShownRating rating))
            {
                members.Add(new JsonMember(DuelAnswerJson.RatingMember, new JsonInteger(rating.Points)));
                members.Add(new JsonMember(DuelAnswerJson.ProvisionalMember, BooleanOf(rating.IsProvisional)));
            }

            if (!book.NewLines.IsEmpty)
            {
                members.Add(new JsonMember(NewLinesMember, BookJson.ArrayOf(book.NewLines, duel => new JsonString(duel.Hex))));
            }

            if (book.Lines == LinesSwitch.Off)
            {
                members.Add(new JsonMember(LinesOffMember, JsonBoolean.True));
            }

            if (book.Try.TryGet(out DuelTry? own))
            {
                members.Add(new JsonMember(TryMember, JsonOf(own)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<DuelBook> Read(string text) => BookJson.Read<DuelBook>(text, Format, FormatVersion, BookOf);

        private static JsonBoolean BooleanOf(bool value) => value ? JsonBoolean.True : JsonBoolean.False;

        private static JsonObject JsonOf(DuelWaiting waiting)
        {
            var members = new List<JsonMember>
            {
                new(DuelAnswerJson.DuelMember, new JsonString(waiting.Duel.Hex)),
                new(DuelAnswerJson.KindMember, new JsonString(DuelAnswerJson.NameOf(waiting.Kind))),
                new(DuelAnswerJson.MineMember, JsonOf(waiting.Mine)),
                new(DuelAnswerJson.SinceMember, new JsonString(waiting.Since)),
            };
            if (waiting.Code.TryGet(out FriendCode? code))
            {
                members.Add(new JsonMember(DuelAnswerJson.CodeMember, new JsonString(code.Text)));
            }

            return new JsonObject(members);
        }

        private static JsonObject JsonOf(DuelResult result)
        {
            var members = new List<JsonMember>
            {
                new(DuelAnswerJson.DuelMember, new JsonString(result.Duel.Hex)),
                new(DuelAnswerJson.KindMember, new JsonString(DuelAnswerJson.NameOf(result.Kind))),
                new(DuelAnswerJson.MineMember, JsonOf(result.Mine)),
                new(DuelAnswerJson.AtMember, new JsonString(result.At)),
            };
            if (result.IsNew)
            {
                members.Add(new JsonMember(DuelAnswerJson.NewMember, JsonBoolean.True));
            }

            switch (result)
            {
                case DuelResult.Played played:
                    AddPlayed(members, played);
                    break;
                case DuelResult.Voided:
                    members.Add(new JsonMember(DuelAnswerJson.OutcomeMember, new JsonString(DuelAnswerJson.VoidOutcome)));
                    break;
                case DuelResult.Withdrawn:
                    members.Add(new JsonMember(DuelAnswerJson.OutcomeMember, new JsonString(DuelAnswerJson.WithdrawnOutcome)));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result), "The book has no outcome for this kind of result.");
            }

            return new JsonObject(members);
        }

        private static void AddPlayed(List<JsonMember> members, DuelResult.Played played)
        {
            members.Add(new JsonMember(DuelAnswerJson.OutcomeMember, new JsonString(DuelAnswerJson.NameOf(played.Outcome))));
            members.Add(new JsonMember(DuelAnswerJson.TheirsMember, JsonOf(played.Theirs)));
            if (played.Opponent.TryGet(out PlayerBadge opponent))
            {
                members.Add(new JsonMember(DuelAnswerJson.OpponentMember, BookJson.NameOf(opponent.Name)));
                if (opponent.Sign.TryGet(out PlayerSign sign))
                {
                    members.Add(new JsonMember(DuelAnswerJson.OpponentSignMember, new JsonString(LeagueAnswerJson.NameOf(sign))));
                }
            }

            if (played.Rating.TryGet(out DuelRatingChange change))
            {
                members.Add(new JsonMember(DuelAnswerJson.RatingMember, new JsonObject(new[]
                {
                    new JsonMember(DuelAnswerJson.BeforeMember, new JsonInteger(change.Before)),
                    new JsonMember(DuelAnswerJson.AfterMember, new JsonInteger(change.After)),
                })));
            }

            if (played.Talk.Said.TryGet(out DuelLine said))
            {
                members.Add(new JsonMember(DuelAnswerJson.SaidMember, new JsonString(DuelAnswerJson.NameOf(said))));
            }

            if (played.Talk.Heard.TryGet(out DuelLine heard))
            {
                members.Add(new JsonMember(DuelAnswerJson.HeardMember, new JsonString(DuelAnswerJson.NameOf(heard))));
            }

            if (played.Talk.IsBlocked)
            {
                members.Add(new JsonMember(DuelAnswerJson.BlockedMember, JsonBoolean.True));
            }
        }

        private static JsonObject JsonOf(DuelPlay play)
        {
            var members = new List<JsonMember>();
            if (play is DuelPlay.Counted { Result: var result })
            {
                KeptAttemptJson.AddResult(members, result);
                members.Add(new JsonMember(DuelAnswerJson.ParMember, new JsonInteger(result.Par.Bays.Value)));
            }
            else
            {
                members.Add(new JsonMember(DuelAnswerJson.EndMember, new JsonString(DuelAnswerJson.UnsentEnd)));
            }

            return new JsonObject(members);
        }

        private static JsonObject JsonOf(DuelAttempt attempt) => new(new[]
        {
            new JsonMember(DuelAnswerJson.DuelMember, new JsonString(attempt.Board.Duel.Hex)),
            new JsonMember(DuelAnswerJson.KindMember, new JsonString(DuelAnswerJson.NameOf(attempt.Kind))),
            new JsonMember(DuelAnswerJson.SeatMember, new JsonString(DuelAnswerJson.NameOf(attempt.Seat))),
            new JsonMember(DuelAnswerJson.TextMember, new JsonString(attempt.Board.Text)),
            new JsonMember(DuelAnswerJson.ParMember, new JsonInteger(attempt.Board.Par.Bays.Value)),
            new JsonMember(DuelAnswerJson.DueMember, new JsonString(attempt.Due)),
        });

        private static JsonObject JsonOf(DuelTry own)
        {
            var members = new List<JsonMember> { new(DuelAnswerJson.AttemptMember, JsonOf(own.Lot.Attempt)) };
            switch (own)
            {
                case DuelTry.Open open:
                    members.Add(new JsonMember(DuelAnswerJson.StateMember, new JsonString(OpenState)));
                    members.Add(KeptAttemptJson.RecordOf(own.Lot.RecordOf(open.SoFar.Actions)));
                    members.Add(KeptAttemptJson.PencilOf(open.SoFar.Marks));
                    break;
                case DuelTry.Ended ended:
                    members.Add(new JsonMember(DuelAnswerJson.StateMember, new JsonString(EndedState)));
                    members.Add(KeptAttemptJson.RecordOf(ended.Record));
                    KeptAttemptJson.AddResult(members, ended.Result);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(own), "The book has no state for this kind of try.");
            }

            return new JsonObject(members);
        }

        private static DuelBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            bool? pageSeen = AnswerFields.BooleanIn(root, PageSeenMember);
            Option<ShownRating> rating = RatingIn(root);
            List<DuelWaiting>? waiting = AnswerFields.ObjectsOf(root, DuelAnswerJson.WaitingMember, problems, DuelAnswerJson.WaitingOf);
            List<DuelResult>? results = AnswerFields.ObjectsOf(root, DuelAnswerJson.ResultsMember, problems, DuelAnswerJson.ResultOf);
            List<DuelId>? newLines = results == null ? null : NewLinesIn(root, results);
            bool? linesOff = AnswerFields.MarkIn(root, LinesOffMember, "is there without being true");
            DuelTry? own = TryIn(root, problems);

            return pageSeen != null && waiting != null && results != null && newLines != null && linesOff != null
                ? new DuelBook(
                    pageSeen.Value,
                    linesOff.Value ? LinesSwitch.Off : LinesSwitch.On,
                    rating,
                    ReadOnlyArray.CopyOf(waiting),
                    ReadOnlyArray.CopyOf(results),
                    ReadOnlyArray.CopyOf(newLines),
                    own == null ? Option.None<DuelTry>() : Option.Some(own))
                : null;
        }

        /// <summary>The duels whose opponent's line is new, none when the book has no member for them; null after reporting the first that is no result with such a line.</summary>
        private static List<DuelId>? NewLinesIn(JsonFields root, List<DuelResult> results)
        {
            var newLines = new List<DuelId>();
            if (root.Optional(NewLinesMember) == null)
            {
                return newLines;
            }

            if (!(root.RequiredArray(NewLinesMember) is JsonArray named))
            {
                return null;
            }

            foreach (JsonValue name in named.Items)
            {
                DuelResult? heard = results.FirstOrDefault(result =>
                    name is JsonString hex && result.Duel.Hex == hex.Value && result is DuelResult.Played { Talk: { Heard: { HasValue: true } } });
                if (heard == null || newLines.Contains(heard.Duel))
                {
                    root.Report(NewLinesMember, "names a duel twice, or one with no line of the opponent's");
                    return null;
                }

                newLines.Add(heard.Duel);
            }

            return newLines;
        }

        /// <summary>The rating the book holds; None when it holds neither of its two members, and after reporting why they do not read.</summary>
        private static Option<ShownRating> RatingIn(JsonFields root)
        {
            if (root.Optional(DuelAnswerJson.RatingMember) == null && root.Optional(DuelAnswerJson.ProvisionalMember) == null)
            {
                return Option.None<ShownRating>();
            }

            long? points = root.RequiredInteger(DuelAnswerJson.RatingMember, 0, int.MaxValue);
            bool? isProvisional = AnswerFields.BooleanIn(root, DuelAnswerJson.ProvisionalMember);
            return points != null && isProvisional != null
                ? Option.Some(new ShownRating((int)points.Value, isProvisional.Value))
                : Option.None<ShownRating>();
        }

        /// <summary>The player's own try; null when the book has none, and after reporting why it does not read.</summary>
        private static DuelTry? TryIn(JsonFields root, List<FileProblem> problems)
        {
            JsonValue? value = root.Optional(TryMember);
            if (value == null || !(JsonFields.Of(value, root.PathOf(TryMember), problems) is JsonFields fields))
            {
                return null;
            }

            string? state = fields.RequiredString(DuelAnswerJson.StateMember);
            DuelAttempt? attempt = fields.RequiredObject(DuelAnswerJson.AttemptMember) is JsonFields served ? DuelAnswerJson.AttemptOf(served) : null;
            if (state == null || attempt == null)
            {
                return null;
            }

            if (!DuelLot.Of(attempt).TryGet(out DuelLot? lot))
            {
                fields.Report(DuelAnswerJson.AttemptMember, "is not of a level the engine loads");
                return null;
            }

            DuelTry? own = TryOf(state, fields, lot);
            fields.RejectUnknownFields();
            return own;
        }

        private static DuelTry? TryOf(string state, JsonFields fields, DuelLot lot)
        {
            DuelBoard board = lot.Attempt.Board;
            switch (state)
            {
                case OpenState:
                    KeptAttempt? soFar = KeptAttemptJson.SoFarIn(fields, PlayMode.Competitive, board.Level, lot.Entry.Level);
                    return soFar == null ? null : new DuelTry.Open(lot, soFar);
                case EndedState:
                    ActionRecord<Exit>? record = KeptAttemptJson.RecordIn(fields, PlayMode.Competitive, board.Level);
                    DailyResult? result = DailyAnswerJson.ResultOf(fields, board.Par);
                    return record == null || result == null ? null : new DuelTry.Ended(lot, record, result);
                default:
                    fields.Report(DuelAnswerJson.StateMember, "is neither " + OpenState + " nor " + EndedState);
                    return null;
            }
        }
    }
}
