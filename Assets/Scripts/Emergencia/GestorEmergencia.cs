using System;
using UnityEngine;
using UnityEngine.Events;

// Controla la emergencia en dos momentos:
// 1. Empieza el fuego (a los "segundosAntesDeEmpezar").
// 2. Suena la alarma: cuando el jugador presiona un pulsador, o sola si nadie lo hace a tiempo.
//    Recién con la alarma las personas evacúan.
public class GestorEmergencia : MonoBehaviour, IMision
{
    // Misión "Activar la alarma": cumplida si la alarma sonó por un pulsador y no sola.
    public string NombreMision => "Activar la alarma con el pulsador";
    public bool MisionCumplida => AlarmaPorPulsador;
    public bool MisionFallida => AlarmaSonando && !AlarmaPorPulsador;   // la alarma sonó sola
    public string DetalleMision => "";

    public static GestorEmergencia Instancia { get; private set; }

    [SerializeField] float segundosAntesDeEmpezar = 30f;
    [Tooltip("Si nadie presiona un pulsador, la alarma suena sola estos segundos después de empezar el fuego.")]
    [SerializeField] float segundosAlarmaAutomatica = 45f;
    [SerializeField] AudioSource sonidoAlarma;

    [Tooltip("Al empezar el fuego.")]
    [SerializeField] UnityEvent alIniciarEmergencia;
    [Tooltip("Al sonar la alarma.")]
    [SerializeField] UnityEvent alSonarAlarma;

    // Las personas se suscriben aquí para enterarse de la alarma, sin conectarlas una por una.
    public static event Action EmergenciaIniciada;
    // Al empezar el fuego (antes de la alarma): la persona que lo ve sale a avisar.
    public static event Action FuegoEmpezo;

    public bool FuegoIniciado { get; private set; }
    public bool JugadorAvisado { get; private set; }      // vio el fuego o escuchó el grito: puede dar la alarma
    public bool AlarmaSonando { get; private set; }
    public bool AlarmaPorPulsador { get; private set; }   // misión cumplida: la activó el jugador

    void Awake()
    {
        Instancia = this;
    }

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    public void IniciarEmergencia()
    {
        Debug.Log("¡Empezó el fuego!");
        FuegoIniciado = true;
        alIniciarEmergencia.Invoke();
        FuegoEmpezo?.Invoke();
        Invoke(nameof(AlarmaAutomatica), segundosAlarmaAutomatica);
    }

    // La llama un fuego cuando el jugador lo ve por primera vez.
    public void MarcarFuegoVisto()
    {
        if (JugadorAvisado) return;
        JugadorAvisado = true;
        Debug.Log("El jugador vio el fuego: ya puede activar un pulsador.");
    }

    // La llama la persona que grita "¡Fuego!" cuando el jugador la escucha.
    public void MarcarGritoEscuchado()
    {
        if (JugadorAvisado) return;
        JugadorAvisado = true;
        Debug.Log("El jugador escuchó el grito de fuego: ya puede activar un pulsador.");
    }

    void AlarmaAutomatica()
    {
        SonarAlarma(false);
    }

    // La llama un pulsador (porPulsador = true) o la alarma automática.
    public void SonarAlarma(bool porPulsador)
    {
        if (AlarmaSonando) return;
        AlarmaSonando = true;
        AlarmaPorPulsador = porPulsador;
        CancelInvoke(nameof(AlarmaAutomatica));

        Debug.Log(porPulsador ? "¡Alarma activada con el pulsador!" : "La alarma sonó sola: nadie presionó un pulsador.");
        if (sonidoAlarma != null) sonidoAlarma.Play();
        alSonarAlarma.Invoke();
        EmergenciaIniciada?.Invoke();
    }
}
