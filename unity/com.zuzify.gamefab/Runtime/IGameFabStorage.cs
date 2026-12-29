namespace GameFab
{
    /// <summary>
    /// Keeps the player's sign-in between runs of the game. Replace it to use a platform's own secure storage, such
    /// as the Keychain. Whoever can read what is kept here can sign in as the player.
    /// </summary>
    public interface IGameFabStorage
    {
        /// <summary>Reads a value, or returns null when there is none.</summary>
        string Read(string key);

        /// <summary>Saves a value at once, so that it is still there if the game crashes next.</summary>
        void Write(string key, string value);

        /// <summary>Removes a value, if there is one.</summary>
        void Delete(string key);
    }
}
