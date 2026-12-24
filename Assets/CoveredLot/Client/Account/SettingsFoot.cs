using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Account
{
    /// <summary>
    /// The foot of the settings (Q234; docs/design-q198/pick/settings.html, "foot"), which stands apart from what is switched: the
    /// way to the privacy policy; the deletion of the player's online data, while the servers hold any (Q115); the rules and the
    /// credits; and a last line with the version and the player's code. On an inner screen held upright a plate as wide as the
    /// column would lie on the fold, so there the first two stand beside each other, one in each half.
    /// </summary>
    internal sealed class SettingsFoot : VisualElement
    {
        /// <summary>The heading and the plate of the online data.</summary>
        private readonly VisualElement _onlineData;

        /// <summary>The player's code and the words before it.</summary>
        private readonly VisualElement _account;
        private readonly Label _version = Classed.Label(StyleNames.SettingsLastWords, PickingMode.Ignore);
        private readonly Label _code = Classed.Label(StyleNames.SettingsCode, PickingMode.Ignore);

        /// <param name="picture">The foot as it is now, whose words it has; <see cref="Show"/> then follows what changes.</param>
        /// <param name="delete">Asks whether the online data shall be deleted.</param>
        public SettingsFoot(SettingsFootPicture picture, SettingsWays ways, Action delete)
        {
            AddToClassList(StyleNames.SettingsFoot);
            pickingMode = PickingMode.Ignore;
            VisualElement singles = Classed.Element(StyleNames.SettingsSingles, PickingMode.Ignore);
            if (ways.PrivacyPolicy.TryGet(out Action? openThePolicy))
            {
                PlateButton policy = SettingParts.Way(picture.PolicyPlate, openThePolicy);
                policy.AddToClassList(StyleNames.SettingsPolicy);
                singles.Add(SingleOf(picture.PrivacyHead, policy));
            }

            PlateButton deletion = SettingParts.Way(picture.DeletePlate, delete);
            deletion.SetTone(PlateTone.Panel);
            deletion.AddToClassList(StyleNames.SettingsDelete);
            _onlineData = SingleOf(picture.OnlineDataHead, deletion);
            singles.Add(_onlineData);
            Add(singles);

            PlateButton credits = SettingParts.Way(picture.CreditsPlate, ways.Credits);
            credits.AddToClassList(StyleNames.SettingsCredits);
            Add(SettingParts.Head(picture.AboutHead));
            Add(SettingParts.Row(SettingParts.Way(picture.HelpPlate, ways.Help), credits));

            Label codeHead = Classed.Label(StyleNames.SettingsLastWords, PickingMode.Ignore);
            codeHead.text = picture.CodeHead;
            _account = Classed.Box(StyleNames.SettingsAccount, codeHead, _code);
            Add(Classed.Box(StyleNames.SettingsLast, _version, _account));
            Show(picture);
        }

        /// <summary>Shows the version, and what there is of the player online: without anything neither its plate nor a code.</summary>
        public void Show(SettingsFootPicture picture)
        {
            _version.text = picture.Version;
            bool isOnline = picture.Code.TryGet(out string? code);
            _code.text = isOnline ? code : string.Empty;
            DisplayStyle online = isOnline ? DisplayStyle.Flex : DisplayStyle.None;
            _onlineData.style.display = online;
            _account.style.display = online;
        }

        private static VisualElement SingleOf(string heading, PlateButton plate) =>
            Classed.Box(StyleNames.SettingsSingle, SettingParts.Head(heading), SettingParts.Row(plate));
    }
}
