using HarmonyLib;
using ItsStardewTime.Framework;
using StardewModdingAPI;
using StardewValley;

namespace ItsStardewTime.Patches.TimeDisplayPatches;

internal class TimeOfDayStringPatches
{
    internal static void Initialize
    (
        in Harmony harmony
    )
    {
        harmony.Patch
        (
            original: AccessTools.Method(typeof(Game1), nameof(Game1.getTimeOfDayString)),
            prefix: new HarmonyMethod(typeof(TimeOfDayStringPatches), nameof(GetTimeOfDayString_Prefix)),
            postfix: new HarmonyMethod(typeof(TimeOfDayStringPatches), nameof(GetTimeOfDayString_Postfix))
        );
    }
    
    internal static void GetTimeOfDayString_Prefix(ref int time)
    {
        if (!TimeController.Config.DisplayEveryMinute)
        {
            int hours = time / 100;
            int minutes = time % 100;
            minutes = (minutes / 10) * 10;
            time = (hours * 100) + minutes;
        }
    }

    /// <summary>
    /// Postfix for the Game1.getTimeOfDayString method.
    /// This method handles creating the display time string based on the current game time. We modify the time
    /// passed into this method with the prefix, and then we modify the string that is returned here.
    /// Use a fixed format for the 24-hour override. Otherwise, retain the game's localized format
    /// and update its minutes.
    /// </summary>
    /// <param name="time"></param>
    /// <param name="__result"></param>
    internal static void GetTimeOfDayString_Postfix(int time, ref string __result)
    {
        try
        {
            if (TimeController.Config.Use24HourFormat)
            {
                __result = LocalizedContentManager.FormatTimeString(time, "[HOURS_24_00]:[MINUTES]").ToString();
                return;
            }

            ClockHelper.Minutes.Handle(time, ref __result);
        }
        catch (Exception ex)
        {
            TimeController.Monitor.LogOnce($"Failed to format the clock text:\n{ex}", LogLevel.Error);
        }
    }
}