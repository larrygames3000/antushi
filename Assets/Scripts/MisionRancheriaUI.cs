using System.Collections;
using TMPro;
using UnityEngine;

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
    [SerializeField] private GameObject botonFinal;
    [SerializeField] private GameObject quizPrefab;

    private enum Etapa { Exploracion, Descubrimiento, Desafio, Quiz }
    private Etapa etapa;
    private Vector2 posicion;
    private Coroutine transicion;

    private void Start()
    {
        posicion = panel.anchoredPosition;
        botonFinal.SetActive(false);
        progreso.ProgresoCambiado += Refrescar;
        EscribirExploracion();
        transicion = StartCoroutine(Deslizar(true));
        Refrescar();
    }

    private void OnDestroy()
    {
        if (progreso) progreso.ProgresoCambiado -= Refrescar;
    }

    private void Refrescar()
    {
        if (etapa != Etapa.Exploracion) return;
        EscribirExploracion();
        if (!progreso.SextoDesbloqueado) return;
        etapa = Etapa.Descubrimiento;
        if (transicion != null) StopCoroutine(transicion);
        StartCoroutine(Descubrir());
    }

    private void EscribirExploracion()
    {
        titulo.text = "Recorre la ranchería";
        string lista = $"Presiona el botón de cada pilar y lee atentamente la información ({progreso.Completados}/5).";
        for (int numero = 1; numero <= 5; numero++)
        {
            lista += progreso.EstaCompleto(numero)
                ? $"\n<color=#F6E6CE99>[x]  Pilar {numero}</color>"
                : $"\n[  ]  Pilar {numero}";
        }
        objetivos.text = lista;
    }

    private IEnumerator Descubrir()
    {
        grupo.alpha = 1;
        panel.anchoredPosition = posicion;
        yield return new WaitForSecondsRealtime(0.7f);
        yield return Deslizar(false);
        titulo.text = "¡Acaba de aparecer un sexto pilar!";
        objetivos.text = "";
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 100);
        yield return Deslizar(true);
        yield return new WaitForSecondsRealtime(2);
        yield return Deslizar(false);
        titulo.text = "Completa el desafío final";
        objetivos.text = "Presiona el botón del sexto pilar.\nLee las instrucciones y completa el quiz sobre la cultura Wayuu.";
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 204);
        yield return Deslizar(true);
        etapa = Etapa.Desafio;
        botonFinal.SetActive(true);
    }

    public void AbrirQuiz()
    {
        if (etapa != Etapa.Desafio || !progreso.SextoDesbloqueado) return;
        etapa = Etapa.Quiz;
        botonFinal.SetActive(false);
        StartCoroutine(PresentarQuiz());
    }

    private IEnumerator PresentarQuiz()
    {
        yield return Deslizar(false);
        panel.gameObject.SetActive(false);
        // Fijar el cuestionario en el mundo permite acercar la mano sin que el panel se aleje.
        var quiz = Instantiate(quizPrefab, vista.position, Quaternion.Euler(0, vista.eulerAngles.y, 0));
        quiz.GetComponentInChildren<Canvas>().worldCamera = vista.GetComponent<Camera>();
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
