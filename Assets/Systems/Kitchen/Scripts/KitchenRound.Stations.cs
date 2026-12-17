using System.Collections.Generic;

namespace CookingGame
{
    /// <summary>Setup for one cooking station: which ingredient goes in, what comes out and how long it takes.</summary>
    public sealed class StationConfig
    {
        public string TargetId { get; }
        public string InputIngredientId { get; }
        public string OutputIngredientId { get; }
        public float CookSeconds { get; }

        public StationConfig(string targetId, string inputIngredientId, string outputIngredientId, float cookSeconds)
        {
            TargetId = targetId;
            InputIngredientId = inputIngredientId;
            OutputIngredientId = outputIngredientId;
            CookSeconds = cookSeconds;
        }
    }

    /// <summary>Read-only station state for presentation.</summary>
    public sealed class StationInfo
    {
        public string TargetId { get; }
        /// <summary>Ingredient currently cooking or done (the output once done); null when empty.</summary>
        public string IngredientId { get; }
        /// <summary>0 to 1 while cooking, 1 when done.</summary>
        public float Progress { get; }
        public bool Done { get; }
        public bool Empty => IngredientId == null;

        internal StationInfo(string targetId, string ingredientId, float progress, bool done)
        {
            TargetId = targetId;
            IngredientId = ingredientId;
            Progress = progress;
            Done = done;
        }
    }

    /// <summary>Station rules: put a raw ingredient in, wait for the timer, take the cooked one out.</summary>
    public sealed partial class KitchenRound
    {
        private sealed class StationState
        {
            public StationConfig Config;
            public bool Occupied;
            public double Elapsed;
            public bool Done => Occupied && Elapsed >= Config.CookSeconds;
        }

        private readonly Dictionary<string, StationState> stations = new Dictionary<string, StationState>();

        /// <summary>Registers cooking stations. Call once after construction.</summary>
        public void ConfigureStations(IEnumerable<StationConfig> configs)
        {
            stations.Clear();
            if (configs != null)
                foreach (var config in configs) stations[config.TargetId] = new StationState { Config = config };
            PublishSnapshot();
        }

        private bool IsStation(string targetId) => stations.ContainsKey(targetId);

        private bool PreviewStation(string targetId)
        {
            var station = stations[targetId];
            if (!station.Occupied)
                return heldItem is IngredientItem ingredient && ingredient.IngredientId == station.Config.InputIngredientId;
            if (!station.Done) return false;
            return heldItem == null || (heldItem is PlateItem plate && PlateHasRoom(plate));
        }

        private bool InteractStation(string targetId)
        {
            var station = stations[targetId];
            if (!station.Occupied)
            {
                heldItem = null;
                station.Occupied = true;
                station.Elapsed = 0;
            }
            else
            {
                var cooked = new IngredientItem("item-" + (++nextItemId), station.Config.OutputIngredientId);
                if (heldItem is PlateItem plate)
                {
                    var onPlate = new List<IngredientItem>();
                    if (plate.Contents is AssemblyPlateContents existing) onPlate.AddRange(existing.Ingredients);
                    onPlate.Add(cooked);
                    heldItem = PlateItem.CreateWithAssembly(plate.InstanceId, onPlate);
                }
                else
                    heldItem = cooked;
                station.Occupied = false;
                station.Elapsed = 0;
            }
            PublishSnapshot();
            return true;
        }

        private void AdvanceStations(double seconds)
        {
            foreach (var station in stations.Values)
                if (station.Occupied && !station.Done) station.Elapsed = System.Math.Min(station.Config.CookSeconds, station.Elapsed + seconds);
        }

        private List<StationInfo> BuildStationInfos()
        {
            var infos = new List<StationInfo>(stations.Count);
            foreach (var station in stations.Values)
            {
                bool done = station.Done;
                string id = !station.Occupied ? null : done ? station.Config.OutputIngredientId : station.Config.InputIngredientId;
                float progress = !station.Occupied ? 0f : (float)System.Math.Min(1.0, station.Elapsed / System.Math.Max(0.01, station.Config.CookSeconds));
                infos.Add(new StationInfo(station.Config.TargetId, id, progress, done));
            }
            return infos;
        }
    }
}
