using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns the second local player when needed and keeps both players on screen.
/// As they move apart the shared camera zooms out as far as it can. Past that, the screen
/// splits along a line perpendicular to the direction between them, and each half follows its
/// own player while zooming back in gradually. Player 1 is drawn by this camera, Player 2 by a
/// second camera into a render texture that a full-screen image shows on Player 2's side.
/// </summary>
[RequireComponent(typeof(Camera))]
public class SplitScreenCameraController : MonoBehaviour
{
    [Header("Player setup")]
    [SerializeField] private GameObject player2Prefab;
    [SerializeField] private Vector3 player2SpawnOffset = new Vector3(1.5f, 0f, 0f);

    [Header("Legacy (used only when Settings is empty)")]
    [SerializeField, Min(1f)] private float splitDistance = 14f;
    [SerializeField, Min(0f)] private float mergeDistance = 10f;
    [SerializeField, Min(0.1f)] private float splitOrthographicSize = 6.5f;

    [Header("Camera follow (used only when Settings is empty)")]
    [SerializeField, Min(0f)] private float followSmoothTime = 0.15f;
    [SerializeField] private float verticalOffset = 1f;

    [Header("Angled split")]
    [SerializeField] private SplitScreenSettings settings;
    [Tooltip("Second camera. Must be disabled, with no AudioListener.")]
    [SerializeField] private Camera player2Camera;
    [Tooltip("Full-screen RawImage with the SplitScreenComposite material.")]
    [SerializeField] private RawImage compositeImage;

    private static readonly int SplitDirId = Shader.PropertyToID("_SplitDir");
    private static readonly int ScreenSizeId = Shader.PropertyToID("_ScreenSizePx");
    private static readonly int DividerWidthId = Shader.PropertyToID("_DividerWidth");
    private static readonly int DividerColorId = Shader.PropertyToID("_DividerColor");
    private static readonly int DividerAlphaId = Shader.PropertyToID("_DividerAlpha");

    private Camera primaryCamera;
    private Player playerOne;
    private Player playerTwo;

    private RenderTexture player2Texture;
    private Material compositeMaterial;
    private int textureWidth;
    private int textureHeight;

    private bool isSplit;
    private bool merging;
    private bool initialised;
    private bool warnedMissingSetup;
    private Vector2 splitDirection = Vector2.right;
    private float dividerAlpha;

    private float baseDepth = 10f;
    private float baseOrthographicSize = 5f;
    private float depth = 10f;
    private float depthVelocity;

    // Extra zoom-out per half while its player is close to a ledge (1 = none).
    private float ledgeZoomOne = 1f;
    private float ledgeZoomTwo = 1f;
    private float ledgeVelocityOne;
    private float ledgeVelocityTwo;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    private ContactFilter2D groundFilter;

    // Question split: the screen is held split while a question is open, then eased back together.
    private bool wasForcedSplit;
    private bool releasingFromQuestion;

    private Vector2 mid;
    private Vector2 midVelocity;
    private Vector2 offset;
    private Vector2 offsetVelocity;

    public static SplitScreenCameraController Instance { get; private set; }

    /// <summary>True while the screen is divided.</summary>
    public bool IsSplit => isSplit;

    /// <summary>Unit vector from Player 1 to Player 2 (the divider is perpendicular to it).</summary>
    public Vector2 SplitDirection => splitDirection;

    /// <summary>Current camera distance divided by its normal distance (1 = normal zoom).</summary>
    public float ZoomFactor => depth / baseDepth;

    private float MaxZoomOut => settings != null ? settings.maxZoomOut : 2f;
    private float MergeHysteresis => settings != null ? settings.mergeHysteresis : Mathf.Max(0f, splitDistance - mergeDistance);
    private float MaxScreenFraction => settings != null ? settings.maxScreenFraction : 0.8f;
    private float FollowSmoothTime => settings != null ? settings.followSmoothTime : followSmoothTime;
    private float VerticalOffset => settings != null ? settings.verticalOffset : verticalOffset;
    private float ZoomOutSmoothTime => settings != null ? settings.zoomOutSmoothTime : 0.25f;
    private float ZoomInSmoothTime => settings != null ? settings.zoomInSmoothTime : 0.9f;
    private float BlendDuration => settings != null ? settings.blendDuration : 0.25f;
    private float DividerWidthPixels => settings != null ? settings.dividerWidthPixels : 6f;
    private Color DividerColor => settings != null ? settings.dividerColor : Color.white;
    private float TextureScale => settings != null ? settings.renderTextureScale : 1f;

    private void Awake()
    {
        Instance = this;
        primaryCamera = GetComponent<Camera>();
        baseDepth = Mathf.Max(0.1f, Mathf.Abs(primaryCamera.transform.position.z));
        baseOrthographicSize = primaryCamera.orthographicSize;
        depth = baseDepth;
    }

    private void Start()
    {
        FindPlayers();
        SpawnPlayerTwoIfMissing();
        SetUpSplitView();

        if (playerOne == null)
            Debug.LogWarning("SplitScreenCameraController could not find Player 1.", this);
        if (playerTwo == null)
            Debug.LogWarning("SplitScreenCameraController could not find or spawn Player 2.", this);
    }

    private void LateUpdate()
    {
        if (playerOne == null || playerTwo == null)
            return;

        Vector2 p1 = playerOne.transform.position;
        Vector2 p2 = playerTwo.transform.position;
        Vector2 between = p2 - p1;
        float distance = between.magnitude;

        if (distance > 0.01f)
            splitDirection = between / distance;

        bool canSplit = player2Camera != null && compositeImage != null && compositeMaterial != null;

        if (!canSplit && !warnedMissingSetup)
        {
            warnedMissingSetup = true;
            Debug.LogWarning("SplitScreenCameraController: assign Player 2 Camera and Composite Image to enable the split. Using one shared view.", this);
        }

        float maxDepth = baseDepth * MaxZoomOut;
        float neededDepth = DepthToFit(distance);

        bool forceSplit = canSplit && QuestionSplitWanted();

        if (wasForcedSplit && !forceSplit && isSplit)
            releasingFromQuestion = true;

        wasForcedSplit = forceSplit;

        UpdateSplitState(canSplit, distance, neededDepth, maxDepth, forceSplit);

        // Zoom: out to fit both players while shared; back in gradually once split.
        float targetDepth;
        if (isSplit && !merging)
            targetDepth = baseDepth;
        else
            targetDepth = Mathf.Clamp(neededDepth, baseDepth, maxDepth);

        float smooth = targetDepth < depth ? ZoomInSmoothTime : ZoomOutSmoothTime;

        if (!initialised)
            depth = targetDepth;
        else
            depth = Mathf.SmoothDamp(depth, targetDepth, ref depthVelocity, smooth, float.MaxValue, Time.deltaTime);

        // Each camera sits on the middle point, pushed apart only by the part the current zoom
        // cannot cover, so zooming in after the split slides each half toward its own player.
        float coveredDistance = DistanceCovered(depth);
        Vector2 targetOffset = canSplit && isSplit
            ? splitDirection * Mathf.Max(0f, distance * 0.5f - coveredDistance * 0.5f)
            : Vector2.zero;

        if (forceSplit && isSplit)
        {
            // Each player sits in the middle of their own half, even when they are close together.
            float along = coveredDistance / (2f * MaxScreenFraction);
            targetOffset = splitDirection * ((distance - along) * 0.5f);
        }
        Vector2 targetMid = (p1 + p2) * 0.5f + Vector2.up * VerticalOffset;

        if (!initialised)
        {
            mid = targetMid;
            offset = targetOffset;
            initialised = true;
        }
        else
        {
            float follow = FollowSmoothTime;

            if (forceSplit)
                follow = settings != null ? settings.questionSplitSmoothTime : 0.45f;
            else if (releasingFromQuestion)
            {
                follow = settings != null ? settings.questionMergeSmoothTime : 0.75f;

                if ((offset - targetOffset).sqrMagnitude < 0.01f)
                    releasingFromQuestion = false;
            }

            mid = follow <= 0f ? targetMid : Vector2.SmoothDamp(mid, targetMid, ref midVelocity, follow);
            offset = follow <= 0f ? targetOffset : Vector2.SmoothDamp(offset, targetOffset, ref offsetVelocity, follow);
        }

        UpdateLedgeZoom(canSplit && isSplit);

        float depthOne = depth * ledgeZoomOne;
        ApplyDepth(primaryCamera, depthOne);
        Vector3 cameraOnePosition = primaryCamera.transform.position;
        cameraOnePosition.x = mid.x - offset.x;
        cameraOnePosition.y = mid.y - offset.y;
        cameraOnePosition.z = -depthOne;
        primaryCamera.transform.position = cameraOnePosition;

        if (!canSplit)
            return;

        UpdateComposite(cameraOnePosition);
    }

    // Each half pulls back a little as its player nears a ledge, so the drop is easier to see.
    private void UpdateLedgeZoom(bool active)
    {
        float targetOne = 1f;
        float targetTwo = 1f;

        if (active && settings != null && settings.ledgeZoomEnabled)
        {
            float extra = settings.ledgeZoomOut - 1f;
            targetOne = 1f + extra * LedgeProximity(playerOne);
            targetTwo = 1f + extra * LedgeProximity(playerTwo);
        }

        float smooth = settings != null ? settings.ledgeZoomSmoothTime : 0.35f;
        ledgeZoomOne = Mathf.SmoothDamp(ledgeZoomOne, targetOne, ref ledgeVelocityOne, smooth, float.MaxValue, Time.deltaTime);
        ledgeZoomTwo = Mathf.SmoothDamp(ledgeZoomTwo, targetTwo, ref ledgeVelocityTwo, smooth, float.MaxValue, Time.deltaTime);
    }

    // 0 = solid ground all around, 1 = at a ledge or with nothing below.
    private float LedgeProximity(Player player)
    {
        if (player == null)
            return 0f;

        Collider2D body = player.GetComponentInChildren<Collider2D>();
        Vector2 feet = body != null
            ? new Vector2(body.bounds.center.x, body.bounds.min.y + 0.05f)
            : (Vector2)player.transform.position;

        float drop = settings.ledgeDropDepth;

        // Nothing below at all (jumping off an edge, falling): the strongest zoom out.
        if (!HasGround(feet, drop))
            return 1f;

        float probe = settings.ledgeProbeDistance;
        const int steps = 4;
        float nearest = float.MaxValue;

        for (int i = 1; i <= steps; i++)
        {
            float distance = probe * i / steps;

            if (!HasGround(feet + Vector2.right * distance, drop) || !HasGround(feet + Vector2.left * distance, drop))
            {
                nearest = distance;
                break;
            }
        }

        return nearest == float.MaxValue ? 0f : 1f - Mathf.Clamp01((nearest - 0.01f) / probe);
    }

    private bool HasGround(Vector2 origin, float maxDrop)
    {
        // Ignore triggers (pickups, traps) and the players themselves.
        groundFilter.useTriggers = false;

        int count = Physics2D.Raycast(origin, Vector2.down, groundFilter, groundHits, maxDrop);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = groundHits[i].collider;

            if (hit != null && hit.GetComponentInParent<Player>() == null)
                return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        ReleaseTexture();

        if (compositeMaterial != null)
            Destroy(compositeMaterial);
    }

    private bool QuestionSplitWanted()
    {
        if (settings == null || !settings.splitOnQuestion)
            return false;

        foreach (QuestionPickup open in QuestionPickup.OpenQuestions)
        {
            Player answering = open.AnsweringPlayer;

            if (answering != null && (answering == playerOne || answering == playerTwo))
                return true;
        }

        return false;
    }

    /// <summary>Where a player is on screen (0-1) while the screen is split. False when it is not split.</summary>
    public bool TryGetViewportPosition(Player player, out Vector2 viewport)
    {
        viewport = new Vector2(0.5f, 0.5f);

        if (!isSplit || player == null)
            return false;

        Camera cam = player == playerTwo ? player2Camera : primaryCamera;

        if (cam == null)
            return false;

        Vector3 point = cam.WorldToViewportPoint(player.transform.position);
        viewport = new Vector2(point.x, point.y);
        return true;
    }

    // Half the divider's thickness plus a little air, in canvas units.
    private float DividerMargin(Vector2 canvasSize)
    {
        float pixelsToCanvas = Screen.width > 0 ? canvasSize.x / Screen.width : 1f;
        return (DividerWidthPixels * 0.5f + 8f) * pixelsToCanvas;
    }

    /// <summary>Largest scale (up to 1) at which a panel of this size fits entirely in one half of the split screen.</summary>
    public float FitScaleForHalf(Vector2 panelSize, Vector2 canvasSize)
    {
        float ax = Mathf.Abs(splitDirection.x);
        float ay = Mathf.Abs(splitDirection.y);
        float px = panelSize.x * 0.5f;
        float py = panelSize.y * 0.5f;

        // A panel fits in a half when all four corners are on one side of the divider: the half's
        // reach along the divider's normal must cover the panel's own reach along it, twice over.
        float reach = ax * canvasSize.x * 0.5f + ay * canvasSize.y * 0.5f - DividerMargin(canvasSize);
        float need = 2f * (ax * px + ay * py);
        float fit = need > 0.01f ? reach / need : 1f;

        // And it still has to fit in the screen itself.
        if (px > 0.01f) fit = Mathf.Min(fit, canvasSize.x * 0.5f / px);
        if (py > 0.01f) fit = Mathf.Min(fit, canvasSize.y * 0.5f / py);

        return Mathf.Clamp(fit * 0.97f, 0.2f, 1f);
    }

    /// <summary>
    /// Moves a panel (centre and half size in canvas units, centred on the canvas) so it stays on this
    /// player's side of the divider and inside the screen. Falls back to the desired spot when not split.
    /// </summary>
    public Vector2 PlacePanelInHalf(Player player, Vector2 desired, Vector2 halfSize, Vector2 canvasSize)
    {
        if (!isSplit)
            return desired;

        float side = player == playerTwo ? 1f : -1f;
        Vector2 normal = splitDirection * side;
        float need = DividerMargin(canvasSize) + Mathf.Abs(splitDirection.x) * halfSize.x + Mathf.Abs(splitDirection.y) * halfSize.y;
        Vector2 limit = canvasSize * 0.5f - halfSize;
        limit = new Vector2(Mathf.Max(0f, limit.x), Mathf.Max(0f, limit.y));

        Vector2 position = desired;

        // Push off the divider, then back into the screen; a few rounds settle both limits.
        for (int i = 0; i < 4; i++)
        {
            float along = Vector2.Dot(position, normal);

            if (along < need)
                position += normal * (need - along);

            position.x = Mathf.Clamp(position.x, -limit.x, limit.x);
            position.y = Mathf.Clamp(position.y, -limit.y, limit.y);
        }

        return position;
    }

    private void UpdateSplitState(bool canSplit, float distance, float neededDepth, float maxDepth, bool forceSplit)
    {
        if (!canSplit)
            return;

        if (forceSplit)
        {
            if (!isSplit)
                SetSplit(true);

            merging = false;
            return;
        }

        if (!isSplit)
        {
            // Zoomed out as far as possible and still not enough: split.
            // The camera must also have actually reached its widest view, so it never splits early.
            if (neededDepth > maxDepth && depth >= maxDepth - 0.1f)
                SetSplit(true);

            return;
        }

        float coveredAtMax = DistanceCovered(maxDepth);

        if (!merging && distance < coveredAtMax - MergeHysteresis)
            merging = true;
        else if (merging && distance > coveredAtMax)
            merging = false;

        // The merge finishes once the zoom has caught up and the halves have come together.
        if (merging && offset.sqrMagnitude < 0.0025f && depth >= Mathf.Clamp(neededDepth, baseDepth, maxDepth) - 0.05f)
            SetSplit(false);
    }

    // Largest distance between the players that fits on screen at this camera distance.
    private float DistanceCovered(float atDepth)
    {
        float halfHeight;

        if (primaryCamera.orthographic)
            halfHeight = baseOrthographicSize * atDepth / baseDepth;
        else
            halfHeight = atDepth * Mathf.Tan(primaryCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);

        float halfWidth = halfHeight * primaryCamera.aspect;

        // Distance from the screen centre to the border, measured along the line between the players.
        float along = float.MaxValue;
        if (Mathf.Abs(splitDirection.x) > 0.0001f)
            along = Mathf.Min(along, halfWidth / Mathf.Abs(splitDirection.x));
        if (Mathf.Abs(splitDirection.y) > 0.0001f)
            along = Mathf.Min(along, halfHeight / Mathf.Abs(splitDirection.y));

        return 2f * along * MaxScreenFraction;
    }

    // Camera distance at which the players, this far apart, just fit on screen.
    private float DepthToFit(float distance)
    {
        float coveredAtBase = DistanceCovered(baseDepth);
        return coveredAtBase > 0.0001f ? baseDepth * distance / coveredAtBase : baseDepth;
    }

    private void ApplyDepth(Camera cam, float atDepth)
    {
        if (cam.orthographic)
            cam.orthographicSize = baseOrthographicSize * atDepth / baseDepth;
    }

    private void SetSplit(bool split)
    {
        isSplit = split;
        merging = false;

        if (!split)
            releasingFromQuestion = false;

        if (split)
        {
            EnsureTexture();
            player2Camera.targetTexture = player2Texture;
            player2Camera.enabled = true;
            compositeImage.texture = player2Texture;
            compositeImage.gameObject.SetActive(true);
        }
        else
        {
            player2Camera.enabled = false;
            player2Camera.targetTexture = null;
            compositeImage.gameObject.SetActive(false);
        }
    }

    private void UpdateComposite(Vector3 cameraOnePosition)
    {
        // The fade uses real time so the divider still animates while the game is paused.
        float step = BlendDuration <= 0f ? 1f : Time.unscaledDeltaTime / BlendDuration;
        dividerAlpha = Mathf.MoveTowards(dividerAlpha, isSplit ? 1f : 0f, step);

        if (!isSplit)
            return;

        EnsureTexture();

        float depthTwo = depth * ledgeZoomTwo;
        ApplyDepth(player2Camera, depthTwo);
        player2Camera.transform.position = new Vector3(
            mid.x + offset.x,
            mid.y + offset.y,
            -depthTwo);

        compositeMaterial.SetVector(SplitDirId, new Vector4(splitDirection.x, splitDirection.y, 0f, 0f));
        compositeMaterial.SetVector(ScreenSizeId, new Vector4(Screen.width, Screen.height, 0f, 0f));
        compositeMaterial.SetFloat(DividerWidthId, DividerWidthPixels);
        compositeMaterial.SetColor(DividerColorId, DividerColor);
        compositeMaterial.SetFloat(DividerAlphaId, dividerAlpha);
    }

    private void SetUpSplitView()
    {
        if (player2Camera == null || compositeImage == null)
            return;

        // Same lens as Player 1, so a world unit is the same size in both halves.
        player2Camera.CopyFrom(primaryCamera);
        player2Camera.enabled = false;
        player2Camera.targetTexture = null;

        // One material instance per run, so the asset is never changed.
        if (compositeImage.material != null)
            compositeMaterial = new Material(compositeImage.material);
        else
            return;

        compositeImage.material = compositeMaterial;
        compositeImage.gameObject.SetActive(false);

        AudioListener extraListener = player2Camera.GetComponent<AudioListener>();
        if (extraListener != null)
            extraListener.enabled = false;
    }

    private void EnsureTexture()
    {
        int width = Mathf.Max(16, Mathf.RoundToInt(Screen.width * TextureScale));
        int height = Mathf.Max(16, Mathf.RoundToInt(Screen.height * TextureScale));

        if (player2Texture != null && width == textureWidth && height == textureHeight)
            return;

        bool wasTarget = player2Camera.targetTexture == player2Texture;

        ReleaseTexture();

        // Default format and read/write keep the colours right in a Linear project.
        player2Texture = new RenderTexture(width, height, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default)
        {
            name = "Player2View",
            useMipMap = false,
            antiAliasing = 1,
            filterMode = FilterMode.Bilinear
        };
        player2Texture.Create();

        textureWidth = width;
        textureHeight = height;

        if (wasTarget || isSplit)
            player2Camera.targetTexture = player2Texture;

        compositeImage.texture = player2Texture;
    }

    private void ReleaseTexture()
    {
        if (player2Texture == null)
            return;

        if (player2Camera != null && player2Camera.targetTexture == player2Texture)
            player2Camera.targetTexture = null;

        player2Texture.Release();
        Destroy(player2Texture);
        player2Texture = null;
    }

    private void FindPlayers()
    {
        Player[] players = FindObjectsByType<Player>(FindObjectsSortMode.None);
        foreach (Player player in players)
        {
            if (player.PlayerNumber == 1 && playerOne == null)
                playerOne = player;
            else if (player.PlayerNumber == 2 && playerTwo == null)
                playerTwo = player;
        }

        if (playerOne == null && players.Length > 0)
            playerOne = players[0];
    }

    private void SpawnPlayerTwoIfMissing()
    {
        if (playerTwo != null || player2Prefab == null)
            return;

        Vector3 spawnPosition = playerOne != null
            ? playerOne.transform.position + player2SpawnOffset
            : player2SpawnOffset;
        GameObject spawnedPlayer = Instantiate(player2Prefab, spawnPosition, Quaternion.identity);
        playerTwo = spawnedPlayer.GetComponent<Player>();
    }
}
