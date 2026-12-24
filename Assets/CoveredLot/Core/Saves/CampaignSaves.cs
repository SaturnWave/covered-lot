using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Records;
using LevelStars = CoveredLot.Core.Session.LevelStars;
using StarRating = CoveredLot.Core.Session.StarRating;
using WonStars = PuzzleCore.Packs.LevelStars;

namespace CoveredLot.Core.Saves
{
    /// <summary>
    /// The save of the version the store gives everyone (P15 item 9). The navigator plays from a save that counts the levels
    /// by the numbers the player sees; the phone keeps them by their slots (<see cref="CampaignSave"/>), and this turns one
    /// into the other by the index of the campaign the game ships.
    /// <list type="bullet">
    /// <item><description>A new install starts at Level 1 at once, with no code to type.</description></item>
    /// <item><description>A phone that has played the closed test, whose levels were others, starts at the level number it had
    /// reached there, with its gold, its onboarding and its settings (Q235). The levels before it are open and have no stars
    /// yet. The save is kept as the campaign's at once, so that the closed test's is taken over once.</description></item>
    /// <item><description>A save played on an earlier version of the pack is carried to the shipped one as it is read
    /// (<see cref="PackMaps"/>), and kept so at once, so that each map is applied once. The wins an update left without a slot
    /// stay in the save, and are back with a version that has the slot again.</description></item>
    /// <item><description>A save that does not read, or that no map carries, is put aside and never written over, and the
    /// player starts as on a phone without one.</description></item>
    /// </list>
    /// </summary>
    public sealed class CampaignSaves : ITestSaves
    {
        private readonly ICampaignFile _file;
        private readonly ILevelTexts _texts;

        /// <summary>Reads the save of the closed test this phone played.</summary>
        private readonly Func<Option<TestSave>> _closedTests;

        /// <summary>The index of the campaign the game ships. None when it does not read: the game then shows its problem screen, and the save stays as it is.</summary>
        private readonly Option<PackIndex> _shipped;

        /// <summary>The wins the shipped version has no slot for, as the save read them: the navigator knows their stars alone.</summary>
        private ReadOnlyArray<WonLevel> _leftTheMap = ReadOnlyArray.Empty<WonLevel>();

        /// <summary>The saves of a phone that never played the closed test.</summary>
        /// <param name="file">Where the save is kept.</param>
        /// <param name="texts">Where the campaign's index and its maps are read from.</param>
        public CampaignSaves(ICampaignFile file, ILevelTexts texts)
            : this(file, texts, () => Option.None<TestSave>())
        {
        }

        /// <param name="file">Where the save is kept.</param>
        /// <param name="texts">Where the campaign's index and its maps are read from.</param>
        /// <param name="closedTests">Reads the save of the closed test this phone played; asked only while there is none of the campaign to play on from.</param>
        public CampaignSaves(ICampaignFile file, ILevelTexts texts, Func<Option<TestSave>> closedTests)
        {
            _file = file;
            _texts = texts;
            _closedTests = closedTests;
            _shipped = LevelCatalogue.ReadIndex(texts, ShippedPacks.IdOf(ShippedPack.Campaign));
        }

        /// <summary>The player's save, or a new player's: never None, as nobody has to say who they are.</summary>
        public Option<TestSave> Read()
        {
            if (!_shipped.TryGet(out PackIndex? shipped))
            {
                return Option.Some(NewPlayers());
            }

            if (!_file.Read().TryGet(out string? text))
            {
                return Option.Some(FirstSave(shipped));
            }

            switch (SaveIn(text, shipped))
            {
                case FileLoadResult<CampaignSave>.Loaded loaded:
                    KeepIfChanged(loaded.Value, text);
                    _leftTheMap = loaded.Value.Progress.LeftTheMap;
                    return Option.Some(ByNumbers(loaded.Value, shipped));
                case FileLoadResult<CampaignSave>.Invalid invalid:
                    _file.PutAside(string.Join("; ", invalid.Problems.Select(problem => problem.ToString())));
                    return Option.Some(FirstSave(shipped));
                case var other:
                    throw new UnknownEngineCaseException(other);
            }
        }

        public void Write(TestSave save)
        {
            if (_shipped.TryGet(out PackIndex? shipped))
            {
                var kept = new CampaignSave(ProgressOf(save, shipped), save.Gold, save.FirstGame, save.FreeSpares, save.Settings);
                _file.Write(CampaignSaveJson.Write(kept));
            }
        }

        private static TestSave NewPlayers() => TestSave.Start(new TestPlayer.StorePlayer());

        /// <summary>
        /// What a phone without a save of the campaign starts from: the closed test's, if it played that, kept as the
        /// campaign's from now on, or else a new player's.
        /// </summary>
        private TestSave FirstSave(PackIndex shipped)
        {
            if (!_closedTests().TryGet(out TestSave? played))
            {
                return NewPlayers();
            }

            int next = Math.Min(played.Next.Value, shipped.LevelCount + 1);
            TestSave goesOn = played.At(new TestPlayer.StorePlayer(), new LevelNumber(next));
            Write(goesOn);
            return goesOn;
        }

        /// <summary>The save the text holds, its progress on the shipped version of the pack, or what stands in its way.</summary>
        private FileLoadResult<CampaignSave> SaveIn(string text, PackIndex shipped)
        {
            FileLoadResult<CampaignSave> read = CampaignSaveJson.Read(text);
            if (!(read is FileLoadResult<CampaignSave>.Loaded kept))
            {
                return read;
            }

            return PackMaps.CarriedTo(shipped, kept.Value.Progress, _texts) switch
            {
                FileLoadResult<PackProgress>.Loaded carried => new FileLoadResult<CampaignSave>.Loaded(kept.Value.With(carried.Value)),
                FileLoadResult<PackProgress>.Invalid stuck => new FileLoadResult<CampaignSave>.Invalid(stuck.Problems),
                var other => throw new UnknownEngineCaseException(other),
            };
        }

        /// <summary>Keeps the save read from the text again when it is no longer what the text says, as after an update.</summary>
        private void KeepIfChanged(CampaignSave save, string text)
        {
            string now = CampaignSaveJson.Write(save);
            if (now != text)
            {
                _file.Write(now);
            }
        }

        /// <summary>The save with its levels by the numbers they have in the shipped version.</summary>
        private static TestSave ByNumbers(CampaignSave save, PackIndex shipped)
        {
            LevelNumber next = save.Progress.Place is PackPlace.At at ? NumberOf(at.Level, shipped) : new LevelNumber(shipped.LevelCount + 1);
            LevelStars stars = LevelStars.None;
            foreach (WonLevel level in save.Progress.Won)
            {
                stars = stars.Won(NumberOf(level.Level, shipped), (StarRating)level.Stars);
            }

            LevelStars withThoseOffTheMap = stars.WithOffTheMap(ReadOnlyArray.CopyOf(save.Progress.LeftTheMap.Select(level => (StarRating)level.Stars)));
            return new TestSave(new TestPlayer.StorePlayer(), shipped.Pack, next, save.Gold, save.FirstGame, save.FreeSpares, withThoseOffTheMap, save.Settings);
        }

        /// <summary>
        /// The navigator's progress by the slots of the shipped version. The place is past every win, as the maps ask of it: a
        /// save whose next level lies before a level won would be refused at the next update.
        /// </summary>
        private PackProgress ProgressOf(TestSave save, PackIndex shipped)
        {
            var won = new List<WonLevel>();
            int place = save.Next.Value;
            for (int number = 1; number <= shipped.LevelCount; number++)
            {
                var level = new LevelNumber(number);
                if (save.Stars.Of(level).TryGet(out StarRating rating))
                {
                    won.Add(new WonLevel(shipped.IdOf(level), (WonStars)rating));
                    place = Math.Max(place, number + 1);
                }
            }

            return new PackProgress(
                shipped.Pack,
                shipped.Version,
                won: ReadOnlyArray.CopyOf(won),
                place <= shipped.LevelCount ? new PackPlace.At(shipped.IdOf(new LevelNumber(place))) : new PackPlace.Finished(),
                leftTheMap: _leftTheMap);
        }

        private static LevelNumber NumberOf(LevelId level, PackIndex shipped) =>
            shipped.NumberOf(level).TryGet(out LevelNumber number) ? number : throw new InvalidOperationException("Progress carried to the shipped version names only its levels.");
    }
}
