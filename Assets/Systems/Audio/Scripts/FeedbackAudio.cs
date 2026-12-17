using System;
using Ami.BroAudio;
using UnityEngine;

namespace GameAudio
{
    /// <summary>The only playback adapter used by optional gameplay feedback observers.</summary>
    internal static class FeedbackAudio
    {
        public static void Play(SoundID sound)
        {
            // Audio configuration/manager failures must not abort a gameplay command
            // via a synchronous event subscriber.
            try
            {
                if (sound.IsValid()) BroAudio.Play(sound);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
