using UnityEngine;

// Misión: después de la alarma, entrar a un aula y confirmar con E que no quedó nadie adentro.
// Va en un objeto con un BoxCollider (Is Trigger) que cubre el aula: dentro de esa caja aparece el mensaje.
[RequireComponent(typeof(BoxCollider))]
public class RevisarAula : MonoBehaviour, IInteractuable, IMision
{
    [SerializeField] string nombreAula = "Aula Izq 2 del Piso 3";

    BoxCollider zona;
    PersonaEvacuando[] personas;
    bool revisada;

    public string NombreMision => $"Revisar que quede vacía el {nombreAula}";
    public bool MisionCumplida => revisada;
    public bool MisionFallida => !revisada && GestorResultados.Instancia != null && GestorResultados.Instancia.Terminado;
    public string DetalleMision => "";

    public string TextoInteraccion
    {
        get
        {
            int quedan = PersonasDentro();
            return quedan > 0 ? $"Revisar aula: quedan {quedan} persona(s)" : "Confirmar que el aula quedó vacía";
        }
    }

    // Solo después de la alarma, con el jugador dentro del aula y mientras no se haya revisado.
    public bool PuedeInteractuar => !revisada && GestorEmergencia.Instancia != null && GestorEmergencia.Instancia.AlarmaSonando
                                    && jugador != null && zona.bounds.Contains(jugador.position);

    Transform jugador;

    void Awake()
    {
        zona = GetComponent<BoxCollider>();
        zona.isTrigger = true;
    }

    void Start()
    {
        personas = FindObjectsByType<PersonaEvacuando>();
        var controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (controlador != null) jugador = controlador.transform;
    }

    public void Interactuar()
    {
        if (!PuedeInteractuar) return;
        if (PersonasDentro() > 0) return;   // todavía hay que sacar a alguien
        revisada = true;
        Debug.Log($"Aula revisada: el {nombreAula} quedó vacía.");
    }

    int PersonasDentro()
    {
        int cuenta = 0;
        foreach (PersonaEvacuando p in personas)
        {
            if (p != null && zona.bounds.Contains(p.transform.position + Vector3.up * 0.5f)) cuenta++;
        }
        return cuenta;
    }
}
