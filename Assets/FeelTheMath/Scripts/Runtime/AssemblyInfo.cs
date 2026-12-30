using System.Runtime.CompilerServices;

// The screen tests look at a few parts that no other code should touch.
[assembly: InternalsVisibleTo("FeelTheMath.Tests.EditMode")]
