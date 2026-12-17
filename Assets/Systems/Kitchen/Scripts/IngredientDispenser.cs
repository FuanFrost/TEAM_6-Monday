using System;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Connects a scene box to an ingredient definition and updates its icon and label.
    /// Collection is decided by KitchenRound; this component does not store held items.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class IngredientDispenser : MonoBehaviour
    {
        [Tooltip("ID identifying this box, not its ingredient. Each scene box needs a different ID. Duplicated active boxes receive new IDs in the editor. IDs also break exact distance ties.")]
        public string targetId;
        [Tooltip("Ingredient supplied by this box. Assigning another definition updates the icon and label. Leave Play Mode before changing it: gameplay assignments are read when the session starts.")]
        public IngredientDefinition ingredient;
        [Tooltip("Point used to measure interaction distance and position the prompt. Moving it changes where the player must stand, not where a separate item spawns. Leave empty to use the box position.")]
        public Transform pickupAnchor;
        [Header("Definition-driven artwork")]
        [Tooltip("SpriteRenderer for the food icon, not the box body. The assigned definition replaces its sprite, tint and scale automatically. Leave empty to stop updating an icon.")]
        public SpriteRenderer ingredientIcon;
        [Tooltip("Text object that displays the definition's name. Assign a different TextMesh to move the label to that object. Leave empty if this script should not update a label.")]
        public TextMesh ingredientLabel;
        public Vector2 Position => pickupAnchor != null ? (Vector2)pickupAnchor.position : (Vector2)transform.position;

        private bool validateSceneIdentity = true;

        private void OnEnable()
        {
            validateSceneIdentity = true;
            RefreshPresentation();
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(targetId))
                targetId = "dispenser-" + Guid.NewGuid().ToString("N");
            // Unity may call OnValidate off the main thread. Update handles scene and renderer work.
            validateSceneIdentity = true;
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (validateSceneIdentity && !Application.isPlaying && !UnityEditor.EditorUtility.IsPersistent(this))
            {
                validateSceneIdentity = false;
                // A duplicated prefab inherits its authored ID. Give it a fresh scene identity
                // without changing the ingredient definition or modifying the prefab asset.
                foreach (var other in FindObjectsByType<IngredientDispenser>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (other != this && other.gameObject.scene == gameObject.scene && other.targetId == targetId)
                    {
                        targetId = "dispenser-" + Guid.NewGuid().ToString("N");
                        UnityEditor.EditorUtility.SetDirty(this);
                        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                        break;
                    }
                }
            }
#endif
            // Also refresh outside Play Mode so designers can see definition changes before running.
            RefreshPresentation();
        }

        /// <summary>Refresh artwork in edit mode and at runtime; never mutates ingredient ownership.</summary>
        public void RefreshPresentation()
        {
            if (ingredientIcon != null)
            {
                var sprite = ingredient != null ? ingredient.worldSprite : null;
                var tint = ingredient != null ? ingredient.tint : Color.white;
                bool visible = sprite != null;
                // Write only changed values to avoid repeatedly marking editor objects as changed.
                if (ingredientIcon.sprite != sprite) ingredientIcon.sprite = sprite;
                if (ingredientIcon.color != tint) ingredientIcon.color = tint;
                if (ingredientIcon.enabled != visible) ingredientIcon.enabled = visible;
                if (visible)
                {
                    float extent = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                    var scale = Vector3.one * (ingredient.worldSize / Mathf.Max(0.001f, extent));
                    if (ingredientIcon.transform.localScale != scale)
                        ingredientIcon.transform.localScale = scale;
                }
            }
            if (ingredientLabel != null)
            {
                string text = ingredient != null ? ingredient.displayName : "Assign Ingredient";
                if (ingredientLabel.text != text)
                    ingredientLabel.text = text;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Position, 0.2f);
        }
    }
}
