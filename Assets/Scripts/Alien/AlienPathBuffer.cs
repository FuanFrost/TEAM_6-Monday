using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers where one player has been, so the alien can replay the same path later.
/// </summary>
public class AlienPathBuffer
{
    private struct Sample
    {
        public float time;
        public Vector2 position;
        public bool flip;
    }

    private readonly List<Sample> samples = new List<Sample>(1024);
    private readonly float keepSeconds;

    public AlienPathBuffer(float keepSeconds)
    {
        this.keepSeconds = keepSeconds;
    }

    public int Count => samples.Count;

    public void Record(float time, Vector2 position, bool flip)
    {
        samples.Add(new Sample { time = time, position = position, flip = flip });

        // Drop old samples in batches so the list is not shifted every frame.
        int old = 0;
        while (old < samples.Count - 2 && samples[old].time < time - keepSeconds)
            old++;

        if (old > 64)
            samples.RemoveRange(0, old);
    }

    /// <summary>Position and facing the player had at the given time (clamped to what is known).</summary>
    public bool TryGet(float time, out Vector2 position, out bool flip)
    {
        position = default;
        flip = false;

        if (samples.Count == 0)
            return false;

        if (time <= samples[0].time)
        {
            position = samples[0].position;
            flip = samples[0].flip;
            return true;
        }

        int last = samples.Count - 1;
        if (time >= samples[last].time)
        {
            position = samples[last].position;
            flip = samples[last].flip;
            return true;
        }

        // Binary search for the sample just before the time.
        int low = 0;
        int high = last;
        while (high - low > 1)
        {
            int mid = (low + high) / 2;
            if (samples[mid].time <= time)
                low = mid;
            else
                high = mid;
        }

        Sample a = samples[low];
        Sample b = samples[high];
        float span = b.time - a.time;
        float t = span > 0.0001f ? (time - a.time) / span : 0f;

        // A big jump between two samples is a respawn: do not slide across the level.
        position = (b.position - a.position).sqrMagnitude > 100f
            ? a.position
            : Vector2.Lerp(a.position, b.position, t);
        flip = t < 0.5f ? a.flip : b.flip;
        return true;
    }
}
