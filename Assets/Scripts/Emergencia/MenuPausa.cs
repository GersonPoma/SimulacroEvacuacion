using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Con Esc se pausa el juego y aparece un menú con Continuar, Reiniciar y Salir (se libera el ratón).
// Esc otra vez (o Continuar) vuelve al juego. No se abre si ya se muestra la pantalla de resultados.
public class MenuPausa : MonoBehaviour
{
    [SerializeField] Canvas canvas;   // si se deja vacío, se usa el objeto "HUD"
    [SerializeField] InputAction accionPausa = new InputAction("Pausa", InputActionType.Button, "<Keyboard>/escape");

    GameObject menu;
    PantallaResultados resultados;
    ControladorPrimeraPersona controlador;
    InteraccionJugador interaccion;

    public bool Pausado => menu != null && menu.activeSelf;

    void Awake()
    {
        if (canvas == null)
        {
            GameObject hud = GameObject.Find("HUD");
            if (hud != null) canvas = hud.GetComponent<Canvas>();
        }
    }

    void Start()
    {
        resultados = FindAnyObjectByType<PantallaResultados>();
        controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        interaccion = FindAnyObjectByType<InteraccionJugador>();
    }

    void OnEnable() => accionPausa.Enable();
    void OnDisable() => accionPausa.Disable();

    void Update()
    {
        if (!accionPausa.WasPressedThisFrame()) return;
        if (resultados != null && resultados.Visible) return;
        if (Pausado) Continuar();
        else Pausar();
    }

    void Pausar()
    {
        if (canvas == null) return;
        if (menu == null) CrearMenu();
        menu.SetActive(true);
        if (controlador != null) controlador.enabled = false;   // su OnDisable libera el ratón
        if (interaccion != null) interaccion.enabled = false;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    public void Continuar()
    {
        menu.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (controlador != null) controlador.enabled = true;    // su OnEnable vuelve a bloquear el ratón
        if (interaccion != null) interaccion.enabled = true;
    }

    void CrearMenu()
    {
        menu = PantallaResultados.Crear("MenuPausa", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        menu.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        GameObject go = PantallaResultados.Crear("Titulo", menu.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(800f, 120f));
        var titulo = go.AddComponent<TextMeshProUGUI>();
        titulo.text = "PAUSA";
        titulo.fontSize = 80f;
        titulo.fontStyle = FontStyles.Bold;
        titulo.alignment = TextAlignmentOptions.Center;
        titulo.raycastTarget = false;

        PantallaResultados.CrearBoton(menu.transform, "Continuar (Esc)", new Vector2(0f, 60f), Continuar);
        PantallaResultados.CrearBoton(menu.transform, "Reiniciar", new Vector2(0f, -50f), PantallaResultados.Reiniciar);
        PantallaResultados.CrearBoton(menu.transform, "Salir", new Vector2(0f, -160f), PantallaResultados.Salir);
    }
}
