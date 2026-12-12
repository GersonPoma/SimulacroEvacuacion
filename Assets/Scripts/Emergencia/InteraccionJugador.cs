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
            if (i == null || !i.PuedeInteractuar || HayParedEnMedio(c, i)) continue;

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

    // Lanza un rayo desde los ojos del jugador hasta el objeto: si choca antes con algo que no es el objeto
    // (ni otra persona), hay una pared en medio. Los triggers se ignoran.
    bool HayParedEnMedio(Collider objetivo, IInteractuable interactuable)
    {
        Vector3 ojos = Camera.main != null ? Camera.main.transform.position : transform.position + Vector3.up * 1.6f;
        Vector3 hacia = objetivo.bounds.center - ojos;
        if (!Physics.Raycast(ojos, hacia.normalized, out RaycastHit golpe, hacia.magnitude, ~0, QueryTriggerInteraction.Ignore))
            return false;

        if (golpe.collider.GetComponentInParent<IInteractuable>() == interactuable) return false;   // llegó al objeto
        if (golpe.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null) return false; // otra persona no cuenta como pared
        return true;
    }
}
