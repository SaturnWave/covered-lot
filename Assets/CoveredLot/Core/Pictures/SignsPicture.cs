using System;
using System.Collections.Generic;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A plate of the choice of a sign: one of the eight, or none.</summary>
    public sealed class SignPlatePicture
    {
        internal SignPlatePicture(Option<PlayerSign> sign, bool isPicked)
        {
            Sign = sign;
            Icon = sign.TryGet(out PlayerSign one) ? Option.Some(Icons.Of(one)) : Option.None<Icon>();
            IsPicked = isPicked;
        }

        /// <summary>What a press picks; None for no sign.</summary>
        public Option<PlayerSign> Sign { get; }

        /// <summary>The sign's icon; None on the plate for no sign, which has a word (<see cref="Word"/>).</summary>
        public Option<Icon> Icon { get; }

        /// <summary>"NONE", on the plate without an icon.</summary>
        public string Word { get; } = Copy.NoSign;

        public bool IsPicked { get; }
    }

    /// <summary>
    /// The choice of the sign beside the player's name (Q101, Q199): their badge as the others see it, with the sign picked so
    /// far, the plates to pick from, and the one that keeps it.
    /// </summary>
    public sealed class SignsPicture
    {
        internal SignsPicture(SignChoice choice, LeagueKind kind)
        {
            PlayerBadge badge = choice.You.Badge;
            Name = ReadOnlyArray.Of(Copy.Caps(Copy.FirstWordOf(badge.Name)), Copy.Caps(Copy.SecondWordOf(badge.Name)));
            Sign = choice.Picked.TryGet(out PlayerSign picked) ? Option.Some(Icons.Of(picked)) : Option.None<Icon>();
            Tag = PlaceTagPicture.Of(choice.You.Tag, kind);
            var plates = new List<SignPlatePicture>();
            foreach (PlayerSign sign in Enum.GetValues(typeof(PlayerSign)))
            {
                plates.Add(new SignPlatePicture(Option.Some(sign), choice.Picked == Option.Some(sign)));
            }

            plates.Add(new SignPlatePicture(Option.None<PlayerSign>(), !choice.Picked.HasValue));
            Plates = ReadOnlyArray.CopyOf(plates);
        }

        /// <summary>"YOUR SIGN"</summary>
        public string Heading { get; } = Copy.YourSign;

        /// <summary>The player's name in two lines: "QUIET", "MARTEN".</summary>
        public ReadOnlyArray<string> Name { get; }

        /// <summary>The sign picked, large on the badge; None for none.</summary>
        public Option<Icon> Sign { get; }

        /// <summary>The player's tag beside the name; None when they had no place in the period before.</summary>
        public Option<PlaceTagPicture> Tag { get; }

        /// <summary>"Everyone in your group sees it."</summary>
        public string SeenBy { get; } = Copy.SignIsSeen;

        /// <summary>The eight signs, then none.</summary>
        public ReadOnlyArray<SignPlatePicture> Plates { get; }

        /// <summary>"DONE"</summary>
        public string Done { get; } = Copy.Caps(Copy.Done);
    }
}
