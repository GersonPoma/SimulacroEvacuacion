using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Busca lo interactuable más cercano al jugador, muestra "[E] ..." en pantalla y lo usa al presionar E.
public class InteraccionJugador : MonoBehaviour
{
    [SerializeField] float distancia = 2.5f;
    [SerializeField] TextMeshProUGUI mensaje;
    [SerializeField] InputAction accionInteractuar = new InputAction("Interactuar", InputActionType.Button, "<Keyboard>/e");

    IInteractuable cercano;

    void OnEnable()
    {
        accionInteractuar.Enable();
    }

    void OnDisable()
    {
        accionInteractuar.Disable();
        if (mensaje != null) mensaje.text = "";
    }

    void Update()
    {
        cercano = BuscarCercano();
        if (mensaje != null) mensaje.text = cercano != null ? "[E] " + cercano.TextoInteraccion : "";

        if (cercano != null && accionInteractuar.WasPressedThisFrame())
        {
            cercano.Interactuar();
        }
    }

    IInteractuable BuscarCercano()
    {
        IInteractuable mejor = null;
        float mejorDistancia = float.MaxValue;
        foreach (Collider c in Physics.OverlapSphere(transform.position, distancia))
        {
            IInteractuable i = c.GetComponentInParent<IInteractuable>();
            if (i == null || !i.PuedeInteractuar) continue;

            // Se mide hasta la caja que envuelve al collider: funciona con cualquier tipo (el pulsador usa uno de malla).
            float d = Vector3.Distance(transform.position, c.bounds.ClosestPoint(transform.position));
            if (d < mejorDistancia)
            {
                mejorDistancia = d;
                mejor = i;
            }
        }
        return mejor;
    }
}
