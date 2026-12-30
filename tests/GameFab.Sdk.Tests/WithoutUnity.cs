using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace UnityEngine.Scripting
{
    /// <summary>Tells Unity's build not to remove something. It has no effect here.</summary>
    [AttributeUsage(AttributeTargets.All)]
    internal sealed class PreserveAttribute : Attribute
    {
    }
}

namespace GameFab.Http
{
    /// <summary>Every test passes its own transport, so the default one must never be used.</summary>
    internal sealed class UnityWebRequestTransport : IGameFabTransport
    {
        public Task<GameFabHttpResponse> SendAsync(GameFabHttpRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException("Unity's networking needs Unity.");
    }
}

namespace GameFab
{
    internal static class DeviceInfo
    {
        internal static JObject Read() => new JObject { ["platform"] = "Test" };
    }

    /// <summary>Every test passes its own storage, so the default one must never be used.</summary>
    internal sealed class PlayerPrefsStorage : IGameFabStorage
    {
        public string Read(string key) => throw new NotSupportedException("PlayerPrefs needs Unity.");
        public void Write(string key, string value) => throw new NotSupportedException("PlayerPrefs needs Unity.");
        public void Delete(string key) => throw new NotSupportedException("PlayerPrefs needs Unity.");
    }
}
