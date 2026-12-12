using UnityEngine;

// Señal de salida con el material del Shader Graph "SG_SenalSalida". Cambia de color y parpadeo según el estado:
//   Normal      -> verde fijo
//   Emergencia  -> verde parpadeando (al sonar la alarma)
//   Bloqueada   -> rojo parpadeando rápido (cuando se bloquea la ruta asociada)
public class SenalSalida : MonoBehaviour
{
    public enum Estado { Normal, Emergencia, Bloqueada }

    [Tooltip("Si esta salida se bloquea con una ruta, la señal se pone en rojo.")]
    [SerializeField] RutaBloqueada rutaAsociada;

    [Header("Colores y parpadeo")]
    [SerializeField] Color colorSalida = new Color(0.1f, 0.85f, 0.3f);
    [SerializeField] Color colorBloqueada = new Color(0.95f, 0.1f, 0.1f);
    [SerializeField] float parpadeoEmergencia = 6f;
    [SerializeField] float parpadeoBloqueada = 14f;

    static readonly int idColor = Shader.PropertyToID("_Color");
    static readonly int idVelocidad = Shader.PropertyToID("_VelocidadParpadeo");

    Renderer[] renderers;
    MaterialPropertyBlock bloque;
    public Estado EstadoActual { get; private set; }

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        Aplicar(Estado.Normal);
    }

    void OnEnable()
    {
        GestorEmergencia.EmergenciaIniciada += AlSonarAlarma;
        if (rutaAsociada != null) rutaAsociada.AlBloquearse += AlBloquearseRuta;
    }

    void OnDisable()
    {
        GestorEmergencia.EmergenciaIniciada -= AlSonarAlarma;
        if (rutaAsociada != null) rutaAsociada.AlBloquearse -= AlBloquearseRuta;
    }

    void AlSonarAlarma()
    {
        if (EstadoActual == Estado.Normal) Aplicar(Estado.Emergencia);
    }

    void AlBloquearseRuta()
    {
        Aplicar(Estado.Bloqueada);
    }

    public void Aplicar(Estado estado)
    {
        EstadoActual = estado;
        Color color = estado == Estado.Bloqueada ? colorBloqueada : colorSalida;
        float velocidad = estado == Estado.Normal ? 0f : estado == Estado.Emergencia ? parpadeoEmergencia : parpadeoBloqueada;
        foreach (Renderer r in renderers)
        {
            r.GetPropertyBlock(bloque);
            bloque.SetColor(idColor, color);
            bloque.SetFloat(idVelocidad, velocidad);
            r.SetPropertyBlock(bloque);
        }
    }
}
