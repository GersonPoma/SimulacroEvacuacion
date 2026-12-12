// Una misión del simulacro. Cualquier script de la escena que la implemente aparece solo en los resultados.
public interface IMision
{
    string NombreMision { get; }
    bool MisionCumplida { get; }
    string DetalleMision { get; }   // por ejemplo "2 de 3", o vacío
}
