using System;
using UnityEngine;

namespace Alterverse.Multiplayer
{
    /// <summary>
    /// Central switch between Phone-Hosted + Seamless Bot Matchmaking mode (default) and
    /// Edgegap Dedicated Online Server mode.
    ///
    /// To reactivate the dedicated Edgegap online server & Ranked mode later:
    ///   1. Flip <see cref="DefaultDedicatedServerEnabled"/> to <c>true</c>, OR
    ///   2. Place a JSON TextAsset at <c>Assets/Alterverse/Resources/OnlineServerMode.json</c>
    ///      containing <c>{ "dedicatedServerEnabled": true }</c>.
    ///
    /// All Edgegap, dedicated server, and Ranked scripts remain intact and wired behind this flag.
    /// </summary>
    public static class OnlineServerMode
    {
        public const bool DefaultDedicatedServerEnabled = false;
        private const string ResourcePath = "OnlineServerMode";

        [Serializable]
        private sealed class ConfigData
        {
            public bool dedicatedServerEnabled = DefaultDedicatedServerEnabled;
        }

        private static bool loaded;
        private static bool dedicatedServerEnabled = DefaultDedicatedServerEnabled;

        public static bool DedicatedServerEnabled
        {
            get
            {
                if (!loaded) Load();
                return dedicatedServerEnabled;
            }
        }

        public static bool PhoneHostMode => !DedicatedServerEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            loaded = false;
            dedicatedServerEnabled = DefaultDedicatedServerEnabled;
        }

        private static void Load()
        {
            loaded = true;
            dedicatedServerEnabled = DefaultDedicatedServerEnabled;
            TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return;
            try
            {
                ConfigData parsed = JsonUtility.FromJson<ConfigData>(asset.text);
                if (parsed != null)
                    dedicatedServerEnabled = parsed.dedicatedServerEnabled;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("DIMENSIONS FRONT: could not parse OnlineServerMode.json: " + ex.Message);
            }
        }
    }
}
