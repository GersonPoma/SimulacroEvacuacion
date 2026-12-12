using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    [Header("Agacharse (mantener C)")]
    [SerializeField] InputAction accionAgacharse = new InputAction("Agacharse", InputActionType.Button, "<Keyboard>/c");
    [SerializeField] float alturaAgachado = 1f;          // altura de la cápsula agachado (de pie: la del CharacterController)
    [SerializeField] float camaraAgachado = 0.9f;        // altura de los ojos agachado
    [SerializeField] float velocidadAgachado = 1.6f;     // agachado no se puede correr
    [SerializeField] float rapidezTransicion = 8f;       // qué tan rápido baja y sube la cámara

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaDePie;
    float camaraDePie;

    public bool Agachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        camaraDePie = camara.localPosition.y;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        accionAgacharse.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        accionAgacharse.Disable();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Agacharse();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    // Mientras se mantiene C la cápsula se achica y la cámara baja. Al soltar se levanta solo si hay espacio arriba.
    void Agacharse()
    {
        bool quiere = accionAgacharse.IsPressed();
        if (quiere) Agachado = true;
        else if (Agachado && HayEspacioParaLevantarse()) Agachado = false;

        float altura = Agachado ? alturaAgachado : alturaDePie;
        controlador.height = altura;
        controlador.center = new Vector3(0f, altura / 2f, 0f);   // los pies siguen en el mismo lugar

        Vector3 posCamara = camara.localPosition;
        posCamara.y = Mathf.Lerp(posCamara.y, Agachado ? camaraAgachado : camaraDePie, rapidezTransicion * Time.deltaTime);
        camara.localPosition = posCamara;
    }

    bool HayEspacioParaLevantarse()
    {
        float radio = controlador.radius * 0.9f;
        Vector3 desde = transform.position + Vector3.up * (alturaAgachado - controlador.radius);
        return !Physics.SphereCast(desde, radio, Vector3.up, out _, alturaDePie - alturaAgachado, ~0, QueryTriggerInteraction.Ignore);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        float velocidad = Agachado ? velocidadAgachado
                        : accionCorrer.action.IsPressed() ? velocidadCorrer : velocidadCaminar;

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}