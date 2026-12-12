using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PersonaEvacuando : MonoBehaviour, IInteractuable
{
    public enum Ruta { Aleatoria, MasCorta, Emergencia, Principal }

    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    [Header("Rutina antes de la alarma")]
    [SerializeField] Transform puntosRutina;          // padre con los puntos (aulas y pasillo) de todos los pisos
    [SerializeField] Vector2 rangoVelocidadRutina = new Vector2(1f, 1.6f);
    [SerializeField] float esperaMinima = 2f;
    [SerializeField] float esperaMaxima = 6f;
    [SerializeField, Range(0f, 1f)] float probabilidadCambiarPiso = 0.15f;   // al salir al pasillo

    [Header("Evacuación")]
    [SerializeField] Vector2 rangoVelocidadEvacuacion = new Vector2(2.5f, 5f);
    [Tooltip("Aleatoria: la mitad toma la más corta y el resto se reparte entre emergencia y principal.")]
    [SerializeField] Ruta ruta = Ruta.Aleatoria;

    [Header("Desorientada: se queda quieta hasta que el jugador la guía")]
    [SerializeField] bool desorientada;
    [SerializeField] float distanciaParaGuiar = 2.5f;     // el jugador tiene que acercarse a esta distancia
    [SerializeField] float distanciaParaPerderse = 5f;    // si el jugador se aleja más, se vuelve a quedar quieta
    [SerializeField] float radioZonaSegura = 18f;         // cerca del punto de encuentro ya sigue sola
    [SerializeField] float velocidadSiguiendo = 3.5f;    // más que caminar (3.2) y menos que correr (5.4)

    [Header("Herida: se cae mientras evacúa y espera en el piso hasta que el jugador la ayuda con E")]
    [SerializeField] bool seCaeAlEvacuar;
    [SerializeField] Vector2 segundosHastaCaerse = new Vector2(2f, 6f);   // después de la alarma

    [Header("Avisa del fuego: al empezar el fuego sale corriendo y gritando por las gradas")]
    [SerializeField] bool avisaFuego;
    [SerializeField] AudioClip grito;                      // "¡Fuego, fuego!"
    [SerializeField] float segundosEntreGritos = 3f;
    [SerializeField] float distanciaParaEscucharla = 20f;  // si el jugador está más cerca, queda avisado

    AudioSource voz;
    bool gritando;
    float proximoGrito;

    bool atrapada;       // tirada en el piso, esperando ayuda
    float caerseEn = -1f;

    public string TextoInteraccion => "Ayudar";
    public bool PuedeInteractuar => atrapada;

    // Para los resultados del simulacro.
    public bool ASalvo { get; private set; }   // llegó al patio
    public bool EsHerida => seCaeAlEvacuar;

    NavMeshAgent agente;
    Quaternion rotacionCuerpo;
    Transform jugador;
    bool siguiendo;
    float distanciaFrenadoOriginal;
    float proximaActualizacion;
    Vector3 positionCuerpo;
    float velocidadRutina;
    float velocidadEvacuacion;
    readonly Queue<Vector3> puntosIntermedios = new Queue<Vector3>();   // la escalera elegida, antes del punto de encuentro
    bool enCamino;

    readonly List<Transform> pisos = new List<Transform>();   // un grupo de puntos por piso, de abajo hacia arriba
    int pisoActual;
    readonly List<Transform> aulas = new List<Transform>();
    readonly List<Transform> pasillo = new List<Transform>();
    bool enPasillo;          // para alternar: del aula al pasillo y del pasillo a otra aula
    bool evacuando;
    float esperarHasta;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        positionCuerpo = cuerpo.localPosition;
        rotacionCuerpo = cuerpo.localRotation;

        // Cada persona camina y corre a su propio ritmo.
        velocidadRutina = Random.Range(rangoVelocidadRutina.x, rangoVelocidadRutina.y);
        velocidadEvacuacion = Random.Range(rangoVelocidadEvacuacion.x, rangoVelocidadEvacuacion.y);
        agente.avoidancePriority = Random.Range(30, 70);
        if (ruta == Ruta.Aleatoria)
        {
            float r = Random.value;
            ruta = r < 0.5f ? Ruta.MasCorta : r < 0.75f ? Ruta.Emergencia : Ruta.Principal;
        }

        // Un prefab no puede guardar referencias a la escena: si no se asignó, se busca por nombre.
        if (puntoEncuentro == null)
        {
            GameObject punto = GameObject.Find("PuntoDeEncuentro");
            if (punto != null) puntoEncuentro = punto.transform;
        }
        if (puntosRutina == null)
        {
            GameObject puntos = GameObject.Find("PuntosDeNavegacion");
            if (puntos != null) puntosRutina = puntos.transform;
        }
    }

    void Start()
    {
        // Empieza usando los puntos del piso donde está la persona.
        if (puntosRutina != null)
        {
            foreach (Transform piso in puntosRutina) pisos.Add(piso);
            pisos.Sort((a, b) => a.position.y.CompareTo(b.position.y));
            if (pisos.Count > 0) CargarPiso(PisoMasCercano());
        }

        agente.speed = velocidadRutina;
        if (avisaFuego) probabilidadCambiarPiso = 0f;   // se queda en su piso para estar cerca cuando empiece el fuego
        esperarHasta = Time.time + Random.Range(0f, esperaMaxima);   // que no arranquen todas a la vez
        distanciaFrenadoOriginal = agente.stoppingDistance;

        var controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (controlador != null) jugador = controlador.transform;
    }

    // Se cae donde está: queda tirada en el piso hasta que el jugador la ayude.
    void Caerse()
    {
        atrapada = true;
        caerseEn = -1f;
        agente.ResetPath();
        cuerpo.localRotation = Quaternion.Euler(90f, 0f, 0f) * rotacionCuerpo;
        cuerpo.localPosition = new Vector3(positionCuerpo.x, 0.3f, positionCuerpo.z);
    }

    // El jugador la ayuda con E: se levanta y lo sigue hasta la salida.
    public void Interactuar()
    {
        if (!atrapada) return;
        atrapada = false;
        cuerpo.localRotation = rotacionCuerpo;
        cuerpo.localPosition = positionCuerpo;
        evacuando = true;
        desorientada = true;   // desde aquí se comporta como una desorientada que ya encontró al jugador
        EmpezarASeguir();
    }

    void EmpezarASeguir()
    {
        siguiendo = true;
        agente.speed = velocidadSiguiendo;
        agente.stoppingDistance = 1.5f;   // camina detrás del jugador, sin empujarlo
    }

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += Evacuar;
        GestorEmergencia.EmergenciaIniciada += DejarDeGritar;
        GestorEmergencia.FuegoEmpezo += SalirAAvisar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Evacuar;
        GestorEmergencia.EmergenciaIniciada -= DejarDeGritar;
        GestorEmergencia.FuegoEmpezo -= SalirAAvisar;
    }

    // Vio el fuego: sale corriendo por las gradas gritando para que alguien active la alarma.
    void SalirAAvisar()
    {
        if (!avisaFuego || evacuando || atrapada) return;
        Debug.Log(name + " vio el fuego y sale gritando.");
        gritando = true;
        proximoGrito = Time.time;
        if (grito != null)
        {
            voz = gameObject.AddComponent<AudioSource>();
            voz.spatialBlend = 1f;   // se escucha más fuerte cuanto más cerca
            voz.rolloffMode = AudioRolloffMode.Linear;
            voz.maxDistance = distanciaParaEscucharla;
        }
        else
        {
            Debug.LogWarning(name + " avisa del fuego, pero no tiene clip de grito asignado (se avisa sin sonido).");
        }
        ruta = Ruta.Principal;
        Evacuar();
    }

    void DejarDeGritar()
    {
        gritando = false;   // ya suena la alarma: no hace falta seguir gritando
    }

    void Gritar()
    {
        if (Time.time >= proximoGrito)
        {
            if (voz != null) voz.PlayOneShot(grito);
            proximoGrito = Time.time + segundosEntreGritos;
        }

        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (jugador != null && gestor != null && !gestor.JugadorAvisado
            && Vector3.Distance(jugador.position, transform.position) <= distanciaParaEscucharla)
        {
            gestor.MarcarGritoEscuchado();
        }
    }

    public void Evacuar()
    {
        if (puntoEncuentro == null)
        {
            Debug.LogWarning(name + " no tiene punto de encuentro asignado.");
            return;
        }
        if (evacuando || atrapada) return;   // ya está evacuando, o espera a que la ayuden
        evacuando = true;
        if (seCaeAlEvacuar) caerseEn = Time.time + Random.Range(segundosHastaCaerse.x, segundosHastaCaerse.y);
        agente.speed = velocidadEvacuacion;
        if (desorientada)
        {
            agente.ResetPath();   // se queda donde está, sin saber a dónde ir
            return;
        }
        BuscarEscalera();
        SiguienteDestino();
    }

    // Quieta, mirando a los lados, hasta que el jugador se le acerca; después lo sigue hasta la zona segura.
    void Desorientada()
    {
        if (jugador == null) return;
        float distancia = Vector3.Distance(jugador.position, transform.position);

        if (!siguiendo)
        {
            if (distancia <= distanciaParaGuiar)
            {
                EmpezarASeguir();
            }
            else
            {
                transform.Rotate(0f, 45f * Time.deltaTime, 0f);   // gira despacio buscando la salida
                return;
            }
        }

        if (distancia > distanciaParaPerderse)
        {
            siguiendo = false;
            agente.ResetPath();
            return;
        }

        // Ya afuera, cerca del punto de encuentro: deja de seguir al jugador y termina de evacuar sola.
        Vector3 haciaPunto = puntoEncuentro.position - transform.position;
        if (Mathf.Abs(haciaPunto.y) < 1.5f && new Vector2(haciaPunto.x, haciaPunto.z).magnitude < radioZonaSegura)
        {
            desorientada = false;
            siguiendo = false;
            agente.stoppingDistance = distanciaFrenadoOriginal;
            agente.speed = velocidadEvacuacion;
            puntosIntermedios.Clear();
            SiguienteDestino();
            return;
        }

        if (Time.time >= proximaActualizacion)
        {
            agente.SetDestination(jugador.position);
            proximaActualizacion = Time.time + 0.25f;
        }
    }

    // Según la ruta, los puntos de la escalera por la que tiene que bajar desde el piso donde está ahora.
    void BuscarEscalera()
    {
        puntosIntermedios.Clear();
        if (ruta == Ruta.MasCorta || pisos.Count == 0) return;
        GameObject edificio = GameObject.Find("Edificio");
        if (edificio == null) return;

        int piso = PisoMasCercano();
        if (piso == 0) return;   // en la planta baja sale directo

        if (ruta == Ruta.Emergencia)
        {
            // La puerta de emergencia de su piso, el pie de la escalera exterior y la vereda del costado:
            // así no vuelve a entrar al edificio y llega al patio por afuera.
            Agregar(edificio.transform.Find($"SalidaEmergencia/Nivel_{pisos[piso].name}/Rellano"));
            Agregar(edificio.transform.Find($"SalidaEmergencia/Nivel_{pisos[0].name}/Rellano"));
            Agregar(edificio.transform.Find("Exterior/Vereda/Vereda_Este"));
        }
        else
        {
            // La llegada de las gradas a su piso: desde ahí lo más corto es seguir bajando por las gradas.
            Agregar(edificio.transform.Find($"{pisos[piso - 1].name}/Gradas/Tramo_2/Escalon_18"));
        }
    }

    void Agregar(Transform escalera)
    {
        Renderer r = escalera != null ? escalera.GetComponent<Renderer>() : null;
        if (r == null)
        {
            Debug.LogWarning(name + ": no se encontró un punto de su ruta de evacuación.");
            return;
        }
        Vector3 arriba = new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z);
        if (NavMesh.SamplePosition(arriba, out NavMeshHit hit, 1f, NavMesh.AllAreas)) puntosIntermedios.Enqueue(hit.position);
    }

    void SiguienteDestino()
    {
        enCamino = puntosIntermedios.Count > 0;   // true mientras va hacia un punto de la escalera
        agente.SetDestination(enCamino ? puntosIntermedios.Dequeue() : puntoEncuentro.position);
    }

    int PisoMasCercano()
    {
        int mejor = 0;
        for (int i = 1; i < pisos.Count; i++)
        {
            if (Mathf.Abs(pisos[i].position.y - transform.position.y) < Mathf.Abs(pisos[mejor].position.y - transform.position.y))
                mejor = i;
        }
        return mejor;
    }

    void Update()
    {
        if (atrapada) return;   // tirada en el piso, esperando ayuda
        if (gritando) Gritar();
        if (evacuando && !ASalvo && GestorResultados.Instancia != null && GestorResultados.Instancia.EnElPatio(transform.position))
        {
            ASalvo = true;
        }
        if (caerseEn > 0f && Time.time >= caerseEn && !agente.isOnOffMeshLink)
        {
            Caerse();
            return;
        }
        if (!evacuando) Rutina();
        else if (desorientada) Desorientada();
        else if (enCamino && !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.3f)
        {
            // Llegó a un punto de su escalera: sigue al próximo, y al final al punto de encuentro.
            SiguienteDestino();
        }

        float rapidez = agente.velocity.magnitude / agente.speed;
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
        cuerpo.localPosition = positionCuerpo + Vector3.up * rebote;
    }

    // Camina entre las aulas y el pasillo de su piso, esperando un rato en cada punto.
    void Rutina()
    {
        if (aulas.Count == 0 && pasillo.Count == 0) return;

        bool llego = !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.1f;
        if (!llego) return;

        if (esperarHasta < 0f)
        {
            esperarHasta = Time.time + Random.Range(esperaMinima, esperaMaxima);
            return;
        }
        if (Time.time < esperarHasta) return;

        // Desde el pasillo, a veces sube o baja un piso y sigue la rutina allá.
        if (enPasillo && pisos.Count > 1 && Random.value < probabilidadCambiarPiso)
        {
            int otro = pisoActual + (Random.value < 0.5f ? -1 : 1);
            if (otro < 0 || otro >= pisos.Count) otro = pisoActual - (otro - pisoActual);
            CargarPiso(otro);
            if (pasillo.Count > 0)
            {
                agente.SetDestination(pasillo[Random.Range(0, pasillo.Count)].position);
                esperarHasta = -1f;
                return;   // llega al pasillo del otro piso; de ahí sigue a un aula
            }
        }

        List<Transform> opciones = (enPasillo && aulas.Count > 0) || pasillo.Count == 0 ? aulas : pasillo;
        enPasillo = opciones == pasillo;
        Vector3 destino = opciones[Random.Range(0, opciones.Count)].position;

        // Un poco al azar alrededor del punto, para que no se amontonen en el mismo lugar
        // (en el pasillo, que mide 3 m de ancho, se mueve poco a los lados para no acercarse a otra aula).
        float lado = enPasillo ? 0.6f : 1.5f;
        Vector3 cerca = destino + new Vector3(Random.Range(-lado, lado), 0f, Random.Range(-1.5f, 1.5f));
        if (NavMesh.SamplePosition(cerca, out NavMeshHit hit, 0.5f, NavMesh.AllAreas)) destino = hit.position;

        agente.SetDestination(destino);
        esperarHasta = -1f;   // al llegar se calcula la próxima espera
    }

    void CargarPiso(int indice)
    {
        pisoActual = indice;
        aulas.Clear();
        pasillo.Clear();
        foreach (Transform punto in pisos[indice])
        {
            if (punto.name.StartsWith("Pasillo")) pasillo.Add(punto);
            else aulas.Add(punto);
        }
    }
}
