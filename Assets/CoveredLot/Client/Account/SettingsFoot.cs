using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Account
{
    /// <summary>
    /// The foot of the settings (Q234; docs/design-q198/pick/settings.html, "foot"), which stands apart from what is switched: the
    /// way to the languages, once the game speaks more than one; the ways to what the player answered the ad network, while there
    /// is an answer to change (K24), and to the privacy policy; the deletion of the player's online data, while the servers hold
    /// any (Q115); the rules and the credits; and a last line with the version and the player's code. On an inner screen held
    /// upright a plate as wide as the column would lie on the fold, so there what has one plate stands two by two, one in each
    /// half, the deletion beside the languages.
    /// </summary>
    internal sealed class SettingsFoot : VisualElement
    {
        private readonly VisualElement _singles = Classed.Element(StyleNames.SettingsSingles, PickingMode.Ignore);

        /// <summary>The languages' heading and plate; None while there is nothing to choose.</summary>
        private readonly Option<VisualElement> _languages;

        /// <summary>The heading and the plates of the ad network's options and of the privacy policy.</summary>
        private readonly VisualElement _privacy;
        private readonly PlateButton _options;

        /// <summary>The way to the privacy policy; None while it has no address.</summary>
        private readonly Option<PlateButton> _policy;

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
            EnableInClassList(StyleNames.SettingsWithLanguages, picture.Languages.HasValue);
            _languages = picture.Languages.TryGet(out LanguagesPicture? languages)
                ? Option.Some(SingleOf(languages.Heading, SettingParts.Opening(languages.Spoken, ways.Languages)))
                : Option.None<VisualElement>();
            _options = SettingParts.Way(picture.OptionsPlate, ways.AdOptions);
            _options.AddToClassList(StyleNames.SettingsOptions);
            _policy = ways.PrivacyPolicy.TryGet(out Action? openThePolicy)
                ? Option.Some(PolicyPlate(picture.PolicyPlate, openThePolicy))
                : Option.None<PlateButton>();
            VisualElement privacyRow = SettingParts.Row(_options);
            if (_policy.TryGet(out PlateButton? policy))
            {
                privacyRow.Add(policy);
            }

            _privacy = new VisualElement { pickingMode = PickingMode.Ignore };
            _privacy.Add(SettingParts.Head(picture.PrivacyHead));
            _privacy.Add(privacyRow);

            PlateButton deletion = SettingParts.Way(picture.DeletePlate, delete);
            deletion.SetTone(PlateTone.Panel);
            deletion.AddToClassList(StyleNames.SettingsDelete);
            _onlineData = SingleOf(picture.OnlineDataHead, deletion);
            StandInOrder(isTwoByTwo: false);
            Add(_singles);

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

        /// <summary>Lays the foot out for a window of this shape.</summary>
        public void Shape(WindowShape shape) => StandInOrder(shape.FoldsDownTheMiddle);

        /// <summary>
        /// Shows the version; the ways about privacy that there are, two of them side by side; and what there is of the player
        /// online: without anything neither its plate nor a code.
        /// </summary>
        public void Show(SettingsFootPicture picture)
        {
            _version.text = picture.Version;
            _options.style.display = picture.HasAdOptions ? DisplayStyle.Flex : DisplayStyle.None;
            _privacy.style.display = picture.HasAdOptions || _policy.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            bool hasBoth = picture.HasAdOptions && _policy.HasValue;
            _privacy.EnableInClassList(StyleNames.SettingsDouble, hasBoth);
            _privacy.EnableInClassList(StyleNames.SettingsSingle, !hasBoth);

            bool isOnline = picture.Code.TryGet(out string? code);
            _code.text = isOnline ? code : string.Empty;
            DisplayStyle online = isOnline ? DisplayStyle.Flex : DisplayStyle.None;
            _onlineData.style.display = online;
            _account.style.display = online;
        }

        /// <summary>Puts these into their order: two by two the deletion comes before what is about privacy, and so stands beside the languages.</summary>
        private void StandInOrder(bool isTwoByTwo)
        {
            _singles.Clear();
            if (_languages.TryGet(out VisualElement? languages))
            {
                _singles.Add(languages);
            }

            if (isTwoByTwo && _languages.HasValue)
            {
                _singles.Add(_onlineData);
                _singles.Add(_privacy);
            }
            else
            {
                _singles.Add(_privacy);
                _singles.Add(_onlineData);
            }
        }

        private static PlateButton PolicyPlate(string words, Action open)
        {
            PlateButton policy = SettingParts.Way(words, open);
            policy.AddToClassList(StyleNames.SettingsPolicy);

            return policy;
        }

        private static VisualElement SingleOf(string heading, PlateButton plate) =>
            Classed.Box(StyleNames.SettingsSingle, SettingParts.Head(heading), SettingParts.Row(plate));
    }
}
