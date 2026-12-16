using UnityEngine;

/// <summary>
/// Spawns the second local player when needed and switches between a shared
/// camera and a horizontal split screen as the players move apart.
/// </summary>
[RequireComponent(typeof(Camera))]
public class SplitScreenCameraController : MonoBehaviour
{
    [Header("Player setup")]
    [SerializeField] private GameObject player2Prefab;
    [SerializeField] private Vector3 player2SpawnOffset = new Vector3(1.5f, 0f, 0f);

    [Header("Split screen")]
    [SerializeField, Min(1f)] private float splitDistance = 14f;
    [SerializeField, Min(0f)] private float mergeDistance = 10f;
    [SerializeField, Min(0.1f)] private float splitOrthographicSize = 6.5f;

    [Header("Camera follow")]
    [SerializeField, Min(0f)] private float followSmoothTime = 0.15f;
    [SerializeField] private float verticalOffset = 1f;

    private Camera primaryCamera;
    private Camera splitCamera;
    private Player playerOne;
    private Player playerTwo;
    private float sharedOrthographicSize;
    private Vector3 primaryFollowVelocity;
    private Vector3 splitFollowVelocity;
    private bool isSplit;

    private void Awake()
    {
        primaryCamera = GetComponent<Camera>();
        sharedOrthographicSize = primaryCamera.orthographicSize;
    }

    private void Start()
    {
        FindPlayers();
        SpawnPlayerTwoIfMissing();
        CreateSplitCamera();

        if (playerOne == null)
            Debug.LogWarning("SplitScreenCameraController could not find Player 1.", this);
        if (playerTwo == null)
            Debug.LogWarning("SplitScreenCameraController could not find or spawn Player 2.", this);
    }

    private void LateUpdate()
    {
        if (playerOne == null || playerTwo == null || splitCamera == null)
            return;

        float distance = Vector2.Distance(playerOne.transform.position, playerTwo.transform.position);
        if (!isSplit && distance >= splitDistance)
            SetSplitScreen(true);
        else if (isSplit && distance <= mergeDistance)
            SetSplitScreen(false);

        if (isSplit)
        {
            primaryCamera.orthographicSize = splitOrthographicSize;
            splitCamera.orthographicSize = splitOrthographicSize;
            Follow(primaryCamera.transform, playerOne.transform.position, ref primaryFollowVelocity);
            Follow(splitCamera.transform, playerTwo.transform.position, ref splitFollowVelocity);
        }
        else
        {
            primaryCamera.orthographicSize = sharedOrthographicSize;
            Vector3 midpoint = (playerOne.transform.position + playerTwo.transform.position) * 0.5f;
            Follow(primaryCamera.transform, midpoint, ref primaryFollowVelocity);
        }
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

    private void CreateSplitCamera()
    {
        GameObject cameraObject = new GameObject("Player 2 Camera");
        cameraObject.transform.SetParent(transform, true);
        splitCamera = cameraObject.AddComponent<Camera>();
        splitCamera.CopyFrom(primaryCamera);
        splitCamera.enabled = false;
        splitCamera.depth = primaryCamera.depth + 1f;
        splitCamera.clearFlags = CameraClearFlags.SolidColor;
        splitCamera.rect = new Rect(0f, 0f, 1f, 0.5f);
        cameraObject.transform.position = primaryCamera.transform.position;
        cameraObject.transform.rotation = primaryCamera.transform.rotation;
    }

    private void SetSplitScreen(bool split)
    {
        isSplit = split;
        primaryCamera.rect = split
            ? new Rect(0f, 0.5f, 1f, 0.5f)
            : new Rect(0f, 0f, 1f, 1f);
        splitCamera.rect = new Rect(0f, 0f, 1f, 0.5f);
        splitCamera.enabled = split;
    }

    private void Follow(Transform cameraTransform, Vector3 targetPosition, ref Vector3 velocity)
    {
        Vector3 target = new Vector3(
            targetPosition.x,
            targetPosition.y + verticalOffset,
            cameraTransform.position.z);

        cameraTransform.position = followSmoothTime <= 0f
            ? target
            : Vector3.SmoothDamp(cameraTransform.position, target, ref velocity, followSmoothTime);
    }
}
