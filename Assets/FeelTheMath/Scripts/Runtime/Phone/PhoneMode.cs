namespace FeelTheMath.Core
{
    /// <summary>
    /// The same lessons on an ordinary Android phone, without a headset: touch in place of the controller, and a camera that
    /// frames the lesson in place of a head that turns. Only the phone APK is built with FTM_PHONE; in the headset's APK this
    /// is off, and none of the phone code runs.
    /// </summary>
    public static class PhoneMode
    {
        /// <summary>Set before the app starts. The Editor's tests switch it on to check the phone version, too.</summary>
        public static bool On =
#if FTM_PHONE
            true;
#else
            false;
#endif
    }

    /// <summary>What the round stick is for in a step.</summary>
    public enum Thumbstick
    {
        /// <summary>There is no stick: fingers on the board do it all.</summary>
        None,
        /// <summary>It walks, like the left stick of a controller.</summary>
        Walk,
        /// <summary>It moves something on the board bit by bit, like the right stick.</summary>
        Adjust,
    }
}
