using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Presenta el estado de Progreso. Los botones de lectura siguen registrando
// cada pilar mediante los métodos públicos de PilarProgreso.
public class MisionRancheriaUI : MonoBehaviour
{
    [SerializeField] private PilarProgreso progreso;
    [SerializeField] private Transform vista;
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup grupo;
    [SerializeField] private TMP_Text titulo;
    [SerializeField] private TMP_Text objetivos;
    [SerializeField] private TMP_Text contador;
    [SerializeField] private Image barraProgreso;
    [SerializeField] private GameObject contenedorBarra;
    [SerializeField] private GameObject canvasHUD;
    [SerializeField] private GameObject botonFinal;
    [SerializeField] private GameObject quizPrefab;

    private enum Etapa { Exploracion, Descubrimiento, Desafio, Quiz }
    private Etapa etapa;
    private Vector2 posicion;
    private Coroutine transicion;
    private int ultimoEstadoVisual = -1;

    private void Awake()
    {
        if (canvasHUD == null && panel != null)
        {
            Canvas parentCanvas = panel.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null) canvasHUD = parentCanvas.gameObject;
        }

        if (contenedorBarra == null && barraProgreso != null && barraProgreso.transform.parent != null)
            contenedorBarra = barraProgreso.transform.parent.gameObject;
    }

    private void Start()
    {
        if (panel != null) posicion = panel.anchoredPosition;
        if (botonFinal != null) botonFinal.SetActive(false);

        if (progreso != null)
            progreso.ProgresoCambiado += Refrescar;

        Refrescar();
        transicion = StartCoroutine(Deslizar(true));
    }

    private void OnDestroy()
    {
        if (progreso != null) progreso.ProgresoCambiado -= Refrescar;
    }

    private void Refrescar()
    {
        if (etapa != Etapa.Exploracion || progreso == null) return;

        int estadoActual = ObtenerMascaraEstado();
        if (estadoActual != ultimoEstadoVisual)
        {
            ultimoEstadoVisual = estadoActual;
            EscribirExploracion();
        }

        if (progreso.Completados < 5) return;

        etapa = Etapa.Descubrimiento;
        if (transicion != null) StopCoroutine(transicion);
        StartCoroutine(Descubrir());
    }

    private int ObtenerMascaraEstado()
    {
        int mascara = 0;
        for (int i = 1; i <= 5; i++)
        {
            if (progreso.EstaCompleto(i))
                mascara |= 1 << (i - 1);
        }
        return mascara;
    }

    private void EscribirExploracion()
    {
        int completados = progreso.Completados;

        if (titulo != null)
            titulo.text = "Recorre la ranchería";

        string lista = $"Presiona el botón de cada pilar y lee atentamente la información ({completados}/5).";
        for (int numero = 1; numero <= 5; numero++)
        {
            lista += progreso.EstaCompleto(numero)
                ? $"\n<color=#81C784>[x]  Pilar {numero} completado</color>"
                : $"\n[  ]  Pilar {numero}";
        }

        if (objetivos != null)
            objetivos.text = lista;

        if (contador != null)
            contador.text = $"{completados}/5";

        if (contenedorBarra != null && !contenedorBarra.activeSelf)
            contenedorBarra.SetActive(true);

        if (barraProgreso != null)
            barraProgreso.fillAmount = completados / 5f;
    }

    private IEnumerator Descubrir()
    {
        grupo.alpha = 1;
        panel.anchoredPosition = posicion;
        yield return new WaitForSecondsRealtime(0.7f);
        yield return Deslizar(false);

        if (contenedorBarra != null) contenedorBarra.SetActive(false);
        if (contador != null) contador.text = "5/5";

        titulo.text = "¡Acaba de aparecer un sexto pilar!";
        objetivos.text = "";
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 108f);
        yield return Deslizar(true);
        yield return new WaitForSecondsRealtime(2f);
        yield return Deslizar(false);

        titulo.text = "Completa el desafío final";
        objetivos.text = "Presiona el botón del sexto pilar.\nLee las instrucciones y completa el quiz sobre la cultura Wayuu.";
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 210f);
        yield return Deslizar(true);

        etapa = Etapa.Desafio;
        if (botonFinal != null) botonFinal.SetActive(true);
    }

    public void AbrirQuiz()
    {
        if (etapa != Etapa.Desafio || progreso == null || progreso.Completados < 5) return;
        etapa = Etapa.Quiz;
        if (botonFinal != null) botonFinal.SetActive(false);
        StartCoroutine(PresentarQuiz());
    }

    private IEnumerator PresentarQuiz()
    {
        yield return Deslizar(false);
        if (panel != null) panel.gameObject.SetActive(false);
        if (canvasHUD != null) canvasHUD.SetActive(false);

        // Fijar el cuestionario en el mundo permite acercar la mano sin que el panel se aleje.
        var quiz = Instantiate(quizPrefab, vista.position, Quaternion.Euler(0, vista.eulerAngles.y, 0));
        Canvas quizCanvas = quiz.GetComponentInChildren<Canvas>();
        if (quizCanvas != null && vista != null)
            quizCanvas.worldCamera = vista.GetComponent<Camera>();
    }

    private IEnumerator Deslizar(bool entrar)
    {
        const float duracion = 0.22f;
        for (float t = 0; t < duracion; t += Time.unscaledDeltaTime)
        {
            float avance = Mathf.SmoothStep(0, 1, t / duracion);
            float alpha = entrar ? avance : 1 - avance;
            grupo.alpha = alpha;
            panel.anchoredPosition = posicion + Vector2.left * (24 * (1 - alpha));
            yield return null;
        }
        grupo.alpha = entrar ? 1 : 0;
        panel.anchoredPosition = entrar ? posicion : posicion + Vector2.left * 24;
    }
}
