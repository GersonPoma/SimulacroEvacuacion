using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Lleva la cuenta del simulacro y decide cuándo termina y si fue un éxito:
// termina cuando el jugador llega al patio (con la alarma ya sonando) o cuando muere.
public class GestorResultados : MonoBehaviour, IMision
{
    public static GestorResultados Instancia { get; private set; }

    [Header("Final")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] float radioPatio = 8f;   // a esta distancia del punto de encuentro ya se está a salvo

    [Header("Criterios de éxito")]
    [SerializeField, Range(0f, 1f)] float porcentajePersonasASalvo = 0.8f;
    [SerializeField] int heridasSalvadasMinimo = 1;

    public struct Resultado
    {
        public float segundosEvacuacion;
        public int personasASalvo, personasTotal;
        public int heridasSalvadas, heridasTotal;
        public bool jugadorVivo;
        public List<IMision> misiones;
        public List<string> motivosFracaso;   // vacía si fue un éxito
        public bool exito;
    }

    public static event Action<Resultado> SimulacroTerminado;
    public bool Terminado { get; private set; }
    public float RadioPatio => radioPatio;

    Transform jugador;
    float inicioEvacuacion = -1f;
    PersonaEvacuando[] personas;

    // Misión "Salvar personas heridas": cumplida si todas las heridas llegaron al patio.
    public string NombreMision => "Salvar a las personas heridas";
    public bool MisionCumplida => heridasTotal > 0 && HeridasSalvadas() == heridasTotal;
    public bool MisionFallida => Terminado && !MisionCumplida;   // terminó el simulacro sin salvarlas a todas
    public string DetalleMision => $"{HeridasSalvadas()} de {heridasTotal}";
    int heridasTotal;

    void Awake()
    {
        Instancia = this;
        if (puntoEncuentro == null)
        {
            GameObject punto = GameObject.Find("PuntoDeEncuentro");
            if (punto != null) puntoEncuentro = punto.transform;
        }
    }

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += EmpezarACronometrar;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= EmpezarACronometrar;
    }

    void Start()
    {
        var controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (controlador != null) jugador = controlador.transform;
        personas = FindObjectsByType<PersonaEvacuando>();
        heridasTotal = personas.Count(p => p.EsHerida);
    }

    // El tiempo de evacuación se cuenta desde que suena la alarma.
    void EmpezarACronometrar()
    {
        inicioEvacuacion = Time.time;
    }

    void Update()
    {
        if (Terminado || jugador == null || puntoEncuentro == null) return;
        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor == null || !gestor.AlarmaSonando) return;

        if (EnElPatio(jugador.position)) Terminar(true);
    }

    public bool EnElPatio(Vector3 posicion)
    {
        if (puntoEncuentro == null) return false;
        Vector3 d = posicion - puntoEncuentro.position;
        return Mathf.Abs(d.y) < 2f && new Vector2(d.x, d.z).magnitude <= radioPatio;
    }

    // La llama SaludJugador cuando el jugador se quema.
    public void JugadorMurio()
    {
        if (!Terminado) Terminar(false);
    }

    int HeridasSalvadas() => personas == null ? 0 : personas.Count(p => p.EsHerida && p.ASalvo);

    void Terminar(bool jugadorVivo)
    {
        Terminado = true;

        var r = new Resultado
        {
            segundosEvacuacion = inicioEvacuacion >= 0f ? Time.time - inicioEvacuacion : 0f,
            personasTotal = personas.Length,
            personasASalvo = personas.Count(p => p.ASalvo),
            heridasTotal = heridasTotal,
            heridasSalvadas = HeridasSalvadas(),
            jugadorVivo = jugadorVivo,
            // Todas las misiones de la escena, empezando por esta.
            misiones = FindObjectsByType<MonoBehaviour>().OfType<IMision>()
                .OrderBy(m => m == (IMision)this ? 0 : 1).ToList(),
        };
        int minimoASalvo = Mathf.CeilToInt(r.personasTotal * porcentajePersonasASalvo);
        r.motivosFracaso = new List<string>();
        if (!r.jugadorVivo) r.motivosFracaso.Add("El jugador no sobrevivió.");
        if (r.personasASalvo < minimoASalvo) r.motivosFracaso.Add($"Llegaron menos de {minimoASalvo} personas al punto de encuentro.");
        if (r.heridasSalvadas < heridasSalvadasMinimo) r.motivosFracaso.Add($"Se salvaron menos de {heridasSalvadasMinimo} personas heridas.");
        r.exito = r.motivosFracaso.Count == 0;

        var texto = new System.Text.StringBuilder("=== RESULTADOS DEL SIMULACRO ===\n");
        texto.AppendLine($"Tiempo de evacuación: {r.segundosEvacuacion:F1} s");
        texto.AppendLine($"Personas a salvo: {r.personasASalvo} de {r.personasTotal}");
        texto.AppendLine($"Heridas salvadas: {r.heridasSalvadas} de {r.heridasTotal}");
        texto.AppendLine($"Jugador: {(r.jugadorVivo ? "a salvo" : "se quemó")}");
        foreach (IMision m in r.misiones)
            texto.AppendLine($"Misión \"{m.NombreMision}\": {(m.MisionCumplida ? "CUMPLIDA" : "no cumplida")} {m.DetalleMision}");
        texto.AppendLine(r.exito ? "SIMULACRO: ÉXITO" : "SIMULACRO: FRACASO");
        Debug.Log(texto.ToString());

        SimulacroTerminado?.Invoke(r);
    }
}
