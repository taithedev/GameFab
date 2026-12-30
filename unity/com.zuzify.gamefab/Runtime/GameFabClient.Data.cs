using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    // Title data, saved player data, news and events.
    public sealed partial class GameFabClient
    {
        /// <summary>Reads the title's configuration, with the overrides that are meant for this player.</summary>
        /// <param name="keys">Only these keys, or null for all of them.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public async Task<Dictionary<string, string>> GetTitleDataAsync(
            IEnumerable<string> keys = null, CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<TitleDataAnswer>(
                "Client/GetTitleData", Keys(keys, null), Repeat.Safely, cancellationToken)).Data;

        /// <summary>Reads what the game has saved for a player.</summary>
        /// <param name="keys">Only these keys, or null for all of them.</param>
        /// <param name="playerId">Another player, whose public values are read, or null for the signed-in one.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<PlayerData> GetPlayerDataAsync(
            IEnumerable<string> keys = null, string playerId = null, CancellationToken cancellationToken = default) =>
            AsPlayerAsync<PlayerData>(
                "Client/GetUserData", Keys(keys, playerId), Repeat.Safely, cancellationToken);

        /// <summary>Reads data that only the developer's servers can change.</summary>
        /// <param name="keys">Only these keys, or null for all of them.</param>
        /// <param name="playerId">Another player, whose public values are read, or null for the signed-in one.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<PlayerData> GetPlayerReadOnlyDataAsync(
            IEnumerable<string> keys = null, string playerId = null, CancellationToken cancellationToken = default) =>
            AsPlayerAsync<PlayerData>(
                "Client/GetUserReadOnlyData", Keys(keys, playerId), Repeat.Safely, cancellationToken);

        /// <summary>
        /// Saves values for the signed-in player, such as progress and settings. Keys that are not named stay as
        /// they are. Players can change what their game saves, so do not keep anything here that they must not.
        /// </summary>
        /// <param name="data">Text by key, often JSON. Null removes a key.</param>
        /// <param name="expectedDataVersion">
        /// The version that was read last, or 0 for none. If another device has saved since, the call fails with
        /// Conflict and changes nothing. Null saves in any case.
        /// </param>
        /// <param name="isPublic">
        /// True lets other players read these values, false keeps them private, and null leaves that as it is.
        /// </param>
        /// <param name="cancellationToken">Stops the call.</param>
        /// <returns>The new version.</returns>
        public async Task<int> UpdatePlayerDataAsync(
            IDictionary<string, string> data, int? expectedDataVersion = null, bool? isPublic = null,
            CancellationToken cancellationToken = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var values = new JObject();
            foreach (var pair in data) values[pair.Key] = pair.Value;
            var input = new JObject { ["data"] = values };
            if (expectedDataVersion != null) input["expectedDataVersion"] = expectedDataVersion;
            if (isPublic != null) input["permission"] = isPublic.Value ? "Public" : "Private";
            return (await AsPlayerAsync<DataWritten>(
                "Client/UpdateUserData", input, Repeat.WithKey, cancellationToken)).DataVersion;
        }

        /// <summary>Reads the news, newest first, in the player's language where there is a text in it.</summary>
        /// <param name="count">How many, 1 to 100.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public async Task<List<NewsItem>> GetTitleNewsAsync(
            int count = 10, CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<NewsAnswer>(
                "Client/GetTitleNews", new JObject { ["count"] = count }, Repeat.Safely, cancellationToken)).News;

        /// <summary>Reads the newest message of the day, or null when there is none.</summary>
        public async Task<NewsItem> GetMessageOfTheDayAsync(CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<MessageAnswer>(
                "Client/GetMessageOfTheDay", new JObject(), Repeat.Safely, cancellationToken)).Message;

        /// <summary>Gets the time on the server, which players cannot change as they can the device's clock.</summary>
        public async Task<DateTimeOffset> GetServerTimeAsync(CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<TimeAnswer>(
                "Client/GetTime", new JObject(), Repeat.Safely, cancellationToken)).Time;

        /// <summary>Writes an event of your own about the signed-in player.</summary>
        /// <param name="eventName">Such as <c>level_completed</c>.</param>
        /// <param name="body">Your own JSON, or null.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        /// <returns>The event's ID.</returns>
        public async Task<string> WritePlayerEventAsync(
            string eventName, JObject body = null, CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<EventAnswer>(
                "Client/WritePlayerEvent",
                new JObject { ["eventName"] = eventName, ["body"] = body ?? new JObject() }, Repeat.WithKey,
                cancellationToken)).EventId;

        private static JObject Keys(IEnumerable<string> keys, string playerId)
        {
            var input = new JObject();
            if (keys != null) input["keys"] = new JArray(keys.ToArray<object>());
            Set(input, "playerId", playerId);
            return input;
        }
    }
}
