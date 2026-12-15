using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader: MonoBehaviour 
{
    [SerializeField] private string SceneToLoadName;
    public void LoadScene() 
    {    
        if (SceneToLoadName!=null)
            SceneManager.LoadScene (SceneToLoadName);
        Time.timeScale = 1f;
    }
}