using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>How the stub with what the servers hold of the player is on the slip's ticket. Closed set.</summary>
    public enum ServersStub
    {
        /// <summary>Torn off and leaning away from it: the slip asks whether it shall go.</summary>
        LeansAway,

        /// <summary>Not there any more: all of it is deleted.</summary>
        IsGone,

        /// <summary>A part of it as before: no answer came.</summary>
        IsWhole,
    }

    /// <summary>
    /// The slip about the player's online data, over the settings (Q115, Q234; docs/design-q198/pick/settings.html, "YOUR ONLINE
    /// DATA"). One ticket tells all three of them: a head, and under its tear line two stubs, what the servers hold of the player
    /// and what stays on the phone.
    /// </summary>
    public sealed class OnlineDataSlipPicture
    {
        private OnlineDataSlipPicture(
            ServersStub servers,
            ReadOnlyArray<string> sentence,
            ReadOnlyArray<string> lines,
            bool linesRunOn,
            Option<string> goes,
            Option<string> stays,
            ReadOnlyArray<SlipPlate> plates)
        {
            Servers = servers;
            Sentence = sentence;
            Lines = lines;
            LinesRunOn = linesRunOn;
            Goes = goes;
            Stays = stays;
            Plates = plates;
        }

        /// <summary>Whether all of it shall be deleted: "Delete it for good?" Its main plate keeps it.</summary>
        public static OnlineDataSlipPicture Asks { get; } = new(
            ServersStub.LeansAway,
            ReadOnlyArray.Of(Copy.DeleteForGoodStart, Copy.DeleteForGoodEnd),
            ReadOnlyArray.Empty<string>(),
            linesRunOn: false,
            goes: Option.Some(Copy.OnlineDataGoes),
            stays: Option.Some(Copy.PhoneKeeps),
            ReadOnlyArray.Of(
                new SlipPlate(SlipAct.Back, SlipPlateLook.Main, Copy.KeepIt),
                new SlipPlate(SlipAct.DeleteOnlineData, SlipPlateLook.Plain, Copy.DeleteIt)));

        /// <summary>The servers hold nothing of the player any more: "It is deleted."</summary>
        public static OnlineDataSlipPicture Deleted { get; } = new(
            ServersStub.IsGone,
            ReadOnlyArray.Of(Copy.ItIsDeleted),
            ReadOnlyArray.Of(Copy.StartsNewStart, Copy.StartsNewEnd),
            linesRunOn: true,
            goes: Option.None<string>(),
            stays: Option.None<string>(),
            ReadOnlyArray.Of(new SlipPlate(SlipAct.Back, SlipPlateLook.Main, Copy.OkWord)));

        /// <summary>No answer came, so that some of it, or all, may still be there: "Not deleted yet."</summary>
        public static OnlineDataSlipPicture NotDeleted { get; } = new(
            ServersStub.IsWhole,
            ReadOnlyArray.Of(Copy.NotDeletedYet),
            ReadOnlyArray.Of(Copy.ServerDidNotAnswer, Copy.TryAgainOnline),
            linesRunOn: false,
            goes: Option.None<string>(),
            stays: Option.None<string>(),
            ReadOnlyArray.Of(
                new SlipPlate(SlipAct.DeleteOnlineData, SlipPlateLook.Main, Copy.TryAgain),
                new SlipPlate(SlipAct.Back, SlipPlateLook.Plain, Copy.Caps(Copy.Back))));

        public ServersStub Servers { get; }

        /// <summary>The small red line at the top: "YOUR ONLINE DATA".</summary>
        public string Heading { get; } = Copy.OnlineDataHead;

        /// <summary>The large sentence, in the parts that a narrow window prints as its lines; a large one has it on one.</summary>
        public ReadOnlyArray<string> Sentence { get; }

        /// <summary>The same on one line.</summary>
        public string WholeSentence => Copy.InOneLine(Sentence);

        /// <summary>The smaller lines under it, each whole in every window; none while the slip asks.</summary>
        public ReadOnlyArray<string> Lines { get; }

        /// <summary>Whether they are one sentence, with no gap between them.</summary>
        public bool LinesRunOn { get; }

        /// <summary>What the slip says under the things on the servers; None on one that lets the stub speak for itself.</summary>
        public Option<string> Goes { get; }

        /// <summary>The same under those on the phone.</summary>
        public Option<string> Stays { get; }

        /// <summary>The plates, the main one first.</summary>
        public ReadOnlyArray<SlipPlate> Plates { get; }

        /// <summary>What the plate that deletes says once the servers' answer takes a while: "ONE MOMENT".</summary>
        public string AskingPlate { get; } = Copy.DailyAsking;

        /// <summary>The tag of the league on the servers' stub, always this one: "TOP 20".</summary>
        public PlaceTagPicture Tag { get; } = PlaceTagPicture.Of(LeagueBand.EleventhToTwentieth, LeagueKind.Weekly);

        /// <summary>The duel under it, always this one: "3" "TO" "4".</summary>
        public string MyBays { get; } = Copy.DuelNumber(3);

        public string To { get; } = Copy.DuelTo;

        public string TheirBays { get; } = Copy.DuelNumber(4);

        /// <summary>The level on the phone's stub, always this one: "33".</summary>
        public string Level { get; } = Copy.LevelNumberText(new LevelNumber(33));
    }
}
