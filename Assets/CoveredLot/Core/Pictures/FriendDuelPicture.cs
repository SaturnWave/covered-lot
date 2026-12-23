using System;
using System.Collections.Generic;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The page a friend duel starts from (Q196), as the design the user picked draws it (docs/design-q198/pick/friend.html):
    /// the wells of the code to come, still under a tarp, what the player does first and what they get for it.
    /// </summary>
    public sealed class FriendDuelPicture
    {
        private FriendDuelPicture(DuelNotice notice)
        {
            IsAsking = notice == DuelNotice.Asking;
            Slip = SlipPicture.Of(notice, DuelKind.Friend);
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.FriendDuelHeading;

        /// <summary>The wells of the code to come, an empty string for each.</summary>
        public ReadOnlyArray<string> Letters { get; } = CodeWells.Of(string.Empty);

        /// <summary>The words painted on the tarp over the code's wells, a line each: "YOU", "PLAY", "FIRST".</summary>
        public ReadOnlyArray<string> Tarp { get; } = ReadOnlyArray.Of(Copy.YouPlayFirstTop, Copy.YouPlayFirstMiddle, Copy.YouPlayFirstBottom);

        /// <summary>"Then you get a code for one friend."</summary>
        public string ThenACode { get; } = Copy.ThenACode;

        /// <summary>"They play the same lot."</summary>
        public string SameLot { get; } = Copy.TheyPlayTheSame;

        /// <summary>The rule, a sentence on each line: "One try each.", "Fewest bays wins."</summary>
        public ReadOnlyArray<string> Rule { get; } = ReadOnlyArray.Of(Copy.OneTryEach, Copy.FewestBaysWins);

        /// <summary>"Friend duels do not change your rating."</summary>
        public string RatingStays { get; } = Copy.FriendDuelsKeepRating;

        /// <summary>"PLAY"</summary>
        public string Plate { get; } = Copy.DailyPlay;

        /// <summary>Whether the server is being asked for the duel: the plate stays down and takes no press until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        public static FriendDuelPicture Of(AppScreen.FriendDuel screen) => new(screen.Notice);
    }

    /// <summary>The page with the code of a friend duel that waits for the friend: the code, what it is good for, and the player's own try.</summary>
    public sealed class CodeToSendPicture
    {
        private CodeToSendPicture(DuelWaiting result, FriendCode code)
        {
            Letters = CodeWells.Of(code.Text);
            Try = TryPicture.Of(result.Mine);
            ToCopy = Copy.CodeInGroups(code);
            ToShare = Copy.Invitation(code);
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.FriendDuelHeading;

        /// <summary>"SEND THEM THIS CODE"</summary>
        public string Heading { get; } = Copy.SendThisCode;

        /// <summary>The code's characters, one for each well.</summary>
        public ReadOnlyArray<string> Letters { get; }

        /// <summary>"For one friend, for 7 days."</summary>
        public string GoodFor { get; } = Copy.CodeForOneFriend;

        /// <summary>"They open DUELS and tap ENTER A CODE."</summary>
        public string WhatTheyDo { get; } = Copy.TheyTapEnterACode;

        /// <summary>"YOUR TRY IS IN", over it.</summary>
        public string TryHeading { get; } = Copy.YourTryIsInStart + " " + Copy.YourTryIsInEnd;

        public TryPicture Try { get; }

        /// <summary>"Your friend sees it after their own try."</summary>
        public string FriendSeesIt { get; } = Copy.FriendSeesItAfter;

        /// <summary>"Friend duels do not change your rating."</summary>
        public string RatingStays { get; } = Copy.FriendDuelsKeepRating;

        /// <summary>"SHARE", which hands the invitation to the phone's own sheet.</summary>
        public string SharePlate { get; } = Copy.ShareCode;

        /// <summary>"COPY", and "COPIED" once the code is.</summary>
        public string CopyPlate { get; } = Copy.CopyCode;

        public string CopiedPlate { get; } = Copy.CodeCopied;

        /// <summary>What COPY copies: "7KQ4 MXT9".</summary>
        public string ToCopy { get; }

        /// <summary>What SHARE sends: the code, and what to do with it.</summary>
        public string ToShare { get; }

        public static CodeToSendPicture Of(AppScreen.CodeToSend screen) => new(screen.Result, screen.Code);
    }

    /// <summary>A key of the page where a friend's code is typed: one of the characters a code can hold.</summary>
    public sealed class CodeKeyPicture
    {
        internal CodeKeyPicture(char letter)
        {
            Letter = letter;
            Text = letter.ToString();
        }

        /// <summary>What a press types.</summary>
        public char Letter { get; }

        public string Text { get; }
    }

    /// <summary>
    /// The page where a friend's code is typed: its eight wells, the game's own keys with the characters a code can hold, and
    /// the plate that plays its duel, which takes no press before the code is whole, nor while it stands refused.
    /// </summary>
    public sealed class TypingCodePicture
    {
        private TypingCodePicture(CodeSoFar code, Option<DuelJoinRefusal> refusal, DuelNotice notice)
        {
            bool isRefused = refusal.TryGet(out DuelJoinRefusal why);
            Sentence = isRefused ? WhyOf(why) : Copy.TypeTheCode;
            Stamp = isRefused ? Option.Some(StampOf(why)) : Option.None<string>();
            Letters = CodeWells.Of(code.Letters);
            Next = code.Whole.HasValue ? Option.None<int>() : Option.Some(code.Letters.Length);
            CanPlay = code.Whole.HasValue && !isRefused;
            IsAsking = notice == DuelNotice.Asking;
            Slip = SlipPicture.Of(notice, DuelKind.Friend);
        }

        /// <summary>The page's title, beside its way back.</summary>
        public string Title { get; } = Copy.EnterCodeHeading;

        /// <summary>What to type, or why the code typed opens no duel.</summary>
        public string Sentence { get; }

        /// <summary>The stamp across the wells of a code that opens no duel, "ALREADY USED"; None while the code has not been refused.</summary>
        public Option<string> Stamp { get; }

        /// <summary>The characters typed, one for each well, and an empty string for each well after them.</summary>
        public ReadOnlyArray<string> Letters { get; }

        /// <summary>The well the next character goes into, from 0; None once the code is whole.</summary>
        public Option<int> Next { get; }

        /// <summary>The keys, in the order they are read: the digits, then the letters.</summary>
        public ReadOnlyArray<CodeKeyPicture> Keys { get; } = AllKeys;

        /// <summary>"PASTE", the key after them, which takes the code from what the player copied.</summary>
        public string PasteKey { get; } = Copy.PasteCode;

        /// <summary>"PLAY"</summary>
        public string Plate { get; } = Copy.DailyPlay;

        public bool CanPlay { get; }

        /// <summary>Whether the server is being asked for the code's duel: the plate stays down and nothing is typed until it answers.</summary>
        public bool IsAsking { get; }

        /// <summary>The plate's word once the answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The slip over the page; None when nothing is to be said.</summary>
        public Option<SlipPicture> Slip { get; }

        private static ReadOnlyArray<CodeKeyPicture> AllKeys { get; } = KeysOf(FriendCode.Alphabet);

        public static TypingCodePicture Of(AppScreen.TypingCode screen) => new(screen.Code, screen.Refusal, screen.Notice);

        private static ReadOnlyArray<CodeKeyPicture> KeysOf(string alphabet)
        {
            var keys = new List<CodeKeyPicture>(alphabet.Length);
            foreach (char letter in alphabet)
            {
                keys.Add(new CodeKeyPicture(letter));
            }

            return ReadOnlyArray.CopyOf(keys);
        }

        private static string StampOf(DuelJoinRefusal refusal) => refusal switch
        {
            DuelJoinRefusal.UnknownCode => Copy.CodeUnknown,
            DuelJoinRefusal.OwnCode => Copy.CodeYourOwn,
            DuelJoinRefusal.Taken => Copy.CodeUsed,
            DuelJoinRefusal.Expired => Copy.CodeEnded,
            _ => throw NotShownHere(refusal),
        };

        private static string WhyOf(DuelJoinRefusal refusal) => refusal switch
        {
            DuelJoinRefusal.UnknownCode => Copy.CodeUnknownWhy,
            DuelJoinRefusal.OwnCode => Copy.CodeYourOwnWhy,
            DuelJoinRefusal.Taken => Copy.CodeUsedWhy,
            DuelJoinRefusal.Expired => Copy.CodeEndedWhy,
            _ => throw NotShownHere(refusal),
        };

        /// <summary>A player with a try open sees that try, on the duels' page, and never this page with a stamp for it.</summary>
        private static ArgumentOutOfRangeException NotShownHere(DuelJoinRefusal refusal) =>
            new(nameof(refusal), refusal, "The page has no words for this refusal.");
    }

    /// <summary>A code's wells, one for each of its characters.</summary>
    internal static class CodeWells
    {
        /// <summary>The characters given, one for each well, and an empty string for each well after them.</summary>
        internal static ReadOnlyArray<string> Of(string letters)
        {
            var wells = new List<string>(FriendCode.Length);
            for (int at = 0; at < FriendCode.Length; at++)
            {
                wells.Add(at < letters.Length ? letters.Substring(at, 1) : string.Empty);
            }

            return ReadOnlyArray.CopyOf(wells);
        }
    }
}
