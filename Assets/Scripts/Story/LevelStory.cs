using System.Collections;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// The story of the level.
/// Start: the ship falls from the sky and crashes, the astronaut climbs out, they talk.
/// End: they talk again (ShipPartGoal calls PlayEnding when the last part is collected).
/// Esc, B or Start skips the opening. Place the object where the ship should crash.
/// </summary>
public class LevelStory : MonoBehaviour
{
    [SerializeField] private DialogueRunner dialogue;
    [SerializeField] private string introNode = "Intro";
    [SerializeField] private string endingNode = "Ending";

    [Header("Crash")]
    [SerializeField] private SpriteRenderer ship;
    [Tooltip("Ship with the engine flame, used while falling.")]
    [SerializeField] private Sprite flyingSprite;
    [SerializeField] private Sprite wreckSprite;
    [Tooltip("Where the fall starts, measured from the crash point.")]
    [SerializeField] private Vector2 fallFrom = new Vector2(-8f, 8f);
    [SerializeField] private float fallTime = 1.6f;
    [Tooltip("How the wreck lies on the ground, in degrees.")]
    [SerializeField] private float wreckAngle = -105f;
    [SerializeField] private float shakeStrength = 0.35f;

    private PlayerController2D player;
    private BattlePauseMenuController pause;
    private Renderer[] playerRenderers;
    private float shakeTime;
    private bool skip;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController2D>();
        pause = FindFirstObjectByType<BattlePauseMenuController>();
        playerRenderers = player.GetComponentsInChildren<Renderer>();
        StartCoroutine(Intro());
    }

    private void Update()
    {
        if (InputCompat.EscapePressedThisFrame() || InputCompat.GamepadStartPressedThisFrame() ||
            InputCompat.GamepadEastPressedThisFrame())
            skip = true;
    }

    // Runs after the camera has moved, and jiggles it for a moment.
    private void LateUpdate()
    {
        if (shakeTime <= 0f || Camera.main == null)
            return;

        shakeTime -= Time.deltaTime;
        Camera.main.transform.position += (Vector3)(Random.insideUnitCircle * shakeStrength);
    }

    private IEnumerator Intro()
    {
        TakeControl();
        ShowPlayer(false);
        skip = false;

        // 1. The ship falls.
        Vector3 crash = transform.position;
        Vector3 start = crash + (Vector3)fallFrom;
        float flightAngle = Mathf.Atan2(-fallFrom.y, -fallFrom.x) * Mathf.Rad2Deg - 90f; // The sprite looks up.
        ship.sprite = flyingSprite;

        for (float t = 0f; t < fallTime && !skip; t += Time.deltaTime)
        {
            float progress = t / fallTime;
            ship.transform.position = Vector3.Lerp(start, crash, progress * progress);
            ship.transform.rotation = Quaternion.Euler(0f, 0f, flightAngle + Mathf.Sin(t * 30f) * 6f);
            yield return null;
        }

        // 2. Crash.
        ship.transform.position = crash;
        ship.transform.rotation = Quaternion.Euler(0f, 0f, wreckAngle);
        ship.sprite = wreckSprite;
        if (!skip)
        {
            shakeTime = 0.45f;
            Sfx.Play(Sound.FallOut);
            yield return new WaitForSeconds(0.7f);
        }

        // 3. The astronaut hops out of the wreck.
        ShowPlayer(true);
        Transform body = player.transform.Find("Body");
        Vector3 bodyHome = body.localPosition;
        Vector3 from = crash - player.transform.position;
        for (float t = 0f; t < 0.6f && !skip; t += Time.deltaTime)
        {
            float progress = t / 0.6f;
            Vector3 hop = Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 2f);
            body.localPosition = Vector3.Lerp(bodyHome + from, bodyHome, progress) + hop;
            yield return null;
        }
        body.localPosition = bodyHome;

        // 4. They talk.
        if (!skip)
            yield return Talk(introNode, canSkip: true);

        // Wait a frame so the button that closed the dialogue does not make the player jump.
        yield return null;
        player.UseScriptedInput = false;
        if (pause != null)
            pause.CanPause = true;
    }

    /// <summary>The closing conversation. The caller keeps control of the player afterwards.</summary>
    public IEnumerator PlayEnding()
    {
        TakeControl();
        yield return Talk(endingNode, canSkip: false);
    }

    private IEnumerator Talk(string node, bool canSkip)
    {
        dialogue.StartDialogue(node);
        yield return null;

        while (dialogue.IsDialogueRunning)
        {
            if (canSkip && skip)
            {
                dialogue.Stop();
                yield break;
            }
            yield return null;
        }
    }

    // Stop the player and block the pause menu while the story plays.
    private void TakeControl()
    {
        player.UseScriptedInput = true;
        player.SetScriptedInput(Vector2.zero, false);
        if (pause != null)
            pause.CanPause = false;
    }

    private void ShowPlayer(bool visible)
    {
        foreach (Renderer r in playerRenderers)
            r.enabled = visible;
    }
}
