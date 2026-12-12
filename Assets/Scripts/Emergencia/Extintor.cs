using UnityEngine;

// Un extintor que el jugador recoge con E. Al recogerlo queda en su mano (pegado a la cámara).
public class Extintor : MonoBehaviour, IInteractuable
{
    // El extintor que lleva el jugador (solo uno a la vez).
    public static Extintor EnMano { get; private set; }

    [Header("En la mano")]
    [SerializeField] Vector3 posicionEnMano = new Vector3(0.3f, -0.55f, 0.6f);
    [SerializeField] Vector3 rotacionEnMano = new Vector3(10f, 0f, 0f);

    public string TextoInteraccion => "Recoger extintor";
    public bool PuedeInteractuar => EnMano == null;

    public void Interactuar()
    {
        Camera camara = Camera.main;
        if (camara == null || EnMano != null) return;

        EnMano = this;
        // Sin colliders: ya no se puede volver a recoger ni choca con nada mientras se lleva.
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        transform.SetParent(camara.transform, false);
        transform.localPosition = posicionEnMano;
        transform.localRotation = Quaternion.Euler(rotacionEnMano);
    }

    void OnDestroy()
    {
        if (EnMano == this) EnMano = null;
    }
}
