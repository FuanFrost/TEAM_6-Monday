using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// The win condition of a level: collect every ShipPart. Then the player crouches up and down
/// a few times to celebrate and the win screen loads.
/// Lives on the counter in the HUD (prefab Assets/Prefabs/UI/ShipPartCounter).
/// </summary>
public class ShipPartGoal : MonoBehaviour
{
    [Tooltip("Shows collected / total.")]
    [SerializeField] private TMP_Text counter;

    [Header("Celebration")]
    [Tooltip("How many times the player ducks.")]
    [SerializeField] private int crouches = 4;

    [Tooltip("Seconds down, and seconds up.")]
    [SerializeField] private float crouchTime = 0.12f;

    [Tooltip("Pause after the last one, before changing scene.")]
    [SerializeField] private float delayBeforeWin = 0.4f;

    [SerializeField] private string winSceneName = "YouWinScene";

    private int total;
    private int collected;

    // Count the pieces placed in the level, so adding one needs no other change.
    private void Start()
    {
        total = FindObjectsByType<ShipPart>(FindObjectsSortMode.None).Length;
        ShowCount();
    }

    public void Collect()
    {
        collected++;
        ShowCount();

        if (collected == total)
            StartCoroutine(Celebrate());
    }

    private void ShowCount() => counter.text = collected + " / " + total;

    private IEnumerator Celebrate()
    {
        // No pausing during the celebration.
        BattlePauseMenuController pause = FindFirstObjectByType<BattlePauseMenuController>();
        if (pause != null)
            pause.CanPause = false;

        PlayerController2D player = FindFirstObjectByType<PlayerController2D>();
        if (player != null)
        {
            // Take the controls away and stand still.
            player.UseScriptedInput = true;
            player.SetScriptedInput(Vector2.zero, false);

            // Crouching only works on the floor, so wait for the landing (not forever).
            for (float wait = 0f; !player.IsGrounded && wait < 3f; wait += Time.deltaTime)
                yield return null;

            // The closing conversation, if this level has a story.
            LevelStory story = FindFirstObjectByType<LevelStory>();
            if (story != null)
                yield return story.PlayEnding();

            for (int i = 0; i < crouches; i++)
            {
                player.SetScriptedInput(Vector2.zero, true);
                yield return new WaitForSeconds(crouchTime);
                player.SetScriptedInput(Vector2.zero, false);
                yield return new WaitForSeconds(crouchTime);
            }
        }

        yield return new WaitForSeconds(delayBeforeWin);
        UnityEngine.SceneManagement.SceneManager.LoadScene(winSceneName);
    }
}
