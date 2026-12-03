using System;
using System.Collections.Generic;
using System.Globalization;
using PuzzleCore;

namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// Reads the SVG path data the design's icons and pictures are drawn from (Covered Lot v2: the prototype's inline SVG,
    /// Lucide's icons among them) into absolute commands in thousandths of a unit (<see cref="PathCommand"/>), without
    /// floating point and without the device culture: digits are read one by one. It reads the commands M, L, H, V, C, Q, A
    /// and Z in both cases, a command's parameters repeated without the letter, numbers with or without a leading digit
    /// ("-.5"), run together where a sign or a second point starts the next ("-3.986-3.987", ".5.83"), and an arc's flags
    /// written without separators. H and V become lines; a relative command adds the current point. Numbers keep three
    /// decimals, rounded half up at the fourth. Text it cannot read throws, as path data is written in the code, not typed.
    /// </summary>
    public static class PathData
    {
        /// <summary>The commands of the path data, in order.</summary>
        /// <exception cref="FormatException">The text is not path data this reader reads.</exception>
        public static ReadOnlyArray<PathCommand> Parse(string data)
        {
            var reader = new Reader(data);
            var commands = new List<PathCommand>();
            Milli x = default;
            Milli y = default;
            Milli startX = default;
            Milli startY = default;
            char command = ' ';
            while (reader.SkipSeparators())
            {
                if (reader.AtCommand())
                {
                    command = reader.ReadCommand();
                }
                else if (command == ' ' || command == 'Z' || command == 'z')
                {
                    throw new FormatException("Path data has a number where a command should be, at " + reader.Place.ToString(CultureInfo.InvariantCulture) + ".");
                }

                bool relative = char.IsLower(command);
                Milli baseX = relative ? x : default;
                Milli baseY = relative ? y : default;
                switch (char.ToUpperInvariant(command))
                {
                    case 'M':
                        x = baseX + reader.ReadNumber();
                        y = baseY + reader.ReadNumber();
                        startX = x;
                        startY = y;
                        commands.Add(new PathCommand.MoveTo(x, y));
                        command = relative ? 'l' : 'L';
                        break;
                    case 'L':
                        x = baseX + reader.ReadNumber();
                        y = baseY + reader.ReadNumber();
                        commands.Add(new PathCommand.LineTo(x, y));
                        break;
                    case 'H':
                        x = baseX + reader.ReadNumber();
                        commands.Add(new PathCommand.LineTo(x, y));
                        break;
                    case 'V':
                        y = baseY + reader.ReadNumber();
                        commands.Add(new PathCommand.LineTo(x, y));
                        break;
                    case 'C':
                        Milli x1 = baseX + reader.ReadNumber();
                        Milli y1 = baseY + reader.ReadNumber();
                        Milli x2 = baseX + reader.ReadNumber();
                        Milli y2 = baseY + reader.ReadNumber();
                        x = baseX + reader.ReadNumber();
                        y = baseY + reader.ReadNumber();
                        commands.Add(new PathCommand.CubicTo(x1, y1, x2, y2, x, y));
                        break;
                    case 'Q':
                        Milli qx = baseX + reader.ReadNumber();
                        Milli qy = baseY + reader.ReadNumber();
                        x = baseX + reader.ReadNumber();
                        y = baseY + reader.ReadNumber();
                        commands.Add(new PathCommand.QuadTo(qx, qy, x, y));
                        break;
                    case 'A':
                        Milli radiusX = reader.ReadNumber();
                        Milli radiusY = reader.ReadNumber();
                        Milli rotation = reader.ReadNumber();
                        bool largeArc = reader.ReadFlag();
                        bool sweep = reader.ReadFlag();
                        x = baseX + reader.ReadNumber();
                        y = baseY + reader.ReadNumber();
                        commands.Add(new PathCommand.ArcTo(radiusX, radiusY, rotation, largeArc, sweep, x, y));
                        break;
                    case 'Z':
                        x = startX;
                        y = startY;
                        commands.Add(new PathCommand.Close());
                        break;
                    default:
                        throw new FormatException("Path data has a command this reader does not read: " + new string(command, 1) + ".");
                }
            }

            return ReadOnlyArray.CopyOf(commands);
        }

        /// <summary>A cursor over the path data's characters.</summary>
        private sealed class Reader
        {
            private readonly string _data;
            private int _place;

            public Reader(string data) => _data = data;

            public int Place => _place;

            /// <summary>Skips spaces and commas; says whether anything is left.</summary>
            public bool SkipSeparators()
            {
                while (_place < _data.Length && (_data[_place] == ' ' || _data[_place] == ',' || _data[_place] == '\n' || _data[_place] == '\t'))
                {
                    _place++;
                }

                return _place < _data.Length;
            }

            public bool AtCommand() => char.ToUpperInvariant(_data[_place]) is 'M' or 'L' or 'H' or 'V' or 'C' or 'Q' or 'A' or 'Z';

            public char ReadCommand() => _data[_place++];

            /// <summary>An arc's flag: one character, 0 or 1, with or without separators around it.</summary>
            public bool ReadFlag()
            {
                SkipSeparators();
                char flag = _place < _data.Length ? _data[_place] : ' ';
                if (flag != '0' && flag != '1')
                {
                    throw new FormatException("Path data has no arc flag at " + _place.ToString(CultureInfo.InvariantCulture) + ".");
                }

                _place++;
                return flag == '1';
            }

            /// <summary>A number in thousandths: an optional sign, digits, and an optional point and digits.</summary>
            public Milli ReadNumber()
            {
                SkipSeparators();
                int sign = 1;
                if (_place < _data.Length && (_data[_place] == '-' || _data[_place] == '+'))
                {
                    sign = _data[_place] == '-' ? -1 : 1;
                    _place++;
                }

                long whole = 0;
                int digits = 0;
                while (_place < _data.Length && char.IsDigit(_data[_place]))
                {
                    whole = (whole * 10) + (_data[_place] - '0');
                    _place++;
                    digits++;
                }

                long thousandths = 0;
                if (_place < _data.Length && _data[_place] == '.')
                {
                    _place++;
                    int place = 0;
                    while (_place < _data.Length && char.IsDigit(_data[_place]))
                    {
                        int digit = _data[_place] - '0';
                        if (place < 3)
                        {
                            thousandths = (thousandths * 10) + digit;
                        }
                        else if (place == 3 && digit >= 5)
                        {
                            thousandths++;
                        }

                        place++;
                        digits++;
                        _place++;
                    }

                    for (int pad = Math.Min(place, 3); pad < 3; pad++)
                    {
                        thousandths *= 10;
                    }
                }

                if (digits == 0)
                {
                    throw new FormatException("Path data has no number at " + _place.ToString(CultureInfo.InvariantCulture) + ".");
                }

                return new Milli((int)(sign * ((whole * 1000) + thousandths)));
            }
        }
    }
}
