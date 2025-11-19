using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] GameObject pausePanel;

    static bool isPaused = false;


    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2))
        {
            if (!GetIsPaused())
            {
				SceneManager.LoadScene(SceneManager.GetActiveScene().name);
			}
        }

		if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!isPaused)
            {
                Pause();
            }
            else
            {
				Continue();
			}
        }
	}



    public static bool GetIsPaused()
    {
        return isPaused;
    }

    void Pause()
    {
        isPaused = true;
        Time.timeScale = 0;
        pausePanel.SetActive(true);
    }
    void Continue()
    {
		isPaused = false;
		Time.timeScale = 1;
		pausePanel.SetActive(false);
	}
}
