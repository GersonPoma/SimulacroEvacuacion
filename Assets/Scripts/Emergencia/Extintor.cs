using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Un extintor que el jugador recoge con E. Al recogerlo queda en su mano (pegado a la cámara).
// Manteniendo el clic izquierdo lanza un chorro de polvo: con un raycast busca el fuego al que apunta
// y le quita fuerza. Los fuegos pequeños se apagan; los grandes no. La carga es limitada.
public class Extintor : MonoBehaviour, IInteractuable
{
    // El extintor que lleva el jugador (solo uno a la vez).
    public static Extintor EnMano { get; private set; }

    [Header("En la mano")]
    [SerializeField] Vector3 posicionEnMano = new Vector3(0.3f, -0.55f, 0.6f);
    [SerializeField] Vector3 rotacionEnMano = new Vector3(10f, 0f, 0f);

    [Header("Uso")]
    [SerializeField] InputAction accionUsar = new InputAction("UsarExtintor", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] InputAction accionSoltar = new InputAction("SoltarExtintor", InputActionType.Button, "<Keyboard>/g");
    [SerializeField] float alcance = 5f;
    [SerializeField] float anguloChorro = 15f;     // qué tan desviado puede estar el fuego del centro de la mira
    [SerializeField] float segundosDeCarga = 10f;
    [SerializeField] Transform salida;              // la boquilla, de donde sale el chorro
    [SerializeField] Material materialPolvo;        // material de las partículas del chorro

    ParticleSystem chorro;
    float carga;
    int capaOriginal;

    const string CapaMano = "Mano";   // lo que se lleva en la mano lo dibuja una cámara aparte, encima de todo

    public string TextoInteraccion => carga > 0f ? "Recoger extintor" : "Recoger extintor (vacío)";
    public bool PuedeInteractuar => EnMano == null;
    public float CargaRestante => carga / segundosDeCarga;   // de 0 a 1

    void Awake()
    {
        carga = segundosDeCarga;
        capaOriginal = gameObject.layer;
        if (salida == null) salida = transform.Find("Salida");
    }

    // Una cámara superpuesta (camera stack de URP) que solo dibuja la capa "Mano", encima de la cámara principal.
    // Así el extintor nunca se mete dentro de una pared aunque el jugador esté pegado a ella.
    static void PrepararCamaraMano(Camera principal)
    {
        int capa = LayerMask.NameToLayer(CapaMano);
        if (capa < 0 || principal.transform.Find("CamaraMano") != null) return;

        var go = new GameObject("CamaraMano");
        go.transform.SetParent(principal.transform, false);
        Camera camaraMano = go.AddComponent<Camera>();
        camaraMano.cullingMask = 1 << capa;
        camaraMano.fieldOfView = principal.fieldOfView;
        camaraMano.nearClipPlane = 0.01f;
        camaraMano.farClipPlane = 5f;
        camaraMano.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;

        principal.GetUniversalAdditionalCameraData().cameraStack.Add(camaraMano);
        principal.cullingMask &= ~(1 << capa);   // la principal ya no lo dibuja
    }

    // Cambia la capa del extintor y sus piezas (menos el chorro, que debe verse en el mundo normal).
    void CambiarCapa(int capa)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (chorro != null && t.IsChildOf(chorro.transform)) continue;
            t.gameObject.layer = capa;
        }
    }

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

        PrepararCamaraMano(camara);
        int capaMano = LayerMask.NameToLayer(CapaMano);
        if (capaMano >= 0) CambiarCapa(capaMano);

        if (chorro == null) CrearChorro();
        accionUsar.Enable();
        accionSoltar.Enable();
    }

    // Lo deja en el piso, frente al jugador, con la carga que le quedaba.
    void Soltar()
    {
        Transform camara = transform.parent;
        chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        accionUsar.Disable();
        accionSoltar.Disable();
        EnMano = null;

        // 0.8 m adelante, o menos si hay una pared más cerca.
        Vector3 direccion = Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized;
        float distancia = 0.8f;
        if (Physics.Raycast(camara.position, direccion, out RaycastHit pared, distancia + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            distancia = Mathf.Max(0f, pared.distance - 0.3f);
        Vector3 delante = camara.position + direccion * distancia;
        transform.SetParent(null);
        transform.rotation = Quaternion.Euler(0f, camara.eulerAngles.y, 0f);
        transform.position = Physics.Raycast(delante, Vector3.down, out RaycastHit piso, 3f, ~0, QueryTriggerInteraction.Ignore)
            ? piso.point
            : delante + Vector3.down * 1.5f;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = true;
        CambiarCapa(capaOriginal);   // vuelve a dibujarlo la cámara principal
    }

    void OnDisable()
    {
        accionUsar.Disable();
        accionSoltar.Disable();
    }

    void OnDestroy()
    {
        if (EnMano == this) EnMano = null;
    }

    void Update()
    {
        if (EnMano != this || chorro == null) return;

        if (accionSoltar.WasPressedThisFrame() && Time.timeScale > 0f)
        {
            Soltar();
            return;
        }

        bool usando = accionUsar.IsPressed() && carga > 0f && Time.timeScale > 0f;
        if (usando && !chorro.isEmitting) chorro.Play();
        if (!usando && chorro.isEmitting) chorro.Stop();
        if (!usando) return;

        carga -= Time.deltaTime;
        if (carga <= 0f) Debug.Log("El extintor se vació.");

        Fuego fuego = FuegoApuntado();
        if (fuego != null) fuego.RecibirExtintor(Time.deltaTime);
    }

    // El fuego encendido más alineado con la mirada del jugador, dentro del cono del chorro y del alcance,
    // siempre que un raycast confirme que no hay una pared en medio.
    Fuego FuegoApuntado()
    {
        Transform camara = Camera.main.transform;
        Fuego mejor = null;
        float mejorAngulo = anguloChorro;
        foreach (Fuego fuego in Fuego.Todos)
        {
            if (!fuego.Encendido) continue;
            Vector3 hacia = fuego.Centro - camara.position;
            if (hacia.magnitude > alcance) continue;
            float angulo = Vector3.Angle(camara.forward, hacia);
            if (angulo > mejorAngulo) continue;
            if (Physics.Raycast(camara.position, hacia.normalized, hacia.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;   // pared en medio

            mejor = fuego;
            mejorAngulo = angulo;
        }
        return mejor;
    }

    // Las partículas de polvo blanco que salen de la boquilla hacia adelante.
    void CrearChorro()
    {
        if (salida == null) salida = transform;
        var go = new GameObject("Chorro");
        go.transform.SetParent(salida, false);
        go.transform.localRotation = Quaternion.identity;
        chorro = go.AddComponent<ParticleSystem>();
        chorro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = chorro.main;
        principal.loop = true;
        principal.playOnAwake = false;
        principal.startLifetime = 0.5f;
        principal.startSpeed = alcance * 2f;
        principal.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        principal.startColor = new Color(1f, 1f, 1f, 0.6f);
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 500;

        var emision = chorro.emission;
        emision.rateOverTime = 150f;

        var forma = chorro.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 8f;
        forma.radius = 0.02f;

        var tamano = chorro.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 3f));

        var render = go.GetComponent<ParticleSystemRenderer>();
        if (materialPolvo != null) render.sharedMaterial = materialPolvo;
    }
}
