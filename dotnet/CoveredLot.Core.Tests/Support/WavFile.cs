using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// A recording in a WAV file that holds plain whole numbers: its channels, rate and samples, each from -1 to 1. The file
    /// must be the shortest of its kind, one head of 44 bytes and then the samples, as tools/sounds/make.py writes it.
    /// </summary>
    internal sealed class WavFile
    {
        private const int HeadBytes = 44;
        private const int PlainNumbers = 1;
        private const double FullScale = 32768.0;

        private WavFile(int channels, int rate, int bits, double[] samples)
        {
            Channels = channels;
            Rate = rate;
            Bits = bits;
            Samples = samples;
        }

        public int Channels { get; }

        public int Rate { get; }

        public int Bits { get; }

        public double[] Samples { get; }

        public double Seconds => (double)Samples.Length / Rate;

        /// <summary>The highest sample, either way from silence.</summary>
        public double Peak => Samples.Max(sample => Math.Abs(sample));

        public static WavFile Read(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            ReadOnlySpan<byte> head = bytes.AsSpan(0, HeadBytes);
            string words = Encoding.ASCII.GetString(head[..4]) + Encoding.ASCII.GetString(head[8..16]) + Encoding.ASCII.GetString(head[36..40]);
            int format = BinaryPrimitives.ReadInt16LittleEndian(head[20..]);
            int length = BinaryPrimitives.ReadInt32LittleEndian(head[40..]);
            if (words != "RIFFWAVEfmt data" || format != PlainNumbers || length != bytes.Length - HeadBytes)
            {
                throw new InvalidDataException(Path.GetFileName(path) + " is no plain WAV file with one head and its samples.");
            }

            var samples = new double[length / sizeof(short)];
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(HeadBytes + (index * sizeof(short)))) / FullScale;
            }

            return new WavFile(
                BinaryPrimitives.ReadInt16LittleEndian(head[22..]),
                BinaryPrimitives.ReadInt32LittleEndian(head[24..]),
                BinaryPrimitives.ReadInt16LittleEndian(head[34..]),
                samples);
        }

        /// <summary>How much of this one tone the recording holds, by Goertzel's sum.</summary>
        public double LevelOf(double hertz)
        {
            double turn = 2.0 * Math.Cos(2.0 * Math.PI * hertz / Rate);
            double last = 0.0;
            double before = 0.0;
            foreach (double sample in Samples)
            {
                (last, before) = (sample + (turn * last) - before, last);
            }

            return Math.Sqrt((last * last) + (before * before) - (turn * last * before));
        }

        /// <summary>The seconds from the start by which this share of the recording's whole energy has sounded.</summary>
        public double SecondsUntil(double share)
        {
            double wanted = share * Samples.Sum(sample => sample * sample);
            double sounded = 0.0;
            int index = 0;
            while (index < Samples.Length && sounded < wanted)
            {
                sounded += Samples[index] * Samples[index];
                index++;
            }

            return (double)index / Rate;
        }
    }
}
