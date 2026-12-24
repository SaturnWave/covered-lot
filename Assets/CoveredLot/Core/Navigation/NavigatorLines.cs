using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's ready-made lines after a duel (Q232, docs/duel-server.md), in place of a chat. On the page of a duel that
    /// both have played, the player can say one of them to the opponent (<see cref="ChooseALine"/>, <see cref="SayLine"/>); it
    /// is sent with that one press, stands on the duel's ticket from then on, and cannot be taken back. The settings have a
    /// switch that shows the player none and offers them none (<see cref="LinesSetting"/>).
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>How the settings' switch for the lines stands; None until the player knows the duels, whose pages alone show them.</summary>
        public Option<LinesSwitch> LinesSetting =>
            OpenDuels.TryGet(out DuelDesk? desk) && desk.IsKnown ? Option.Some(desk.Lines) : Option.None<LinesSwitch>();

        /// <summary>Turns the settings' switch for the lines; while there is none, it changes nothing.</summary>
        public void SwitchLines(LinesSwitch to)
        {
            if (LinesSetting.HasValue && OpenDuels.TryGet(out DuelDesk? desk))
            {
                desk.SwitchLines(to);
            }
        }

        /// <summary>
        /// On the page of a duel whose opponent the player can say a line to, offers them the lines. Elsewhere, and while something
        /// else is over the page, it changes nothing.
        /// </summary>
        public void ChooseALine()
        {
            if (Screen is AppScreen.DuelEnded { HasNothingOver: true, Standing: DuelStanding.Over { CanSayALine: true } } ended)
            {
                Show(ended.At(new LineStep.Choosing()), EndedBy.Quit);
            }
        }

        /// <summary>The player has chosen the line, and the server is told. While the page does not offer the lines, it changes nothing.</summary>
        public void SayLine(DuelLine line)
        {
            if (Screen is AppScreen.DuelEnded { IsOfferingLines: true } ended && _duels.TryGet(out DuelDesk? desk))
            {
                AppScreen.DuelEnded sending = ended.At(new LineStep.Sending(line));
                Show(sending, EndedBy.Quit);
                desk.Say(ended.Duel, line, isAnswered => LineAnswered(desk, sending, line, isAnswered));
            }
        }

        /// <summary>Where the page says that no answer came to the player's line, tells the server once more. Elsewhere it changes nothing.</summary>
        public void SayTheLineAgain()
        {
            if (Screen is AppScreen.DuelEnded ended && ended.Line.TryGet(out LineStep? step) && step is LineStep.NoConnection unsaid)
            {
                SayLine(unsaid.Line);
            }
        }

        /// <summary>
        /// The player says none after all: the page is as it was before it offered the lines. While it does not offer them, and
        /// while the server is being told, it changes nothing.
        /// </summary>
        public void SayNothing()
        {
            if (Screen is AppScreen.DuelEnded { IsOfferingLines: true } ended && _duels.TryGet(out DuelDesk? desk))
            {
                ShowWhatCame(desk, ended.Duel);
            }
        }

        /// <summary>The server's answer to the line, or none, while the player is still on the page that sent it: the line stands on the ticket, or the page says so.</summary>
        private void LineAnswered(DuelDesk desk, AppScreen.DuelEnded sending, DuelLine line, bool isAnswered)
        {
            if (!ReferenceEquals(Screen, sending))
            {
                return;
            }

            if (isAnswered)
            {
                ShowWhatCame(desk, sending.Duel);
            }
            else
            {
                Show(sending.At(new LineStep.NoConnection(line)), EndedBy.Quit);
            }

            ScreenUpdated();
        }
    }
}
