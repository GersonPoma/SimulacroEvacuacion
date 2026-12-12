using UnityEngine;

// Al empezar el fuego se corta la energía: se apagan las luces normales del edificio y se encienden
// las luces de emergencia (autónomas, a batería). También baja la luz del ambiente, por el humo.
public class IluminacionEmergencia : MonoBehaviour
{
    [SerializeField] Transform lucesNormales;      // padre de las luces de techo
    [SerializeField] Transform lucesEmergencia;    // padre de las luces de emergencia
    [SerializeField] Light sol;

    [Header("Durante el corte")]
    [SerializeField] float intensidadSol = 0.6f;
    [SerializeField] float intensidadAmbiente = 0.35f;

    void Awake()
    {
        Encender(lucesNormales, true);
        Encender(lucesEmergencia, false);
    }

    void OnEnable()
    {
        GestorEmergencia.FuegoEmpezo += CortarEnergia;
    }

    void OnDisable()
    {
        GestorEmergencia.FuegoEmpezo -= CortarEnergia;
    }

    void CortarEnergia()
    {
        Encender(lucesNormales, false);
        Encender(lucesEmergencia, true);
        if (sol != null) sol.intensity = intensidadSol;
        RenderSettings.ambientIntensity = intensidadAmbiente;
        DynamicGI.UpdateEnvironment();
        Debug.Log("Se cortó la energía: quedan solo las luces de emergencia.");
    }

    static void Encender(Transform padre, bool encendidas)
    {
        if (padre == null) return;
        foreach (Light luz in padre.GetComponentsInChildren<Light>(true)) luz.enabled = encendidas;
    }
}
