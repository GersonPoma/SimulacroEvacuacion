using UnityEngine;

// Red de seguridad: si el jugador cae o sale del escenario, vuelve al punto de inicio.
public class LimiteEscenario : MonoBehaviour
{
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Bounds limites = new Bounds(
        new Vector3(3.1299902f, 3f, 3.784985f),
        new Vector3(15f, 12.2f, 57f)
    );

    Vector3 puntoInicio;

    void Start()
    {
        puntoInicio = transform.position;
    }

    void Update()
    {
        if (!limites.Contains(transform.position))
        {
            controlador.Teletransportar(puntoInicio);
            Debug.Log("El jugador volvió al punto de inicio.");
        }
    }

    // Dibuja los límites en la vista Scene cuando el objeto está seleccionado.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireCube(limites.center, limites.size);
    }
}
