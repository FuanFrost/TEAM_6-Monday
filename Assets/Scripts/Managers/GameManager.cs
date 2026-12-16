using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
   public static GameManager instance;

   public Player player; 

   [Header("Fruits Management")]
   public bool fruitsHaveRandomLook;
   public int fruitsCollected;

   private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    /// <summary>Adds a fruit to player inventory</summary>
    public void AddFruit() => fruitsCollected++;
    /// <summary>Configures whether fruits should randomized their sprites</summary>
    public bool FruitsHaveRandomLook() => fruitsHaveRandomLook;
}
