using System;
using System.IO;
using SharedClient.Analytics;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// The sink tied to no destination (P12 item 8): it keeps each batch's envelope on the phone, in its folder, as the
    /// file "&lt;key&gt;.json" (<see cref="KeptFile"/>), a batch's later write in place of its earlier one. A write is done
    /// once the file holds it; one that could not be written finds the destination unreachable, so the outbox keeps the
    /// batch for a later write. Nothing leaves the phone: the Cloud Save sink takes this one's place once the user's Unity
    /// Cloud project exists and the UGS packages are added (P12 design decision 4, Q91), and until then a development
    /// build's play data can be read off the phone over adb. It reports at once, before Write or DeleteEverything returns.
    /// </summary>
    public sealed class PhoneFolderSink : IAnalyticsSink
    {
        private readonly string _folder;

        public PhoneFolderSink(string folder) => _folder = folder;

        public void Write(PendingWrite write, Action<SinkResult> reported)
        {
            bool written = Made() && new KeptFile(_folder, write.Key + ".json", "play data").Write(write.Body);
            reported(written ? SinkResult.Done : SinkResult.Unreachable);
        }

        /// <summary>Deletes every file in the folder, which only this sink writes; done when none is left.</summary>
        public void DeleteEverything(Action<SinkResult> reported) => reported(Emptied() ? SinkResult.Done : SinkResult.Unreachable);

        /// <summary>Makes the folder unless it exists; false, logged as an error, when it cannot be made.</summary>
        private bool Made()
        {
            try
            {
                Directory.CreateDirectory(_folder);
                return true;
            }
            catch (IOException problem)
            {
                return Failed("made", problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return Failed("made", problem);
            }
        }

        /// <summary>Deletes the folder's files; false, logged as an error, when one could not be deleted.</summary>
        private bool Emptied()
        {
            if (!Directory.Exists(_folder))
            {
                return true;
            }

            try
            {
                foreach (string file in Directory.GetFiles(_folder))
                {
                    File.Delete(file);
                }

                return true;
            }
            catch (IOException problem)
            {
                return Failed("emptied", problem);
            }
            catch (UnauthorizedAccessException problem)
            {
                return Failed("emptied", problem);
            }
        }

        private bool Failed(string what, Exception problem)
        {
            Debug.LogError("The play data's folder " + _folder + " could not be " + what + ": " + problem.Message);
            return false;
        }
    }
}
