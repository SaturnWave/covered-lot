using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoveredLotCloud
{
    /// <summary>
    /// The same call made for each of many items, some at once, so that a call of the module that has many items ends within
    /// Cloud Code's 15 seconds without sending every one of its Cloud Save calls at the same moment.
    /// </summary>
    internal static class CallBatches
    {
        /// <summary>How many items' calls run at once.</summary>
        public const int CallsAtOnce = 10;

        /// <summary>The calls for the items, <see cref="CallsAtOnce"/> at a time, with their answers in the items' order.</summary>
        public static async Task<IReadOnlyList<TAnswer>> RunAsync<TItem, TAnswer>(IReadOnlyList<TItem> items, Func<TItem, Task<TAnswer>> call)
        {
            var answers = new List<TAnswer>(items.Count);
            foreach (TItem[] batch in items.Chunk(CallsAtOnce))
            {
                answers.AddRange(await Task.WhenAll(batch.Select(call)));
            }

            return answers;
        }

        /// <summary>The calls for the items, <see cref="CallsAtOnce"/> at a time.</summary>
        public static async Task RunAsync<TItem>(IReadOnlyList<TItem> items, Func<TItem, Task> call)
        {
            foreach (TItem[] batch in items.Chunk(CallsAtOnce))
            {
                await Task.WhenAll(batch.Select(call));
            }
        }
    }
}
