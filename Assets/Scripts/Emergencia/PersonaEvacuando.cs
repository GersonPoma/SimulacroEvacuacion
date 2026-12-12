using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PersonaEvacuando : MonoBehaviour
{
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    [Header("Rutina antes de la alarma")]
    [SerializeField] Transform puntosRutina;          // padre con los puntos (aulas y pasillo) de todos los pisos
    [SerializeField] float velocidadRutina = 1.3f;
    [SerializeField] float esperaMinima = 2f;
    [SerializeField] float esperaMaxima = 6f;
    [SerializeField, Range(0f, 1f)] float probabilidadCambiarPiso = 0.15f;   // al salir al pasillo

    NavMeshAgent agente;
    Vector3 positionCuerpo;
    float velocidadEvacuacion;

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
        velocidadEvacuacion = agente.speed;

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
            for (int i = 1; i < pisos.Count; i++)
            {
                if (Mathf.Abs(pisos[i].position.y - transform.position.y) < Mathf.Abs(pisos[pisoActual].position.y - transform.position.y))
                    pisoActual = i;
            }
            if (pisos.Count > 0) CargarPiso(pisoActual);
        }

        agente.speed = velocidadRutina;
        esperarHasta = Time.time + Random.Range(0f, esperaMaxima);   // que no arranquen todas a la vez
    }

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += Evacuar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= Evacuar;
    }

    public void Evacuar()
    {
        if (puntoEncuentro == null)
        {
            Debug.LogWarning(name + " no tiene punto de encuentro asignado.");
            return;
        }
        evacuando = true;
        agente.speed = velocidadEvacuacion;
        agente.SetDestination(puntoEncuentro.position);
    }

    void Update()
    {
        if (!evacuando) Rutina();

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
