using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú principal: Jugar, Controles y Salir.
/// Ponlo en un objeto vacío llamado "MenuManager" dentro de la escena Menu.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Nombre EXACTO de la escena del juego")]
    public string gameSceneName = "MainLevel";

    [Header("Paneles")]
    public GameObject mainPanel;       // título + botones
    public GameObject controlsPanel;   // texto de controles + botón Volver

    void Start()
    {
        // En el juego el cursor se bloquea; aquí lo mostramos
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        ShowMain();
    }

    public void Play()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void ShowControls()
    {
        if (mainPanel) mainPanel.SetActive(false);
        if (controlsPanel) controlsPanel.SetActive(true);
    }

    public void ShowMain()
    {
        if (mainPanel) mainPanel.SetActive(true);
        if (controlsPanel) controlsPanel.SetActive(false);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // en el editor, detiene el Play
#else
        Application.Quit();                                // en el juego exportado, lo cierra
#endif
    }
}