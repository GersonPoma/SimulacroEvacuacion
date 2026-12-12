using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Bloquea un tramo de escalera cuando el fuego llega a cierto piso: la escalera hace de chimenea,
// se llena de humo denso y aparece fuego en el descanso. Un NavMeshObstacle con carve corta el NavMesh
// y las personas recalculan su ruta (por ejemplo, hacia la escalera de emergencia).
// Va en un objeto ubicado en el centro del tramo a bloquear.
public class RutaBloqueada : MonoBehaviour
{
    [Header("Cuándo")]
    [Tooltip("Se bloquea cuando el fuego se propaga a un lugar a esta altura (el piso de abajo del incendio).")]
    [SerializeField] float alturaQueActiva = 9f;

    [Header("Qué")]
    [SerializeField] Vector3 tamano = new Vector3(5.7f, 2.8f, 12f);   // la caja que se bloquea, centrada en este objeto
    [SerializeField] Transform puntoFuego;           // dónde aparece el fuego (el descanso)
    [SerializeField] Fuego prefabFuego;
    [SerializeField] GameObject enlaceQueDesactivar; // el NavMeshLink de ese tramo, que si no seguiría cruzando
    [SerializeField] Material materialHumo;

    [Header("Humo denso")]
    [SerializeField] float danoDePie = 25f;
    [SerializeField] float danoAgachado = 15f;

    // Las rutas ya bloqueadas (SaludJugador revisa si el jugador está dentro de su humo).
    public static readonly List<RutaBloqueada> Activas = new List<RutaBloqueada>();

    bool bloqueada;

    // Avisa a quien le interese (por ejemplo, las señales de salida de esta escalera).
    public event System.Action AlBloquearse;

    void OnEnable()
    {
        PropagacionFuego.FuegoPropagado += AlPropagarse;
    }

    void OnDisable()
    {
        PropagacionFuego.FuegoPropagado -= AlPropagarse;
        Activas.Remove(this);
    }

    void AlPropagarse(Vector3 donde)
    {
        if (!bloqueada && Mathf.Abs(donde.y - alturaQueActiva) < 1f) Bloquear();
    }

    public void Bloquear()
    {
        if (bloqueada) return;
        bloqueada = true;
        Activas.Add(this);

        // Corta el NavMesh: las personas que iban por aquí buscan otro camino.
        var obstaculo = gameObject.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = tamano;
        obstaculo.carving = true;
        obstaculo.carveOnlyStationary = false;
        if (enlaceQueDesactivar != null) enlaceQueDesactivar.SetActive(false);

        if (prefabFuego != null && puntoFuego != null)
        {
            Fuego fuego = Instantiate(prefabFuego, puntoFuego.position, Quaternion.identity, transform);
            fuego.name = "Fuego_Escalera";
            fuego.Encender();
        }
        CrearHumoDenso();
        AlBloquearse?.Invoke();
        Debug.Log($"¡{name}: la escalera se llenó de humo y fuego, la ruta quedó bloqueada!");
    }

    public bool Contiene(Vector3 posicion) => new Bounds(transform.position, tamano).Contains(posicion);
    public float Dano(bool agachado) => agachado ? danoAgachado : danoDePie;

    // Nubes grandes de humo gris que llenan la caja bloqueada.
    void CrearHumoDenso()
    {
        var go = new GameObject("HumoDenso");
        go.transform.SetParent(transform, false);
        var humo = go.AddComponent<ParticleSystem>();
        humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = humo.main;
        principal.loop = true;
        principal.startLifetime = 6f;
        principal.startSpeed = 0.3f;
        principal.startSize = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        principal.startColor = new Color(0.2f, 0.2f, 0.2f, 0.6f);
        principal.maxParticles = 300;

        var emision = humo.emission;
        emision.rateOverTime = 40f;

        var forma = humo.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = tamano;

        var render = go.GetComponent<ParticleSystemRenderer>();
        if (materialHumo != null) render.sharedMaterial = materialHumo;
        humo.Play();
    }
}
