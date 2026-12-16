using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarManager : MonoBehaviour
{
    [SerializeField] private Transform livesContainer;
    [SerializeField] private List<GameObject> lifeIcons = new List<GameObject>();

    private void Awake()
    {
        CacheIconsFromContainer();
    }

    public void Initialize(int startingLives)
    {
        CacheIconsFromContainer();
        SetLives(startingLives);
    }

    public void SetLives(int livesRemaining)
    {
        CacheIconsFromContainer();
        livesRemaining = Mathf.Clamp(livesRemaining, 0, lifeIcons.Count);

        for (int i = 0; i < lifeIcons.Count; i++)
        {
            if (lifeIcons[i] != null)
                SetIconVisible(lifeIcons[i], i < livesRemaining);
        }
    }

    private void CacheIconsFromContainer()
    {
        if (livesContainer == null)
            AutoAssignContainer();

        if (livesContainer == null)
            return;

        lifeIcons.Clear();

        Transform iconsRoot = livesContainer.Find("HealthIcons");

        if (iconsRoot == null)
            iconsRoot = livesContainer;

        for (int i = 0; i < iconsRoot.childCount; i++)
            lifeIcons.Add(iconsRoot.GetChild(i).gameObject);
    }

    private void AutoAssignContainer()
    {
        GameObject containerObject = GameObject.Find("PlayerHealthContainer");

        if (containerObject == null)
            containerObject = GameObject.Find("HealthIcons");

        if (containerObject != null)
            livesContainer = containerObject.transform;
    }

    private void SetIconVisible(GameObject iconObject, bool isVisible)
    {
        if (iconObject == null)
            return;

        Image image = iconObject.GetComponent<Image>();

        if (image != null)
            image.enabled = isVisible;

        SpriteRenderer spriteRenderer = iconObject.GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            spriteRenderer.enabled = isVisible;

        for (int i = 0; i < iconObject.transform.childCount; i++)
        {
            Transform child = iconObject.transform.GetChild(i);
            Image childImage = child.GetComponent<Image>();

            if (childImage != null)
                childImage.enabled = isVisible;

            SpriteRenderer childSprite = child.GetComponent<SpriteRenderer>();

            if (childSprite != null)
                childSprite.enabled = isVisible;
        }

        LayoutElement layoutElement = iconObject.GetComponent<LayoutElement>();

        if (layoutElement != null)
            layoutElement.ignoreLayout = !isVisible;

        iconObject.SetActive(isVisible);
    }
}
