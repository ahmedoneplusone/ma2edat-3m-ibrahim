using System.Collections.Generic;
using UnityEngine;
using UnityEngine.CrashReportHandler;

namespace Maeda
{
    /// <summary>
    /// Context for crash and exception reports. Unity's Diagnostics service (Unity 6.2+, enabled once the project is
    /// linked to Unity Cloud) sends crashes and uncaught exceptions from players' phones to the Unity Dashboard. Each
    /// report carries the values set here: the screen, the level, the time left, coins, and the last few things the
    /// player did, so a report says where it happened and not only the stack trace.
    /// Nothing personal is attached: no names, no identifiers, no locations.
    /// </summary>
    public static class Diagnostics
    {
        const int TrailLength = 12;
        static readonly Queue<string> _trail = new Queue<string>();

        /// <summary>A named value shown on every report from now on (screen, level, version...).</summary>
        public static void Set(string key, string value)
        {
            if (!Application.isPlaying) return;
            try { CrashReportHandler.SetUserMetadata(key, value); } catch { /* reporting unavailable: ignore */ }
        }

        /// <summary>Records something the player just did; the last few ride along with any report.</summary>
        public static void Breadcrumb(string what)
        {
            if (!Application.isPlaying) return;
            _trail.Enqueue($"{Time.realtimeSinceStartup:0.0}s {what}");
            while (_trail.Count > TrailLength) _trail.Dequeue();
            Set("trail", string.Join(" | ", _trail));
        }

        /// <summary>Called once at start-up.</summary>
        public static void Start()
        {
            Set("version", Application.version);
            Set("device_memory_mb", SystemInfo.systemMemorySize.ToString());
            Set("refresh_hz", FrameRate.DisplayHz.ToString("0"));
        }
    }
}
