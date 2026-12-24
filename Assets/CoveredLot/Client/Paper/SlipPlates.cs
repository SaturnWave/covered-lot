using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;

namespace CoveredLot.Client.Paper
{
    /// <summary>The plates of a slip that say a word: the red main one and the dark others (docs/design-q198/pick/a.css, "The slip").</summary>
    internal static class SlipPlates
    {
        /// <summary>The size of the icon before a plate's word, on the main plate and on the others.</summary>
        private const float MainIconSize = 24f;
        private const float OtherIconSize = 20f;

        public static WordPlate Main(SlipPlate plate, Action<SlipAct> pressed)
        {
            WordPlate main = WordPlate.High(() => pressed(plate.Act));
            main.SetTone(PlateTone.Accent);
            main.Word = plate.Text;
            main.EnableInClassList(StyleNames.SlipLeaving, plate.Act == SlipAct.KeepPlaying);
            main.EnableInClassList(StyleNames.SlipCode, plate.Act == SlipAct.EnterCode);
            main.EnableInClassList(StyleNames.LivesWatch, plate.Act == SlipAct.WatchForALife);
            SetIcon(main, plate, MainIconSize);
            return main;
        }

        /// <summary>A dark plate: as high as the main one beside it on a square or a wide window, and lower under it on the others.</summary>
        public static WordPlate Plain(SlipPlate plate, bool isLarge, Action<SlipAct> pressed)
        {
            WordPlate plain = isLarge ? WordPlate.High(() => pressed(plate.Act)) : WordPlate.Lesser(() => pressed(plate.Act));
            plain.SetTone(PlateTone.Dark);
            plain.AddToClassList(StyleNames.SlipOther);
            plain.Word = plate.Text;
            SetIcon(plain, plate, OtherIconSize);
            return plain;
        }

        /// <summary>A dark plate on a slip where nothing beside the red one shall draw the eye: a shade darker than the others.</summary>
        public static WordPlate Darker(SlipPlate plate, bool isHigh, Action<SlipAct> pressed)
        {
            WordPlate darker = Plain(plate, isHigh, pressed);
            darker.SetTone(PlateTone.Panel);
            return darker;
        }

        private static void SetIcon(WordPlate button, SlipPlate plate, float size)
        {
            if (plate.Icon.TryGet(out Icon icon))
            {
                button.AddToClassList(StyleNames.SlipIcon);
                button.SetIcon(icon, size);
            }
        }
    }
}
