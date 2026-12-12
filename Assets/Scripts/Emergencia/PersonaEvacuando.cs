using UnityEngine;
using UnityEngine.AI;

public class PersonaEvacuando : MonoBehaviour
{
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 positionCuerpo;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        positionCuerpo = cuerpo.localPosition;

        // Un prefab no puede guardar referencias a la escena: si no se asignó, se busca por nombre.
        if (puntoEncuentro == null)
        {
            GameObject punto = GameObject.Find("PuntoDeEncuentro");
            if (punto != null) puntoEncuentro = punto.transform;
        }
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
        agente.SetDestination(puntoEncuentro.position);
    }

    void Update()
    {
        float rapidez = agente.velocity.magnitude / agente.speed;
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;      
        cuerpo.localPosition = positionCuerpo + Vector3.up * rebote;
    }
}
