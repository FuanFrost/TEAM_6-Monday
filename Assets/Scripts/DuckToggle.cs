using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI; 
public class DuckToggle : MonoBehaviour
{
    [Header("Scale Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float normalYScale = 4f;
    [SerializeField] private float toggledYScale = 2f;
    [SerializeField] private Button batButton;
    [SerializeField] private Button barkButton;

    private bool isToggled = false;
    public void ToggleSize()
    {
        if (playerTransform == null) return;
        //toggle is toggled
        isToggled = !isToggled;

        Vector3 currentScale = playerTransform.localScale;
        currentScale.y = isToggled ? toggledYScale : normalYScale;
        playerTransform.localScale = currentScale;

        batButton.interactable = !isToggled;
        barkButton.interactable = !isToggled;
    }
}
