using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Cuando empieza el fuego, cada cierto tiempo aparece un fuego nuevo (pequeño) en el punto libre más
// cercano a algún fuego que siga encendido. Los puntos posibles son los hijos de "puntos".
// Si se apagan los fuegos pequeños a tiempo, la propagación desde ellos se frena.
public class PropagacionFuego : MonoBehaviour
{
    // Avisa dónde apareció cada fuego nuevo (por ejemplo, para bloquear una ruta cuando el fuego baja de piso).
    public static event System.Action<Vector3> FuegoPropagado;

    [SerializeField] Fuego prefabFuego;
    [SerializeField] Transform puntos;              // padre con los lugares donde puede aparecer fuego
    [SerializeField] float segundosEntreFuegos = 20f;
    [SerializeField] int maximoFuegos = 8;          // contando los fuegos que ya estaban en la escena
    [SerializeField] float escalaFuegoNuevo = 0.5f;

    readonly List<Transform> libres = new List<Transform>();

    void Awake()
    {
        if (puntos == null) puntos = transform;
        foreach (Transform punto in puntos) libres.Add(punto);
    }

    void OnEnable()
    {
        GestorEmergencia.FuegoEmpezo += EmpezarPropagacion;
    }

    void OnDisable()
    {
        GestorEmergencia.FuegoEmpezo -= EmpezarPropagacion;
    }

    void EmpezarPropagacion()
    {
        StartCoroutine(Propagar());
    }

    IEnumerator Propagar()
    {
        while (Fuego.Todos.Count < maximoFuegos && libres.Count > 0)
        {
            yield return new WaitForSeconds(segundosEntreFuegos);

            Transform punto = PuntoMasCercanoAlFuego();
            if (punto == null) continue;   // no queda ningún fuego encendido del que propagarse
            libres.Remove(punto);

            Fuego nuevo = Instantiate(prefabFuego, punto.position, Quaternion.identity, punto);
            nuevo.name = "Fuego_Propagado_" + punto.name;
            nuevo.ConfigurarComoPequeno(escalaFuegoNuevo);
            nuevo.Encender();
            Debug.Log("El fuego se propagó a " + punto.name + ".");
            FuegoPropagado?.Invoke(punto.position);
        }
    }

    // El punto libre que está más cerca de algún fuego encendido (contando la distancia vertical triple).
    Transform PuntoMasCercanoAlFuego()
    {
        Transform mejor = null;
        float mejorDistancia = float.MaxValue;
        foreach (Fuego fuego in Fuego.Todos)
        {
            if (!fuego.Encendido) continue;
            foreach (Transform punto in libres)
            {
                // La distancia vertical pesa el triple: el fuego se extiende primero por su propio piso.
                Vector3 dif = punto.position - fuego.transform.position;
                float d = new Vector2(dif.x, dif.z).magnitude + Mathf.Abs(dif.y) * 3f;
                if (d < mejorDistancia)
                {
                    mejorDistancia = d;
                    mejor = punto;
                }
            }
        }
        return mejor;
    }
}
