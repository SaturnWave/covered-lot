using System.Runtime.CompilerServices;

// The PlayMode tests point GameRoot's save at a folder of their own (GameRoot.SaveFolderForTests).
[assembly: InternalsVisibleTo("CoveredLot.Tests.PlayMode")]

// The EditMode tests drive the lot as a player does, through the stage's scripted presses and slides.
[assembly: InternalsVisibleTo("CoveredLot.Tests.EditMode")]

// The development builds' game bot drives the screens through the virtual finger and reads them back: the screen
// host's navigator, the stage's bays, and GameRoot's save folder, which it points at a folder of its own.
[assembly: InternalsVisibleTo("CoveredLot.Bot")]
