// Una misión del simulacro. Cualquier script de la escena que la implemente aparece solo
// en el panel de misiones y en los resultados.
public interface IMision
{
    string NombreMision { get; }
    bool MisionCumplida { get; }
    bool MisionFallida { get; }     // ya no se puede cumplir
    string DetalleMision { get; }   // por ejemplo "2 de 3", o vacío
}
