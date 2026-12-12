// Algo que el jugador puede usar con la tecla E (una persona atrapada, un pulsador...).
public interface IInteractuable
{
    // Lo que aparece en pantalla: "[E] " + TextoInteraccion.
    string TextoInteraccion { get; }

    // Falso cuando ya no se puede usar (por ejemplo, la persona ya fue rescatada).
    bool PuedeInteractuar { get; }

    void Interactuar();
}
