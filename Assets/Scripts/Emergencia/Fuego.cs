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

    [Header("Extintor")]
    [Tooltip("Un fuego grande no se puede apagar con el extintor: obliga a evacuar.")]
    [SerializeField] bool grande = true;
    [Tooltip("Segundos de chorro del extintor que hacen falta para apagar un fuego pequeño.")]
    [SerializeField] float fuerza = 3f;

    float fuerzaInicial;
    Vector3 escalaInicial;

    public bool Grande => grande;
    public bool Encendido => encendido;
    public Vector3 Centro => transform.position + Vector3.up * 0.5f * transform.lossyScale.y;

    // Todos los fuegos de la escena (para que el extintor los encuentre).
    public static readonly System.Collections.Generic.List<Fuego> Todos = new System.Collections.Generic.List<Fuego>();

    void OnEnable() => Todos.Add(this);
    void OnDisable() => Todos.Remove(this);

    void Awake()
    {
        luz.enabled = false;
        fuerzaInicial = fuerza;
        escalaInicial = transform.localScale;

        // Que las llamas y el humo sigan la escala del fuego (un fuego pequeño se ve pequeño y se achica al apagarlo).
        var mainLlamas = llamas.main;
        mainLlamas.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var mainHumo = humo.main;
        mainHumo.scalingMode = ParticleSystemScalingMode.Hierarchy;
    }

    // La llama el extintor en cada cuadro mientras el chorro le da a este fuego.
    public void RecibirExtintor(float segundos)
    {
        if (!encendido || grande) return;
        fuerza -= segundos;
        // Se achica a medida que pierde fuerza.
        transform.localScale = escalaInicial * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(fuerza / fuerzaInicial));
        if (fuerza <= 0f) Apagar();
    }

    void Apagar()
    {
        encendido = false;
        llamas.Stop();
        humo.Stop();
        luz.enabled = false;
        sonido.Stop();
        jugadorDentro = null;
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;   // ya no quema
        Debug.Log(name + " fue apagado con el extintor.");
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
