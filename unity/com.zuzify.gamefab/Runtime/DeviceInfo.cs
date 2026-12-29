using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GameFab
{
    /// <summary>What a sign-in says about the device. The service keeps it in the player's login history.</summary>
    internal static class DeviceInfo
    {
        internal static JObject Read() => new JObject
        {
            ["platform"] = Shorten(Application.platform.ToString(), 40),
            ["model"] = Shorten(SystemInfo.deviceModel, 100),
            ["appVersion"] = Shorten(Application.version, 40),
        };

        private static string Shorten(string text, int length) =>
            text.Length <= length ? text : text.Substring(0, length);
    }
}
