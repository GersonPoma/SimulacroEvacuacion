using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
 
// La vida del jugador. Si toca el fuego se prende: pierde vida poco a poco,
// la pantalla se pone roja y ve llamas. Si la vida llega a 0, pierde.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;   // sigue ardiendo un rato después de salir del fuego
 
    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;

    [Header("Humo: de pie se respira más humo que agachado")]
    [SerializeField] float danoHumoDePie = 8f;      // vida por segundo
    [SerializeField] float danoHumoAgachado = 2f;
    [SerializeField] Color colorHumo = new Color(0.25f, 0.25f, 0.25f, 0.55f);
    [SerializeField] AudioClip tos;
    [SerializeField] float segundosEntreToses = 2.5f;

    Image pantallaHumo;
    AudioSource voz;
    float proximaTos;

    float vida;
    float tiempoEnLlamas;   // segundos que le quedan ardiendo
    bool derrotado;
 
    void Start()
    {
        vida = vidaMaxima;
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vida;
        mensajeFinal.SetActive(false);
        CrearPantallaHumo();
        if (tos != null) voz = gameObject.AddComponent<AudioSource>();
    }

    // Una imagen gris a pantalla completa, dentro del mismo HUD que la pantalla roja.
    void CrearPantallaHumo()
    {
        var go = new GameObject("PantallaHumo", typeof(RectTransform));
        go.layer = pantallaRoja.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(pantallaRoja.transform.parent, false);
        rt.SetSiblingIndex(pantallaRoja.transform.GetSiblingIndex());   // debajo de la roja
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        pantallaHumo = go.AddComponent<Image>();
        pantallaHumo.raycastTarget = false;
        pantallaHumo.color = new Color(colorHumo.r, colorHumo.g, colorHumo.b, 0f);
    }

    // Vida por segundo que quita el humo donde está el jugador (0 si no hay humo).
    // Cuenta el humo de los fuegos y el humo denso de las rutas bloqueadas; se aplica el peor.
    float DanoHumo(bool agachado)
    {
        float dano = 0f;
        foreach (Fuego fuego in Fuego.Todos)
        {
            if (fuego.HumoAlcanza(transform.position))
                dano = Mathf.Max(dano, agachado ? danoHumoAgachado : danoHumoDePie);
        }
        foreach (RutaBloqueada ruta in RutaBloqueada.Activas)
        {
            if (ruta.Contiene(transform.position + Vector3.up * 0.5f))
                dano = Mathf.Max(dano, ruta.Dano(agachado));
        }
        return dano;
    }

    void RespirarHumo()
    {
        bool agachado = controlador != null && controlador.Agachado;
        float dano = DanoHumo(agachado);
        bool enHumo = dano > 0f;

        // La pantalla se pone gris de a poco al entrar y se aclara al salir.
        Color c = pantallaHumo.color;
        c.a = Mathf.MoveTowards(c.a, enHumo ? colorHumo.a : 0f, Time.deltaTime);
        pantallaHumo.color = c;
        if (!enHumo) return;

        vida -= dano * Time.deltaTime;
        barraVida.value = vida;

        if (voz != null && Time.time >= proximaTos)
        {
            voz.PlayOneShot(tos);
            proximaTos = Time.time + segundosEntreToses * (agachado ? 2f : 1f);   // agachado tose menos
        }
    }
 
    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
    }
 
    void Update()
    {
        if (derrotado)
        {
            // Con R se vuelve a cargar la escena desde el principio (si hay pantalla de resultados, lo hace ella).
            if (GestorResultados.Instancia == null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }
 
        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            // Time.deltaTime son los segundos desde el cuadro anterior:
            // multiplicar por él hace que se pierda danoPorSegundo en cada segundo.
            vida -= danoPorSegundo * Time.deltaTime;
            barraVida.value = vida;
            if (vida <= 0f)
            {
                Perder();
                return;
            }
        }

        RespirarHumo();
        if (vida <= 0f)
        {
            Perder();
            return;
        }

        MostrarQuemadura(ardiendo);
    }
 
    void MostrarQuemadura(bool ardiendo)
    {
        // Cuanta menos vida, más roja la pantalla. Mientras arde, además titila.
        float alfa = (1f - vida / vidaMaxima) * 0.5f;
        if (ardiendo)
        {
            alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
        }
        Color color = pantallaRoja.color;
        color.a = alfa;
        pantallaRoja.color = color;
 
        // Enciende o apaga las llamas y el sonido solo cuando cambia el estado.
        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            sonidoQuemadura.Stop();
        }
    }
 
    void Perder()
    {
        derrotado = true;
        vida = 0f;
        barraVida.value = 0f;
        controlador.enabled = false;   // ya no se mueve, y su OnDisable libera el ratón
        llamasEnVista.Stop();
        sonidoQuemadura.Stop();
        Debug.Log("El jugador se quemó.");
        if (GestorResultados.Instancia != null) GestorResultados.Instancia.JugadorMurio();   // muestra la pantalla de resultados
        else mensajeFinal.SetActive(true);
    }
}
