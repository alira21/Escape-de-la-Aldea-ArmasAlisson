using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Caught, Escaped }

    public static GameManager Instance { get; private set; }

    public FoxController fox;
    public HunterAI[] hunters;
    public bool showDebugHud = true;
    public string menuSceneName = "Menu";

    public GameState State { get; private set; } = GameState.Playing;
    float elapsed;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (!fox) fox = FindFirstObjectByType<FoxController>();
        if (hunters == null || hunters.Length == 0)
            hunters = FindObjectsByType<HunterAI>(FindObjectsSortMode.None);
    }

    void Update()
    {
        if (State == GameState.Playing) elapsed += Time.deltaTime;
        else if (RestartPressed()) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        else if (MenuPressed()) SceneManager.LoadScene(menuSceneName);
    }

    public void FoxCaught() => EndGame(GameState.Caught);
    public void FoxEscaped() => EndGame(GameState.Escaped);

    void EndGame(GameState result)
    {
        if (State != GameState.Playing) return;
        State = result;
        if (fox) fox.canMove = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    bool MenuPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.M);
#endif
    }

    void OnGUI()
    {
        var big = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
        var small = new GUIStyle(GUI.skin.label) { fontSize = 18 };

        if (showDebugHud)
        {
            string txt = $"Tiempo: {elapsed:0.0}s";
            if (fox) txt += $"\nZorro: {(fox.IsHidden ? "ESCONDIDO" : fox.IsRunning ? "corriendo (hace ruido)" : "normal")}";
            foreach (var h in hunters) if (h) txt += $"\n{h.name}: {h.State}";
            GUI.Label(new Rect(15, 10, 500, 200), txt, small);
        }

        if (State == GameState.Caught)
            GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 120), "¡El cazador te atrapó!\nPresiona R para reintentar, M para volver al menú", big);
        else if (State == GameState.Escaped)
            GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 120), $"¡Escapaste en {elapsed:0.0}s!\nPresiona R para jugar otra vez, M para volver al menú", big);
    }
}