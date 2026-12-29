using System;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace GameFab
{
    /// <summary>The input of an operation that takes none.</summary>
    [Preserve]
    internal sealed class NoInput
    {
        [Preserve]
        public NoInput()
        {
        }
    }

    /// <summary>The title and environment that the game is connected to.</summary>
    [Preserve]
    public sealed class TitleInfo
    {
        [Preserve, JsonConstructor]
        internal TitleInfo()
        {
        }

        /// <summary>The title ID.</summary>
        [Preserve, JsonProperty("titleId", Required = Required.Always)]
        public string TitleId { get; private set; }

        /// <summary>The title's name in the GameFab console.</summary>
        [Preserve, JsonProperty("name", Required = Required.Always)]
        public string Name { get; private set; }

        /// <summary>The environment, such as <c>production</c>.</summary>
        [Preserve, JsonProperty("environment", Required = Required.Always)]
        public string Environment { get; private set; }

        /// <summary>The time on the server, in UTC. Prefer it to the device's clock, which players can change.</summary>
        [Preserve, JsonProperty("time", Required = Required.Always)]
        public DateTimeOffset ServerTime { get; private set; }
    }
}
