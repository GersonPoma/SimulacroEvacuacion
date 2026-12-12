using UnityEngine;

// Pulsador de alarma en la pared. Cuando el jugador ya sabe del fuego (lo vio o escuchó el grito), lo activa con E y suena la alarma.
public class Pulsador : MonoBehaviour, IInteractuable
{
    public string TextoInteraccion => "Activar alarma";

    public bool PuedeInteractuar
    {
        get
        {
            GestorEmergencia gestor = GestorEmergencia.Instancia;
            return gestor != null && gestor.JugadorAvisado && !gestor.AlarmaSonando;
        }
    }

    public void Interactuar()
    {
        if (PuedeInteractuar) GestorEmergencia.Instancia.SonarAlarma(true);
    }
}
