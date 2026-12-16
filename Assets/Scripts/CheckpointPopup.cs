using System.Collections;
using TMPro;
using UnityEngine;

public class CheckpointPopup : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float lifetime = 1.2f;
    [SerializeField, Min(0f)] private float riseDistance = 0.65f;

    private TextMeshPro popupText;
    private Vector3 startPosition;
    private Color startColor;

    public static void Show(Player player)
    {
        if (player == null)
            return;

        Sfx.Play(Sound.Checkpoint);

        GameObject popupObject = new GameObject("Checkpoint Popup", typeof(RectTransform));
        popupObject.transform.position = player.transform.position + Vector3.up * 1.8f;

        RectTransform popupRect = popupObject.GetComponent<RectTransform>();
        popupRect.sizeDelta = new Vector2(4f, 1f);

        TextMeshPro text = popupObject.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        text.text = "Checkpoint!";
        text.fontSize = 24f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = new Color(1f, 0.9f, 0.25f, 1f);

        MeshRenderer popupRenderer = text.GetComponent<MeshRenderer>();
        SpriteRenderer playerRenderer = player.GetComponentInChildren<SpriteRenderer>();
        if (playerRenderer != null)
        {
            popupRenderer.sortingLayerID = playerRenderer.sortingLayerID;
            popupRenderer.sortingOrder = playerRenderer.sortingOrder + 10;
        }
        else
        {
            popupRenderer.sortingOrder = 100;
        }

        CheckpointPopup popup = popupObject.AddComponent<CheckpointPopup>();
        popup.Initialize(text);
    }

    private void Initialize(TextMeshPro text)
    {
        popupText = text;
        startPosition = transform.position;
        startColor = popupText.color;
        StartCoroutine(AnimateAndDestroy());
    }

    private IEnumerator AnimateAndDestroy()
    {
        float elapsed = 0f;
        while (elapsed < lifetime)
        {
            float progress = elapsed / lifetime;
            transform.position = startPosition + Vector3.up * (riseDistance * progress);

            Color fadedColor = startColor;
            fadedColor.a = 1f - progress;
            popupText.color = fadedColor;

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }
}
