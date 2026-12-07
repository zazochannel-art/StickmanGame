namespace EchoRun.UI
{
    /// <summary>Time formatting for menus (allocates a string; do not call every frame).</summary>
    public static class UiTime
    {
        /// <summary>Formats seconds as "m:ss.cc", e.g. 83.456 -> "1:23.45". Negative values -> "--:--.--".</summary>
        public static string Format(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f) return "--:--.--";
            // Truncate to hundredths so a time never rounds up past the real value.
            long hundredths = (long)(seconds * 100.0 + 1e-6);
            long minutes = hundredths / 6000;
            long secs = hundredths / 100 % 60;
            long cents = hundredths % 100;
            return minutes.ToString() + ":" + secs.ToString("00") + "." + cents.ToString("00");
        }
    }
}
