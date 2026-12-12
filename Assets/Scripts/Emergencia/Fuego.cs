using UnityEngine;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia.
// Encendido, quema al jugador que entra en su zona.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;
 
    bool encendido;
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
 
    [Header("Detección")]
    [SerializeField] float distanciaParaVerlo = 15f;   // el jugador tiene que estar a menos de esta distancia

    void Awake()
    {
        luz.enabled = false;
    }
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    public void Encender()
    {
        encendido = true;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
    }
 
    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }

        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor != null && !gestor.JugadorAvisado && JugadorLoVe())
        {
            gestor.MarcarFuegoVisto();
        }
    }

    // El fuego está en pantalla, cerca y sin paredes de por medio.
    bool JugadorLoVe()
    {
        Camera camara = Camera.main;
        if (camara == null) return false;

        Vector3 centro = transform.position + Vector3.up;
        Vector3 enPantalla = camara.WorldToViewportPoint(centro);
        bool dentroDePantalla = enPantalla.z > 0f && enPantalla.x > 0f && enPantalla.x < 1f && enPantalla.y > 0f && enPantalla.y < 1f;
        if (!dentroDePantalla || enPantalla.z > distanciaParaVerlo) return false;

        // Si el rayo choca con algo antes de llegar al fuego, hay una pared en medio.
        Vector3 desde = camara.transform.position;
        Vector3 hacia = centro - desde;
        return !Physics.Raycast(desde, hacia.normalized, hacia.magnitude - 0.5f, ~0, QueryTriggerInteraction.Ignore);
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }
 
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
