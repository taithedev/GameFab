using System.Collections.Generic;
using GameFab;

/// <summary>Stands for one device's storage. Two clients that share it are two runs of the same game.</summary>
internal sealed class MemoryStorage : IGameFabStorage
{
    public readonly Dictionary<string, string> Values = new Dictionary<string, string>();

    public string Read(string key) => Values.TryGetValue(key, out var value) ? value : null;
    public void Write(string key, string value) => Values[key] = value;
    public void Delete(string key) => Values.Remove(key);
}
