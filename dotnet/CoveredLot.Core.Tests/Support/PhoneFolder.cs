using System;
using System.Collections.Generic;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The files on a phone that hold what a copy of the player's progress is made of, kept in memory as their texts, so that
    /// every read goes through the text as on the phone. The test reads which were written, in order, puts an older text back,
    /// and can have the phone stop at a write, as one whose battery runs out does.
    /// </summary>
    internal sealed class PhoneFolder
    {
        private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

        /// <summary>How many writes the phone still makes before it stops; None for one that goes on.</summary>
        private Option<int> _writesLeft = Option.None<int>();

        public PhoneFolder()
        {
            Save = new SaveFile(this);
            Daily = new DailyFile(this);
            Shop = new ShopFile(this);
            Insight = new InsightFile(this);
            Tags = new TagFile(this);
            Link = new LinkFile(this);
        }

        public ICampaignFile Save { get; }

        public IDailyBooks Daily { get; }

        public IShopBooks Shop { get; }

        public IInsightBooks Insight { get; }

        public ITagBooks Tags { get; }

        public ILinkBooks Link { get; }

        /// <summary>The files written, in order: "save", "daily", "shop", "insight", "tags" or "link".</summary>
        public List<string> Written { get; } = new();

        /// <summary>The text of a file; None while there is none.</summary>
        public Option<string> TextOf(string file) => _files.TryGetValue(file, out string? text) ? Option.Some(text) : Option.None<string>();

        /// <summary>Puts a text in a file's place, as a backup that comes back does.</summary>
        public void Put(string file, string text) => _files[file] = text;

        /// <summary>The phone makes so many writes more, and stops in the place of the next.</summary>
        public void StopAfter(int writes) => _writesLeft = Option.Some(writes);

        /// <summary>The phone is on again, and goes on.</summary>
        public void IsOnAgain() => _writesLeft = Option.None<int>();

        private void Write(string file, string text)
        {
            if (_writesLeft.TryGet(out int left))
            {
                if (left == 0)
                {
                    throw new OperationCanceledException("The phone has stopped.");
                }

                _writesLeft = Option.Some(left - 1);
            }

            _files[file] = text;
            Written.Add(file);
        }

        /// <summary>A book in a file of the folder.</summary>
        private abstract class BookFile<T>
            where T : class
        {
            private readonly PhoneFolder _folder;
            private readonly string _file;
            private readonly Func<string, FileLoadResult<T>> _read;
            private readonly Func<T, string> _write;

            protected BookFile(PhoneFolder folder, string file, Func<string, FileLoadResult<T>> read, Func<T, string> write)
            {
                _folder = folder;
                _file = file;
                _read = read;
                _write = write;
            }

            public Option<T> Read()
            {
                if (!_folder.TextOf(_file).TryGet(out string? text))
                {
                    return Option.None<T>();
                }

                return _read(text) is FileLoadResult<T>.Loaded loaded ? Option.Some(loaded.Value) : throw new XunitException(_file + " does not read: " + text);
            }

            public void Write(T book) => _folder.Write(_file, _write(book));
        }

        private sealed class DailyFile : BookFile<DailyBook>, IDailyBooks
        {
            public DailyFile(PhoneFolder folder)
                : base(folder, "daily", DailyBookJson.Read, DailyBookJson.Write)
            {
            }
        }

        private sealed class ShopFile : BookFile<ShopBook>, IShopBooks
        {
            public ShopFile(PhoneFolder folder)
                : base(folder, "shop", ShopBookJson.Read, ShopBookJson.Write)
            {
            }
        }

        private sealed class InsightFile : BookFile<InsightBook>, IInsightBooks
        {
            public InsightFile(PhoneFolder folder)
                : base(folder, "insight", InsightBookJson.Read, InsightBookJson.Write)
            {
            }
        }

        private sealed class TagFile : BookFile<TagBook>, ITagBooks
        {
            public TagFile(PhoneFolder folder)
                : base(folder, "tags", TagBookJson.Read, TagBookJson.Write)
            {
            }
        }

        private sealed class LinkFile : BookFile<LinkBook>, ILinkBooks
        {
            public LinkFile(PhoneFolder folder)
                : base(folder, "link", LinkBookJson.Read, LinkBookJson.Write)
            {
            }
        }

        private sealed class SaveFile : ICampaignFile
        {
            private readonly PhoneFolder _folder;

            public SaveFile(PhoneFolder folder) => _folder = folder;

            public Option<string> Read() => _folder.TextOf("save");

            public void Write(string text) => _folder.Write("save", text);

            public void PutAside(string why) => throw new XunitException("The game cannot play on from its save: " + why);
        }
    }
}
