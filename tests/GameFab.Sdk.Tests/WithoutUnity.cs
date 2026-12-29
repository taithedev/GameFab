using System;
using System.Threading;
using System.Threading.Tasks;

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
