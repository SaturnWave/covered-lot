using System.Runtime.CompilerServices;

// The PlayMode tests point GameRoot's save at a folder of their own (GameRoot.SaveFolderForTests).
[assembly: InternalsVisibleTo("CoveredLot.Tests.PlayMode")]

// The EditMode tests drive the lot as a player does, through the stage's scripted presses and slides.
[assembly: InternalsVisibleTo("CoveredLot.Tests.EditMode")]
