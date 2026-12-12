using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra en una esquina de la pantalla las misiones del simulacro y su estado mientras se juega.
// Usa las mismas misiones (IMision) que la pantalla de resultados. Se arma por código dentro del HUD.
public class PanelMisiones : MonoBehaviour
{
    [SerializeField] Canvas canvas;   // si se deja vacío, se usa el objeto "HUD"
    [SerializeField] Color colorCumplida = new Color(0.3f, 0.9f, 0.4f);
    [SerializeField] Color colorFallida = new Color(0.95f, 0.3f, 0.3f);
    [SerializeField] float segundosEntreActualizaciones = 0.25f;

    List<IMision> misiones;
    TextMeshProUGUI texto;
    float proximaActualizacion;

    void Start()
    {
        if (canvas == null)
        {
            GameObject hud = GameObject.Find("HUD");
            if (hud != null) canvas = hud.GetComponent<Canvas>();
        }
        if (canvas == null) return;

        // La misión de salvar heridas primero, igual que en los resultados.
        misiones = FindObjectsByType<MonoBehaviour>().OfType<IMision>()
            .OrderBy(m => m is GestorResultados ? 0 : 1).ToList();

        // Fondo semitransparente en la esquina superior derecha.
        var fondo = new GameObject("PanelMisiones", typeof(RectTransform));
        fondo.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)fondo.transform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-30f, -30f);
        rt.sizeDelta = new Vector2(780f, 60f + 50f * misiones.Count);
        var imagen = fondo.AddComponent<Image>();
        imagen.color = new Color(0f, 0f, 0f, 0.5f);
        imagen.raycastTarget = false;

        var go = new GameObject("Texto", typeof(RectTransform));
        go.layer = fondo.layer;
        var rtTexto = (RectTransform)go.transform;
        rtTexto.SetParent(rt, false);
        rtTexto.anchorMin = Vector2.zero;
        rtTexto.anchorMax = Vector2.one;
        rtTexto.offsetMin = new Vector2(20f, 12f);
        rtTexto.offsetMax = new Vector2(-20f, -12f);
        texto = go.AddComponent<TextMeshProUGUI>();
        texto.fontSize = 28f;
        texto.color = Color.white;
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.raycastTarget = false;

        Actualizar();
    }

    void Update()
    {
        if (texto == null || Time.unscaledTime < proximaActualizacion) return;
        proximaActualizacion = Time.unscaledTime + segundosEntreActualizaciones;
        Actualizar();
    }

    void Actualizar()
    {
        string verde = ColorUtility.ToHtmlStringRGB(colorCumplida), rojo = ColorUtility.ToHtmlStringRGB(colorFallida);
        int cumplidas = misiones.Count(m => m.MisionCumplida);

        var sb = new System.Text.StringBuilder($"<b>MISIONES ({cumplidas}/{misiones.Count})</b>\n");
        foreach (IMision m in misiones)
        {
            string detalle = string.IsNullOrEmpty(m.DetalleMision) ? "" : $" ({m.DetalleMision})";
            string linea = $"- {m.NombreMision}{detalle}";
            if (m.MisionCumplida) linea = $"<color=#{verde}>{linea}  OK</color>";
            else if (m.MisionFallida) linea = $"<color=#{rojo}><s>{linea}</s>  FALLIDA</color>";
            sb.AppendLine(linea);
        }
        texto.text = sb.ToString();
    }
}
