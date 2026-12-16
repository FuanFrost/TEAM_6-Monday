using UnityEngine;

public enum FruitType { Apple, Banana, Cherry, Kiwi, Melon, Orange, Pineapple, Strawberry }

public class Fruit : MonoBehaviour
{
    [SerializeField] private FruitType fruitType;

    private GameManager gameManager;
    private Animator anim;
    private bool collected;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        gameManager = GameManager.instance;
        SetRandomLookIfNeeded();
    }

    private void SetRandomLookIfNeeded()
    {
        if (anim == null)
            return;

        if (gameManager == null || !gameManager.FruitsHaveRandomLook())
        {
            UpdateFruitVisuals();
            return;
        }

        int randomIndex = Random.Range(0, 8);
        anim.SetFloat("fruitIndex", randomIndex);
    }

    private void UpdateFruitVisuals()
    {
        if (anim != null)
            anim.SetFloat("fruitIndex", (int)fruitType);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collected)
            return;

        Player player = collision.GetComponentInParent<Player>();
        if (player == null)
            return;

        collected = true;
        Sfx.Play(Sound.Fruit);
        gameManager?.AddFruit();
        player.SetCheckpoint(player.transform.position);
        CheckpointPopup.Show(player);
        Destroy(gameObject);
    }
}
