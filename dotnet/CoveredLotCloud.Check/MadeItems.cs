using System;
using System.Collections.Generic;
using System.Threading;
using CoveredLot.Core.Online;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The items a run's duels make on production: each duel's, and that of each friend duel's code an answer showed. No
    /// player may read one, so the run cannot tell whether they go with its players' data: the item file gets each item's id
    /// once, a line each, as soon as an answer names the duel or the code, and tools/cloud-check.sh looks with the UGS tool,
    /// after the last player of the run deleted their data, that none is left.
    /// </summary>
    public sealed class MadeItems
    {
        private readonly LineFile _file;
        private readonly HashSet<string> _noted = new(StringComparer.Ordinal);
        private readonly Lock _gate = new();

        public MadeItems(string file) => _file = new LineFile(file);

        public void Add(DuelId duel) => Add(DuelItems.Of(duel));

        public void Add(FriendCode code) => Add(DuelItems.OfCode(code));

        private void Add(string item)
        {
            lock (_gate)
            {
                if (_noted.Add(item))
                {
                    _file.Add(item);
                }
            }
        }
    }
}
