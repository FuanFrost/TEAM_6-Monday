using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace CookingGame.Editor
{
    public static class CustomerLineValidation
    {
        [MenuItem("Tools/Kitchen/Validate Customer Prefabs")]
        public static void Validate()
        {
            var line = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Systems/Kitchen/Prefabs/Customer Line.prefab")
                .GetComponent<CustomerLinePresentation>();
            line.ValidateConfiguration();
            Check(line.customerPrefabs.Length == 1, "The authored line uses one customer prefab.");
            var prefab = line.customerPrefabs[0];
            var sprites = prefab.customerSprites;
            Check(sprites.Length == 10 && new HashSet<Sprite>(sprites).Count == 10, "The customer prefab owns ten distinct sprites.");

            var view = UnityEngine.Object.Instantiate(prefab);
            try
            {
                ValidatePool(view, sprites, 10);
                ValidatePool(view, new[] { sprites[0], sprites[1] }, 2);
                ValidatePool(view, new[] { sprites[0], sprites[1], sprites[0] }, 2);
                ValidatePool(view, new[] { sprites[0], sprites[0] }, 1);
                Debug.Log("Customer appearance validation passed: one prefab, ten sprites, complete configuration, no repeats within or between pools, duplicate entries, single choice and seeded reset.");
            }
            finally { UnityEngine.Object.DestroyImmediate(view.gameObject); }
        }

        private static void ValidatePool(CustomerPresentation view, Sprite[] sprites, int uniqueCount)
        {
            view.customerSprites = sprites;
            var pool = view.CreateAppearancePool(new System.Random(17));
            var independentPool = view.CreateAppearancePool(new System.Random(17));
            var sequence = new List<Sprite>();
            Sprite previous = null;
            for (int cycle = 0; cycle < 100; cycle++)
            {
                var seen = new HashSet<Sprite>();
                for (int i = 0; i < uniqueCount; i++)
                {
                    pool.ApplyTo(view);
                    var selected = view.bodyImage.sprite;
                    Check(Array.IndexOf(sprites, selected) >= 0, "Only configured sprites are selected.");
                    Check(seen.Add(selected), "No sprite repeats before the pool is exhausted.");
                    Check(uniqueCount == 1 || selected != previous, "No immediate repeat at a pool boundary.");
                    Check(view.bodyImage.preserveAspect, "Assigning artwork preserves its aspect ratio.");
                    previous = selected;
                    sequence.Add(selected);
                    independentPool.ApplyTo(view);
                    Check(view.bodyImage.sprite == selected, "Separate pools do not affect one another.");
                }
            }
            pool = view.CreateAppearancePool(new System.Random(17));
            foreach (var expected in sequence)
            {
                pool.ApplyTo(view);
                Check(view.bodyImage.sprite == expected, "A fresh pool and the same seed reproduce the sequence.");
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
