using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace GameFab
{
    /// <summary>Data of a player by key.</summary>
    [Preserve]
    public sealed class PlayerData
    {
        [Preserve, JsonConstructor]
        internal PlayerData()
        {
        }

        /// <summary>The values by key.</summary>
        [Preserve, JsonProperty("data", Required = Required.Always)]
        public Dictionary<string, PlayerDataValue> Data { get; private set; }

        /// <summary>Goes up with every write.</summary>
        [Preserve, JsonProperty("dataVersion", Required = Required.Always)]
        public int DataVersion { get; private set; }
    }

    /// <summary>One value of a player's data.</summary>
    [Preserve]
    public sealed class PlayerDataValue
    {
        [Preserve, JsonConstructor]
        internal PlayerDataValue()
        {
        }

        /// <summary>The text, exactly as it was saved.</summary>
        [Preserve, JsonProperty("value", Required = Required.Always)]
        public string Value { get; private set; }

        /// <summary>When it was saved.</summary>
        [Preserve, JsonProperty("lastUpdated", Required = Required.Always)]
        public DateTimeOffset LastUpdated { get; private set; }

        /// <summary><c>Private</c>, or <c>Public</c> when other players can read it.</summary>
        [Preserve, JsonProperty("permission", Required = Required.Always)]
        public string Permission { get; private set; }
    }

    /// <summary>What a write to data answers.</summary>
    [Preserve]
    internal sealed class DataWritten
    {
        [Preserve, JsonConstructor]
        internal DataWritten()
        {
        }

        [Preserve, JsonProperty("dataVersion", Required = Required.Always)]
        internal int DataVersion { get; private set; }
    }

    /// <summary>What GetTitleData answers.</summary>
    [Preserve]
    internal sealed class TitleDataAnswer
    {
        [Preserve, JsonConstructor]
        internal TitleDataAnswer()
        {
        }

        [Preserve, JsonProperty("data", Required = Required.Always)]
        internal Dictionary<string, string> Data { get; private set; }
    }

    /// <summary>News or a message from the developer.</summary>
    [Preserve]
    public sealed class NewsItem
    {
        [Preserve, JsonConstructor]
        internal NewsItem()
        {
        }

        /// <summary>The ID.</summary>
        [Preserve, JsonProperty("newsId", Required = Required.Always)]
        public string NewsId { get; private set; }

        /// <summary>When it was published.</summary>
        [Preserve, JsonProperty("timestamp", Required = Required.Always)]
        public DateTimeOffset Timestamp { get; private set; }

        /// <summary>The title.</summary>
        [Preserve, JsonProperty("title", Required = Required.Always)]
        public string Title { get; private set; }

        /// <summary>The text.</summary>
        [Preserve, JsonProperty("body", Required = Required.Always)]
        public string Body { get; private set; }

        /// <summary>The language of the title and text.</summary>
        [Preserve, JsonProperty("language", Required = Required.Always)]
        public string Language { get; private set; }
    }

    /// <summary>What GetTitleNews answers.</summary>
    [Preserve]
    internal sealed class NewsAnswer
    {
        [Preserve, JsonConstructor]
        internal NewsAnswer()
        {
        }

        [Preserve, JsonProperty("news", Required = Required.Always)]
        internal List<NewsItem> News { get; private set; }
    }

    /// <summary>What GetMessageOfTheDay answers.</summary>
    [Preserve]
    internal sealed class MessageAnswer
    {
        [Preserve, JsonConstructor]
        internal MessageAnswer()
        {
        }

        [Preserve, JsonProperty("message")]
        internal NewsItem Message { get; private set; }
    }

    /// <summary>What GetTime answers.</summary>
    [Preserve]
    internal sealed class TimeAnswer
    {
        [Preserve, JsonConstructor]
        internal TimeAnswer()
        {
        }

        [Preserve, JsonProperty("time", Required = Required.Always)]
        internal DateTimeOffset Time { get; private set; }
    }

    /// <summary>What writing an event answers.</summary>
    [Preserve]
    internal sealed class EventAnswer
    {
        [Preserve, JsonConstructor]
        internal EventAnswer()
        {
        }

        [Preserve, JsonProperty("eventId", Required = Required.Always)]
        internal string EventId { get; private set; }
    }
}
