using UnityEngine;

namespace GameFab
{
    /// <summary>
    /// Keeps sign-ins in PlayerPrefs. They are not encrypted: on phones and headsets other apps cannot read them,
    /// but on computers any program of the same user can.
    /// </summary>
    public sealed class PlayerPrefsStorage : IGameFabStorage
    {
        /// <inheritdoc/>
        public string Read(string key)
        {
            var value = PlayerPrefs.GetString(key, "");
            return value.Length == 0 ? null : value;
        }

        /// <inheritdoc/>
        public void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        /// <inheritdoc/>
        public void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }
}
