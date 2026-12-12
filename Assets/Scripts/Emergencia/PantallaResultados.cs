using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Al terminar el simulacro muestra los resultados encima del juego, lo pausa y permite reiniciar
// con el botón o con la tecla R. La pantalla se arma por código dentro del HUD.
public class PantallaResultados : MonoBehaviour
{
    [SerializeField] Canvas canvas;   // si se deja vacío, se usa el objeto "HUD"
    [SerializeField] Color colorExito = new Color(0.3f, 0.9f, 0.4f);
    [SerializeField] Color colorFracaso = new Color(0.95f, 0.3f, 0.3f);

    GameObject pantalla;

    void Awake()
    {
        if (canvas == null)
        {
            GameObject hud = GameObject.Find("HUD");
            if (hud != null) canvas = hud.GetComponent<Canvas>();
        }
    }

    void OnEnable()
    {
        GestorResultados.SimulacroTerminado += Mostrar;
    }

    void OnDisable()
    {
        GestorResultados.SimulacroTerminado -= Mostrar;
    }

    void Update()
    {
        if (pantalla != null && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Reiniciar();
        }
    }

    public static void Reiniciar()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Cierra el juego. En el editor de Unity, en cambio, sale del modo Play.
    public static void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public bool Visible => pantalla != null;

    void Mostrar(GestorResultados.Resultado r)
    {
        if (canvas == null || pantalla != null) return;

        // Pausa: el jugador deja de moverse (y se libera el ratón), se detienen el tiempo y los sonidos.
        var controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (controlador != null) controlador.enabled = false;
        var interaccion = FindAnyObjectByType<InteraccionJugador>();
        if (interaccion != null) interaccion.enabled = false;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Fondo oscuro que cubre toda la pantalla.
        pantalla = Crear("PantallaResultados", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        pantalla.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

        // Título.
        TextMeshProUGUI titulo = Texto("Titulo", new Vector2(0f, 330f), new Vector2(1400f, 120f), 80f);
        titulo.text = r.exito ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
        titulo.color = r.exito ? colorExito : colorFracaso;
        titulo.fontStyle = FontStyles.Bold;

        // Datos.
        string verde = ColorUtility.ToHtmlStringRGB(colorExito), rojo = ColorUtility.ToHtmlStringRGB(colorFracaso);
        var sb = new System.Text.StringBuilder();
        int minutos = Mathf.FloorToInt(r.segundosEvacuacion / 60f);
        int segundos = Mathf.FloorToInt(r.segundosEvacuacion % 60f);
        sb.AppendLine($"Tiempo de evacuación: <b>{minutos} min {segundos:00} s</b>");
        sb.AppendLine($"Personas a salvo: <b>{r.personasASalvo} de {r.personasTotal}</b>");
        sb.AppendLine($"Personas heridas salvadas: <b>{r.heridasSalvadas} de {r.heridasTotal}</b>");
        sb.AppendLine($"Jugador: <b>{(r.jugadorVivo ? "a salvo" : "no sobrevivió")}</b>");
        sb.AppendLine();
        sb.AppendLine("<b>MISIONES</b>");
        foreach (IMision m in r.misiones)
        {
            string estado = m.MisionCumplida ? $"<color=#{verde}>CUMPLIDA</color>" : $"<color=#{rojo}>NO CUMPLIDA</color>";
            string detalle = string.IsNullOrEmpty(m.DetalleMision) ? "" : $" ({m.DetalleMision})";
            sb.AppendLine($"{m.NombreMision}{detalle}: {estado}");
        }
        if (!r.exito)
        {
            sb.AppendLine();
            foreach (string motivo in r.motivosFracaso) sb.AppendLine($"<color=#{rojo}>{motivo}</color>");
        }
        TextMeshProUGUI datos = Texto("Datos", new Vector2(0f, -10f), new Vector2(1300f, 520f), 36f);
        datos.text = sb.ToString();

        // Botón para reiniciar.
        CrearBoton(pantalla.transform, "Reiniciar (R)", new Vector2(-210f, -360f), Reiniciar);
        CrearBoton(pantalla.transform, "Salir", new Vector2(210f, -360f), Salir);
    }

    // Un botón blanco con texto negro. También lo usa el menú de pausa.
    public static void CrearBoton(Transform padre, string texto, Vector2 posicion, UnityEngine.Events.UnityAction alHacerClic)
    {
        GameObject boton = Crear("Boton_" + texto, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), posicion, new Vector2(380f, 90f));
        boton.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.9f);
        boton.AddComponent<Button>().onClick.AddListener(alHacerClic);

        GameObject go = Crear("Texto", boton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 90f));
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = 40f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.black;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    // Un objeto de interfaz con su RectTransform.
    public static GameObject Crear(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 posicion, Vector2 tamano)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
        return go;
    }

    // Un texto centrado en la pantalla (o dentro de otro objeto).
    TextMeshProUGUI Texto(string nombre, Vector2 posicion, Vector2 tamano, float tamanoLetra, Transform padre = null)
    {
        GameObject go = Crear(nombre, padre != null ? padre : pantalla.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), posicion, tamano);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = tamanoLetra;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }
}
