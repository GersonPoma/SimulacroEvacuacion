using System;
using UnityEngine;
using UnityEngine.Events;

public class GestorEmergencia : MonoBehaviour
{

    [SerializeField] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    // Las personas se suscriben aquí para enterarse de la alarma, sin conectarlas una por una.
    public static event Action EmergenciaIniciada;

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);        
    }

    public void IniciarEmergencia()
    {
        Debug.Log("!Empezo la emergencia!");
        alIniciarEmergencia.Invoke();
        EmergenciaIniciada?.Invoke();
    }
}
