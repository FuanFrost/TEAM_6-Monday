using System.Collections.Generic;

namespace CookingGame
{
    /// <summary>Carry rules: plates rest on counters, a held plate is a tray, the trash empties hands.</summary>
    public sealed partial class KitchenRound
    {
        /// <summary>Two-player mode: a second plate rests at this spot and each cook holds their own items.</summary>
        public void ConfigureCoop(float plateX, float plateY)
        {
            plateTarget = 2;
            secondPlateSpawnX = plateX;
            secondPlateSpawnY = plateY;
            worldItems.Add(new WorldItem(new PlateItem("plate-" + (++nextPlateId)), plateX, plateY));
            PublishSnapshot();
        }

        private readonly List<(float x, float y)> counters = new List<(float x, float y)>();
        private bool heldPlateCollects;
        private string trashId;
        private float secondPlateSpawnX, secondPlateSpawnY;

        /// <summary>Counter distance below which a plate counts as occupying the counter, in world units.</summary>
        private const float CounterOccupiedRadius = 0.45f;

        /// <summary>Optional carry setup from the scene. Without it the round behaves as before (plate on the floor, no trash).</summary>
        public void ConfigureCarry(bool plateCollectsFromCrates, IEnumerable<(float x, float y)> counterPositions, string trashTargetId)
        {
            heldPlateCollects = plateCollectsFromCrates;
            counters.Clear();
            if (counterPositions != null) counters.AddRange(counterPositions);
            trashId = string.IsNullOrWhiteSpace(trashTargetId) ? null : trashTargetId;
            PublishSnapshot();
        }

        public bool HasCounters => counters.Count > 0;

        /// <summary>Nearest counter within <paramref name="reach"/> of the point that holds no plate. False when none qualifies.</summary>
        public bool TryFindFreeCounter(float fromX, float fromY, float reach, out float x, out float y)
        {
            x = y = 0f;
            float best = reach * reach;
            bool found = false;
            foreach (var counter in counters)
            {
                if (IsCounterOccupied(counter)) continue;
                float dx = counter.x - fromX, dy = counter.y - fromY;
                float d = dx * dx + dy * dy;
                if (d > best) continue;
                best = d; x = counter.x; y = counter.y; found = true;
            }
            return found;
        }

        private bool IsTrash(string targetId) => trashId != null && targetId == trashId;

        private bool PlateHasRoom(PlateItem plate) =>
            !(plate.Contents is AssemblyPlateContents assembly) || assembly.Ingredients.Count < plateCapacity;

        private bool IsCounterOccupied((float x, float y) counter)
        {
            foreach (var world in worldItems)
            {
                float dx = world.X - counter.x, dy = world.Y - counter.y;
                if (dx * dx + dy * dy < CounterOccupiedRadius * CounterOccupiedRadius) return true;
            }
            return false;
        }

        /// <summary>Where a new plate appears: the first free counter, otherwise the configured spawn point.</summary>
        private (float x, float y) FreeCounterOrSpawn()
        {
            if (secondaryService != null)
            {
                float originX = actor == 1 ? secondPlateSpawnX : plateSpawnX;
                float originY = actor == 1 ? secondPlateSpawnY : plateSpawnY;
                if (TryFindFreeCounter(originX, originY, float.MaxValue, out float x, out float y)) return (x, y);
            }
            foreach (var counter in counters)
                if (!IsCounterOccupied(counter)) return counter;
            return (plateSpawnX, plateSpawnY);
        }
    }
}
