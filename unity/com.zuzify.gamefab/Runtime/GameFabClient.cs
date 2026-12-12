using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    public sealed class GameFabClient : MonoBehaviour
    {
        [SerializeField] private string baseUrl = "https://zuzify.lol";
        [SerializeField] private string titleId;
        public string PlayerId { get; private set; }
        private string session;
        public bool IsLoggedIn => !string.IsNullOrEmpty(session);
        // Save this credential in platform secure storage; do not use a public device ID.
        public static string NewDeviceSecret()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
        public void Configure(string url, string title)
        {
            baseUrl = url; titleId = title; session = null; PlayerId = null;
        }
        public void Login(string deviceSecret, Action<JToken> success, Action<string> error)
        {
            session = null; PlayerId = null;
            StartCoroutine(Request("POST", "/player/login", new JObject { ["titleId"] = titleId, ["deviceSecret"] = deviceSecret }, false, result =>
            {
                PlayerId = result.Value<string>("playerId"); session = result.Value<string>("token");
                success?.Invoke(new JObject { ["playerId"] = PlayerId });
            }, error));
        }
        public void GetCatalog(Action<JToken> success, Action<string> error) =>
            StartCoroutine(Request("GET", "/player/catalog", null, true, success, error));
        public void GetInventory(Action<JToken> success, Action<string> error) =>
            StartCoroutine(Request("GET", "/player/inventory", null, true, success, error));
        public void PurchaseItem(string itemId, Action<JToken> success, Action<string> error) =>
            StartCoroutine(Request("POST", "/player/purchase", new JObject { ["itemId"] = itemId }, true, success, error));
        public void ExecuteCloudScript(string functionName, JObject parameters, Action<JToken> success, Action<string> error) =>
            StartCoroutine(Request("POST", "/player/execute", new JObject { ["name"] = functionName, ["parameters"] = parameters ?? new JObject() }, true, success, error));
        public void Logout() { session = null; PlayerId = null; }
        private IEnumerator Request(string method, string path, JObject body, bool auth, Action<JToken> success, Action<string> error)
        {
            if (auth && !IsLoggedIn) { error?.Invoke("Log in first."); yield break; }
            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && !(uri.Scheme == "http" && uri.IsLoopback)))
            { error?.Invoke("An HTTPS base URL is required."); yield break; }
            using (var req = new UnityWebRequest(baseUrl.TrimEnd('/') + "/api" + path, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = 20;
                req.redirectLimit = 0;
                if (body != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None)));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                if (auth) req.SetRequestHeader("Authorization", "Bearer " + session);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    error?.Invoke("HTTP " + req.responseCode + ": " + req.downloadHandler.text); yield break;
                }
                JToken parsed = null;
                try { parsed = JToken.Parse(req.downloadHandler.text); }
                catch (Exception) { }
                if (parsed == null) error?.Invoke("Invalid server response.");
                else success?.Invoke(parsed);
            }
        }
    }
}