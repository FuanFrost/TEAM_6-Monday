using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns the second local player when needed and keeps both players on screen.
/// Close together they share one view. Far apart the screen splits along a line
/// perpendicular to the direction between them (like the Lego games), and each half
/// follows its own player. Player 1 is drawn by this camera, Player 2 by a second
/// camera into a render texture that a full-screen image shows on Player 2's side.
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
    private bool initialised;
    private bool warnedMissingSetup;
    private Vector2 splitDirection = Vector2.right;
    private float dividerAlpha;

    private Vector2 mid;
    private Vector2 midVelocity;
    private Vector2 offset;
    private Vector2 offsetVelocity;

    /// <summary>True while the screen is divided.</summary>
    public bool IsSplit => isSplit;

    /// <summary>Unit vector from Player 1 to Player 2 (the divider is perpendicular to it).</summary>
    public Vector2 SplitDirection => splitDirection;

    private float SplitDistance => settings != null ? settings.splitDistance : splitDistance;
    private float MergeHysteresis => settings != null ? settings.mergeHysteresis : Mathf.Max(0f, splitDistance - mergeDistance);
    private float MaxScreenFraction => settings != null ? settings.maxScreenFraction : 0.8f;
    private float FollowSmoothTime => settings != null ? settings.followSmoothTime : followSmoothTime;
    private float VerticalOffset => settings != null ? settings.verticalOffset : verticalOffset;
    private float BlendDuration => settings != null ? settings.blendDuration : 0.25f;
    private float DividerWidthPixels => settings != null ? settings.dividerWidthPixels : 6f;
    private Color DividerColor => settings != null ? settings.dividerColor : Color.white;
    private float TextureScale => settings != null ? settings.renderTextureScale : 1f;

    private void Awake()
    {
        primaryCamera = GetComponent<Camera>();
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

        float threshold = ComputeThreshold();

        if (canSplit)
        {
            if (!isSplit && distance > threshold)
                SetSplit(true);
            else if (isSplit && distance < threshold - MergeHysteresis)
                SetSplit(false);
        }

        // Each camera sits on the middle point, pushed apart only once the players
        // are further than the split threshold, so the cut shows no jump.
        float halfSplit = threshold * 0.5f;
        // Without the second view there is nothing to show Player 2 in, so keep one shared camera.
        Vector2 targetOffset = canSplit
            ? splitDirection * Mathf.Max(0f, distance * 0.5f - halfSplit)
            : Vector2.zero;
        Vector2 targetMid = (p1 + p2) * 0.5f + Vector2.up * VerticalOffset;

        if (!initialised)
        {
            mid = targetMid;
            offset = targetOffset;
            initialised = true;
        }
        else
        {
            float smooth = FollowSmoothTime;
            mid = smooth <= 0f ? targetMid : Vector2.SmoothDamp(mid, targetMid, ref midVelocity, smooth);
            offset = smooth <= 0f ? targetOffset : Vector2.SmoothDamp(offset, targetOffset, ref offsetVelocity, smooth);
        }

        Vector3 cameraOnePosition = primaryCamera.transform.position;
        cameraOnePosition.x = mid.x - offset.x;
        cameraOnePosition.y = mid.y - offset.y;
        primaryCamera.transform.position = cameraOnePosition;

        if (!canSplit)
            return;

        UpdateComposite(cameraOnePosition);
    }

    private void OnDestroy()
    {
        ReleaseTexture();

        if (compositeMaterial != null)
            Destroy(compositeMaterial);
    }

    // How far apart the players can be before one would leave the shared view.
    private float ComputeThreshold()
    {
        float halfHeight;

        if (primaryCamera.orthographic)
        {
            halfHeight = primaryCamera.orthographicSize;
        }
        else
        {
            float depth = Mathf.Abs(primaryCamera.transform.position.z);
            halfHeight = depth * Mathf.Tan(primaryCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        float halfWidth = halfHeight * primaryCamera.aspect;

        // Distance from the screen centre to the border, measured along the divider normal.
        float along = float.MaxValue;
        if (Mathf.Abs(splitDirection.x) > 0.0001f)
            along = Mathf.Min(along, halfWidth / Mathf.Abs(splitDirection.x));
        if (Mathf.Abs(splitDirection.y) > 0.0001f)
            along = Mathf.Min(along, halfHeight / Mathf.Abs(splitDirection.y));

        return Mathf.Min(SplitDistance, 2f * along * MaxScreenFraction);
    }

    private void SetSplit(bool split)
    {
        isSplit = split;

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

        player2Camera.transform.position = new Vector3(
            mid.x + offset.x,
            mid.y + offset.y,
            cameraOnePosition.z);

        // Normal in screen space: a unit of world distance is the same number of pixels on both axes.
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
