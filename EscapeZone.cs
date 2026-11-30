using UnityEngine;

/// <summary>
/// Salida de la aldea con candado de tiempo.
/// - Mientras está cerrada: color/luz roja y una barrera bloquea el paso.
/// - Al pasar 'unlockAfter' segundos: se quita la barrera y todo se pone verde.
/// - Si el zorro entra estando abierta: gana.
/// </summary>
[RequireComponent(typeof(Collider))]
public class EscapeZone : MonoBehaviour
{
    [Header("Bloqueo")]
    [Tooltip("Segundos hasta que la salida se abre")]
    public float unlockAfter = 30f;
    [Tooltip("Objeto que bloquea el paso (cerca). Se desactiva al abrir")]
    public GameObject barrier;

    [Header("Señalización")]
    [Tooltip("El Mesh Renderer que marca la zona (el propio cubo Salida)")]
    public Renderer marker;
    [Tooltip("Luz opcional que cambia de color")]
    public Light markerLight;
    public Color lockedColor = new Color(1f, 0.25f, 0.2f, 0.35f);
    public Color openColor = new Color(0.2f, 1f, 0.35f, 0.35f);
    public bool showTimerOnScreen = true;

    public bool IsOpen { get; private set; }

    float timer;
    float baseLightIntensity = 1f;
    MaterialPropertyBlock mpb;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        if (markerLight) baseLightIntensity = markerLight.intensity;
        timer = unlockAfter;
        SetOpen(unlockAfter <= 0f);
    }

    void Update()
    {
        if (IsOpen) { PulseLight(); return; }

        // El tiempo solo corre mientras se está jugando
        if (GameManager.Instance && GameManager.Instance.State != GameManager.GameState.Playing) return;

        timer -= Time.deltaTime;
        if (timer <= 0f) SetOpen(true);
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        if (barrier) barrier.SetActive(!open);

        Color c = open ? openColor : lockedColor;
        if (marker)
        {
            marker.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);   // URP
            mpb.SetColor("_Color", c);       // Built-in
            marker.SetPropertyBlock(mpb);
        }
        if (markerLight)
        {
            markerLight.color = new Color(c.r, c.g, c.b, 1f);
            markerLight.intensity = baseLightIntensity;
        }
    }

    void PulseLight()
    {
        if (markerLight)
            markerLight.intensity = baseLightIntensity * (0.7f + 0.3f * Mathf.Sin(Time.time * 5f));
    }

    void OnTriggerEnter(Collider other) => TryEscape(other);
    void OnTriggerStay(Collider other) => TryEscape(other);

    void TryEscape(Collider other)
    {
        if (!IsOpen) return;
        if (other.GetComponent<FoxController>() && GameManager.Instance)
            GameManager.Instance.FoxEscaped();
    }

    void OnGUI()
    {
        if (!showTimerOnScreen) return;
        if (GameManager.Instance && GameManager.Instance.State != GameManager.GameState.Playing) return;

        string msg = IsOpen ? "¡La salida está ABIERTA! Corre hacia la luz verde"
                            : $"La salida se abre en {Mathf.CeilToInt(timer)} s";
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        Rect r = new Rect(0, 20, Screen.width, 50);

        style.normal.textColor = Color.black;                           // sombra
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), msg, style);
        style.normal.textColor = IsOpen ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.85f, 0.4f);
        GUI.Label(r, msg, style);
    }
}