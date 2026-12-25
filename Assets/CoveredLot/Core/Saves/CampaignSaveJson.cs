using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleMeta;
using WonStars = PuzzleCore.Packs.LevelStars;

namespace CoveredLot.Core.Saves
{
    /// <summary>
    /// The save of a player of the campaign (<see cref="CampaignSave"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-save", "formatVersion": 1,
    ///   "pack": "campaign-jam", "packVersion": 1, "next": 5, "stars": "33021", "offTheMap": "0002",
    ///   "gold": 230, "firstGameOver": true, "freeSpares": 1,
    ///   "settings": { "slideBy": "drag", "speed": 100, "motion": "reduced", "sound": true, "music": true },
    ///   "phones": [{ "id": "0123456789abcdef0123456789abcdef", "turn": 4, "gold": -350 }]
    /// }
    /// </code>
    /// The levels go by their slots in that version of the pack. "next" is the slot of the level the player plays next, and is
    /// gone once they have passed the last. "stars" has a digit for each slot from slot 0 to the last won: the most stars its
    /// wins earned, or 0. "offTheMap" has the same digits for the wins of levels that an update left without a slot, and is
    /// there while there are any. "firstGameOver" is there, as true, once a level was won, "motion" once the player has chosen
    /// one, and "phones" once theirs were linked (<see cref="PhoneSharesJson"/>). Reading is strict: a text that holds anything
    /// else is no save.
    /// </summary>
    public static class CampaignSaveJson
    {
        public const string Format = "covered-lot-save";
        public const int FormatVersion = 1;

        private const string PackMember = "pack";
        private const string PackVersionMember = "packVersion";
        private const string NextMember = "next";
        private const string StarsMember = "stars";
        private const string OffTheMapMember = "offTheMap";
        private const string GoldMember = "gold";
        private const string FirstGameOverMember = "firstGameOver";
        private const string FreeSparesMember = "freeSpares";
        private const string SettingsMember = "settings";
        private const string PhonesMember = "phones";
        private const string SlideByMember = "slideBy";
        private const string SpeedMember = "speed";
        private const string MotionMember = "motion";
        private const string SoundMember = "sound";
        private const string MusicMember = "music";
        private const string Drag = "drag";
        private const string Tap = "tap";
        private const string Full = "full";
        private const string Reduced = "reduced";

        public static string Write(CampaignSave save)
        {
            PackProgress progress = save.Progress;
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(PackMember, new JsonString(progress.Pack.Value)));
            members.Add(new JsonMember(PackVersionMember, new JsonInteger(progress.Version.Value)));
            if (progress.Place is PackPlace.At at)
            {
                members.Add(new JsonMember(NextMember, new JsonInteger(SlotOf(at.Level, progress.Pack))));
            }

            members.Add(new JsonMember(StarsMember, new JsonString(DigitsOf(progress.Won, progress.Pack))));
            if (progress.LeftTheMap.Count > 0)
            {
                members.Add(new JsonMember(OffTheMapMember, new JsonString(DigitsOf(progress.LeftTheMap, progress.Pack))));
            }

            members.Add(new JsonMember(GoldMember, new JsonInteger(save.Gold.Value)));
            BookJson.AddMark(members, FirstGameOverMember, save.FirstGame == FirstGame.Completed);
            members.Add(new JsonMember(FreeSparesMember, new JsonInteger(save.FreeSpares)));
            members.Add(new JsonMember(SettingsMember, JsonOf(save.Settings)));
            if (save.Phones.All.Count > 0)
            {
                members.Add(new JsonMember(PhonesMember, PhoneSharesJson.JsonOf(save.Phones)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The save the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<CampaignSave> Read(string text) => BookJson.Read<CampaignSave>(text, Format, FormatVersion, SaveOf);

        private static JsonObject JsonOf(PlaySettings settings)
        {
            var members = new List<JsonMember>
            {
                new(SlideByMember, new JsonString(NameOf(settings.SlideBy))),
                new(SpeedMember, new JsonInteger(settings.Speed.Percent)),
                new(SoundMember, settings.Sound == SoundSwitch.On ? JsonBoolean.True : JsonBoolean.False),
                new(MusicMember, settings.Music == MusicSwitch.On ? JsonBoolean.True : JsonBoolean.False),
            };
            if (settings.ChosenMotion.TryGet(out Motion motion))
            {
                members.Add(new JsonMember(MotionMember, new JsonString(NameOf(motion))));
            }

            return new JsonObject(members);
        }

        private static CampaignSave? SaveOf(JsonFields root, List<FileProblem> problems)
        {
            PackProgress? progress = ProgressIn(root);
            long? gold = root.RequiredInteger(GoldMember, 0, int.MaxValue);
            bool? firstGameOver = AnswerFields.MarkIn(root, FirstGameOverMember, "is there without being true");
            long? freeSpares = root.RequiredInteger(FreeSparesMember, 0, Onboarding.FreeSpares);
            PlaySettings? settings = root.RequiredObject(SettingsMember) is JsonFields fields ? SettingsIn(fields) : null;
            PhoneShares? phones = root.Optional(PhonesMember) == null ? PhoneShares.None : PhoneSharesJson.In(root, PhonesMember, problems);
            if (progress == null || gold == null || firstGameOver == null || freeSpares == null || settings == null || phones == null)
            {
                return null;
            }

            return new CampaignSave(
                progress, new Gold((int)gold.Value), firstGameOver.Value ? FirstGame.Completed : FirstGame.InProgress, (int)freeSpares.Value, settings, phones);
        }

        /// <summary>The player's progress, each level of it a slot of the pack and listed once; null after reporting why it does not read.</summary>
        private static PackProgress? ProgressIn(JsonFields root)
        {
            string? id = root.RequiredString(PackMember);
            long? version = root.RequiredInteger(PackVersionMember, 1, int.MaxValue);
            bool isFinished = root.Optional(NextMember) == null;
            long? next = isFinished ? null : root.RequiredInteger(NextMember, 0, int.MaxValue);
            string? stars = root.RequiredString(StarsMember);
            string? offTheMap = root.Optional(OffTheMapMember) == null ? string.Empty : root.RequiredString(OffTheMapMember);
            if (id == null || version == null || (next == null && !isFinished) || stars == null || offTheMap == null)
            {
                return null;
            }

            // The longest slot number there is leaves room for the ids of all the others.
            if (!PackId.Parse(id).TryGet(out PackId pack) || !LevelId.For(pack, new LevelIndex(int.MaxValue)).HasValue)
            {
                root.Report(PackMember, "is no id of a pack with levels");
                return null;
            }

            if (!(WonIn(root, StarsMember, stars, pack) is List<WonLevel> won) || !(WonIn(root, OffTheMapMember, offTheMap, pack) is List<WonLevel> left))
            {
                return null;
            }

            if (left.Exists(level => won.Exists(other => other.Level == level.Level)))
            {
                root.Report(OffTheMapMember, "names a level the stars name too");
                return null;
            }

            PackPlace place = next is long slot ? new PackPlace.At(IdAt((int)slot, pack)) : new PackPlace.Finished();
            if (place is PackPlace.At at && won.Concat(left).Any(level => level.Level == at.Level))
            {
                root.Report(NextMember, "is a level already won");
                return null;
            }

            return new PackProgress(
                pack, new PackVersion((int)version.Value), won: ReadOnlyArray.CopyOf(won), place, leftTheMap: ReadOnlyArray.CopyOf(left));
        }

        /// <summary>The won levels the member's digits tell of; null after reporting why they do not read.</summary>
        private static List<WonLevel>? WonIn(JsonFields root, string member, string digits, PackId pack)
        {
            var won = new List<WonLevel>();
            for (int slot = 0; slot < digits.Length; slot++)
            {
                char digit = digits[slot];
                bool isWon = digit is '1' or '2' or '3';
                if (!isWon && (digit != '0' || slot == digits.Length - 1))
                {
                    root.Report(member, "is not a digit 0 to 3 for each slot, the last one a won level's");
                    return null;
                }

                if (isWon)
                {
                    won.Add(new WonLevel(IdAt(slot, pack), (WonStars)(digit - '0')));
                }
            }

            return won;
        }

        private static PlaySettings? SettingsIn(JsonFields fields)
        {
            Option<SlideBy> slideBy = AnswerFields.NamedIn(fields, SlideByMember, SlideByNamed, "is neither drag nor tap");
            long? percent = fields.RequiredInteger(SpeedMember, 0, int.MaxValue);
            bool motionReads = AnswerFields.OptionalNamedIn(fields, MotionMember, MotionNamed, "is neither full nor reduced", out Option<Motion> motion);
            bool? sound = AnswerFields.BooleanIn(fields, SoundMember);
            bool? music = AnswerFields.BooleanIn(fields, MusicMember);
            fields.RejectUnknownFields();
            if (!slideBy.TryGet(out SlideBy way) || percent == null || !motionReads || sound == null || music == null)
            {
                return null;
            }

            if (!MotionSpeed.FromPercent((int)percent.Value).TryGet(out MotionSpeed speed))
            {
                fields.Report(SpeedMember, "is no speed the slider has");
                return null;
            }

            PlaySettings settings = PlaySettings.Default
                .WithSlideBy(way)
                .WithSpeed(speed)
                .WithSound(sound.Value ? SoundSwitch.On : SoundSwitch.Off)
                .WithMusic(music.Value ? MusicSwitch.On : MusicSwitch.Off);
            return motion.TryGet(out Motion chosen) ? settings.WithMotion(chosen) : settings;
        }

        /// <summary>A digit for each slot from slot 0 to the last of the levels: a level's stars, and 0 between them.</summary>
        private static string DigitsOf(ReadOnlyArray<WonLevel> levels, PackId pack)
        {
            int last = -1;
            foreach (WonLevel level in levels)
            {
                last = Math.Max(last, SlotOf(level.Level, pack));
            }

            var digits = new char[last + 1];
            Array.Fill(digits, '0');
            foreach (WonLevel level in levels)
            {
                digits[SlotOf(level.Level, pack)] = (char)('0' + (int)level.Stars);
            }

            return new string(digits);
        }

        private static int SlotOf(LevelId level, PackId pack) =>
            level.SlotIn(pack).TryGet(out LevelIndex slot) ? slot.Value : throw new InvalidOperationException("Progress names only slots of its pack.");

        private static LevelId IdAt(int slot, PackId pack) =>
            LevelId.For(pack, new LevelIndex(slot)).TryGet(out LevelId id) ? id : throw new InvalidOperationException("The pack's id leaves room for every slot.");

        private static string NameOf(SlideBy slideBy) => slideBy switch
        {
            SlideBy.Drag => Drag,
            SlideBy.Tap => Tap,
            _ => throw new ArgumentOutOfRangeException(nameof(slideBy), slideBy, "A save has no name for this way of sending a piece out."),
        };

        private static Option<SlideBy> SlideByNamed(string name) => name switch
        {
            Drag => Option.Some(SlideBy.Drag),
            Tap => Option.Some(SlideBy.Tap),
            _ => Option.None<SlideBy>(),
        };

        private static string NameOf(Motion motion) => motion switch
        {
            Motion.Full => Full,
            Motion.Reduced => Reduced,
            _ => throw new ArgumentOutOfRangeException(nameof(motion), motion, "A save has no name for this motion."),
        };

        private static Option<Motion> MotionNamed(string name) => name switch
        {
            Full => Option.Some(Motion.Full),
            Reduced => Option.Some(Motion.Reduced),
            _ => Option.None<Motion>(),
        };
    }
}
