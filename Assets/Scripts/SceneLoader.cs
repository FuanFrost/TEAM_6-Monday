using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Loads the scene named in the Inspector from a UI button and restores normal game time.</summary>
public class SceneLoader: MonoBehaviour 
{
    [Tooltip("Scene name to load; it must be enabled in Build Settings.")]
    [SerializeField] private string SceneToLoadName;
    /// <summary>Loads the configured scene and clears a paused time scale for the next screen.</summary>
    public void LoadScene() 
    {    
        if (SceneToLoadName!=null)
            SceneManager.LoadScene (SceneToLoadName);
        Time.timeScale = 1f;
    }
}