using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if OCULUS_INTERACTION_PRESENT || true
using Oculus.Interaction;
#endif

namespace WayuuQuiz
{
    [System.Serializable]
    public class QuizQuestion
    {
        [TextArea(2, 4)]
        public string questionText;
        public string[] options = new string[4];
        [Tooltip("0 = A, 1 = B, 2 = C, 3 = D")]
        public int correctIndex;
    }

    public class QuizManager : MonoBehaviour
    {
        internal static readonly Color32 Cream = new Color32(255, 245, 225, 255);
        private static readonly Color32 Gold = new Color32(255, 212, 154, 255);
        private static readonly Color32 Mint = new Color32(185, 247, 181, 255);
        private static readonly Color32 Coral = new Color32(255, 192, 175, 255);

        [Header("Canvas & Paneles")]
        [SerializeField] private Canvas quizCanvas;
        [SerializeField] private GameObject questionPanel;
        [SerializeField] private GameObject resultsPanel;

        [Header("Encabezado & Pregunta")]
        [SerializeField] private TextMeshProUGUI indicatorText;
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private TextMeshProUGUI feedbackText;

        [Header("Botones de Opciones")]
        [SerializeField] private QuizOptionButton[] optionButtons = new QuizOptionButton[4];

        [Header("Navegación")]
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI nextButtonText;

        [Header("Pantalla de Resultados")]
        [SerializeField] private TextMeshProUGUI resultsTitleText;
        [SerializeField] private TextMeshProUGUI correctCountText;
        [SerializeField] private TextMeshProUGUI incorrectCountText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI percentageText;
        [SerializeField] private TextMeshProUGUI resultMessageText;
        [SerializeField] private Button restartButton;

        [Header("Banco de Preguntas")]
        [SerializeField] private List<QuizQuestion> questions = new List<QuizQuestion>();

        private int _currentQuestionIndex = 0;
        private int _correctCount = 0;
        private bool _isAnswered = false;
        private bool _showingInstructions;

        public int CurrentQuestionIndex => _currentQuestionIndex;
        public int CorrectCount => _correctCount;
        public int TotalQuestions => questions.Count;

        private void Awake()
        {
            EnsureDefaultQuestions();
            EnsurePokeInteractionSupport();
            ApplyReadablePresentation();
        }

        private void Start()
        {
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(OnNextButtonClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartQuiz);
            }

            ShowInstructions();
        }

        private void EnsurePokeInteractionSupport()
        {
            if (quizCanvas == null)
            {
                quizCanvas = GetComponentInParent<Canvas>();
                if (quizCanvas == null) quizCanvas = GetComponent<Canvas>();
            }

            if (quizCanvas != null)
            {
                // Ensure GraphicRaycaster exists
                if (!quizCanvas.TryGetComponent(out GraphicRaycaster raycaster))
                {
                    quizCanvas.gameObject.AddComponent<GraphicRaycaster>();
                }

                // Ensure PointableCanvas exists for Meta XR Poke & Ray interaction
                if (!quizCanvas.TryGetComponent(out PointableCanvas pointableCanvas))
                {
                    pointableCanvas = quizCanvas.gameObject.AddComponent<PointableCanvas>();
                    pointableCanvas.InjectCanvas(quizCanvas);
                }
            }
        }

        public void ApplyReadablePresentation()
        {
            ConfigureText(indicatorText, 36, 36, Gold);
            ConfigureText(questionText, 36, 44, Cream);
            ConfigureText(feedbackText, 28, 32, Cream);
            ConfigureText(nextButtonText, 36, 36, Cream);
            ConfigureText(resultsTitleText, 48, 48, Gold);
            ConfigureText(scoreText, 36, 36, Gold);
            ConfigureText(percentageText, 32, 32, Cream);
            ConfigureText(correctCountText, 32, 32, Mint);
            ConfigureText(incorrectCountText, 32, 32, Coral);
            ConfigureText(resultMessageText, 32, 36, Cream);
            if (restartButton != null)
            {
                ConfigureText(restartButton.GetComponentInChildren<TextMeshProUGUI>(true), 36, 36, Cream);
            }

            PlaceBelowHeader(indicatorText?.rectTransform, 800, 182, 45);
            PlaceBelowHeader(questionText?.rectTransform, 800, 230, 144);
            PlaceBelowHeader(feedbackText?.rectTransform, 800, 791, 58);
            PlaceBelowHeader(nextButton?.transform as RectTransform, 440, 850, 73);
            PlaceBelowHeader(resultsTitleText?.rectTransform, 800, 204, 64);
            PlaceBelowHeader(resultsPanel?.transform.Find("Separator") as RectTransform, 600, 275, 4);
            PlaceBelowHeader(resultMessageText?.rectTransform, 780, 580, 170);
            PlaceBelowHeader(restartButton?.transform as RectTransform, 460, 775, 78);

            var statsCard = scoreText != null ? scoreText.transform.parent as RectTransform : null;
            PlaceBelowHeader(statsCard, 740, 296, 265);
            if (statsCard != null && statsCard.Find("Frame") is RectTransform frame)
            {
                if (!frame.TryGetComponent(out LayoutElement decoration))
                    decoration = frame.gameObject.AddComponent<LayoutElement>();
                decoration.ignoreLayout = true;
            }

            foreach (QuizOptionButton option in optionButtons)
            {
                if (option != null) option.ApplyReadablePresentation();
            }

            if (optionButtons.Length > 0 && optionButtons[0] != null
                && optionButtons[0].transform.parent is RectTransform options)
            {
                PlaceBelowHeader(options, 800, 376, 412);
                if (options.TryGetComponent(out VerticalLayoutGroup layout))
                {
                    layout.spacing = 10;
                    layout.childControlHeight = true;
                    layout.childForceExpandHeight = false;
                }
            }
        }

        internal static void ConfigureText(TextMeshProUGUI text, float minSize, float maxSize, Color32 color)
        {
            if (text == null) return;

            text.fontStyle &= ~FontStyles.Bold;
            text.fontSize = maxSize;
            text.fontSizeMin = minSize;
            text.fontSizeMax = maxSize;
            text.enableAutoSizing = minSize < maxSize;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
        }

        private static void PlaceBelowHeader(RectTransform rect, float width, float top, float height)
        {
            if (rect == null) return;

            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        public void EnsureDefaultQuestions()
        {
            if (questions != null && questions.Count == 5) return;

            questions = new List<QuizQuestion>
            {
                new QuizQuestion
                {
                    questionText = "¿Qué elementos conecta la transmisión del eiruku a través de la madre?",
                    options = new string[]
                    {
                        "La identidad familiar, los ancestros, los símbolos y el territorio.",
                        "Las actividades comerciales y las prácticas agrícolas.",
                        "La medicina tradicional y las fuentes de agua.",
                        "Las viviendas y los relatos mitológicos."
                    },
                    correctIndex = 0 // A
                },
                new QuizQuestion
                {
                    questionText = "¿Cuál de los siguientes elementos es mencionado como parte del territorio ancestral wayuu?",
                    options = new string[]
                    {
                        "Los centros comerciales.",
                        "Los cementerios familiares.",
                        "Las ciudades industriales.",
                        "Los monumentos modernos."
                    },
                    correctIndex = 1 // B
                },
                new QuizQuestion
                {
                    questionText = "¿Qué relación explican los relatos tradicionales en la mitología wayuu?",
                    options = new string[]
                    {
                        "La relación entre comercio y tecnología.",
                        "La relación entre vivienda y economía.",
                        "El origen de la vida y su relación con la naturaleza.",
                        "La relación entre educación y modernidad."
                    },
                    correctIndex = 2 // C
                },
                new QuizQuestion
                {
                    questionText = "¿Cuál de estas prácticas contribuye a mantener viva la cultura wayuu?",
                    options = new string[]
                    {
                        "La sustitución de las prácticas comunitarias.",
                        "El abandono de la tradición oral.",
                        "La eliminación de los conocimientos ancestrales.",
                        "El tejido, la medicina tradicional y la oralidad."
                    },
                    correctIndex = 3 // D
                },
                new QuizQuestion
                {
                    questionText = "¿Qué pueden hacer las nuevas generaciones para fortalecer su identidad cultural?",
                    options = new string[]
                    {
                        "Alejarse de las tradiciones ancestrales.",
                        "Fortalecerla mediante la educación, la tradición y la tecnología.",
                        "Abandonar la transmisión de saberes.",
                        "Dejar de utilizar su lengua ancestral."
                    },
                    correctIndex = 1 // B
                }
            };
        }

        private void ShowInstructions()
        {
            _showingInstructions = true;
            resultsPanel.SetActive(false);
            questionPanel.SetActive(true);
            indicatorText.text = "Desafío final";
            questionText.text = $"Responde {questions.Count} preguntas sobre la cultura Wayuu. Al terminar verás tu puntaje.";
            feedbackText.gameObject.SetActive(false);
            foreach (var option in optionButtons) option.gameObject.SetActive(false);
            nextButtonText.text = "Comenzar";
            nextButton.gameObject.SetActive(true);
        }

        public void StartQuiz()
        {
            _showingInstructions = false;
            foreach (var option in optionButtons) option.gameObject.SetActive(true);
            _currentQuestionIndex = 0;
            _correctCount = 0;
            _isAnswered = false;

            if (resultsPanel != null) resultsPanel.SetActive(false);
            if (questionPanel != null) questionPanel.SetActive(true);

            LoadQuestion(_currentQuestionIndex);
        }

        public void LoadQuestion(int index)
        {
            if (index < 0 || index >= questions.Count) return;

            _currentQuestionIndex = index;
            _isAnswered = false;

            QuizQuestion q = questions[index];

            // Indicator
            if (indicatorText != null)
            {
                indicatorText.text = $"Pregunta: {index + 1} de {questions.Count}";
            }

            // Question text
            if (questionText != null)
            {
                questionText.text = q.questionText;
            }

            // Clear feedback
            if (feedbackText != null)
            {
                feedbackText.text = "";
                feedbackText.gameObject.SetActive(false);
            }

            // Hide Next button
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(false);
            }

            // Setup the 4 option buttons
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null && i < q.options.Length)
                {
                    optionButtons[i].Setup(i, letters[i], q.options[i], OnOptionSelected);
                }
            }
        }

        private void OnOptionSelected(int selectedIndex)
        {
            if (_isAnswered) return;
            _isAnswered = true;

            int correctIndex = questions[_currentQuestionIndex].correctIndex;
            bool isCorrect = (selectedIndex == correctIndex);

            if (isCorrect)
            {
                _correctCount++;
                if (feedbackText != null)
                {
                    feedbackText.text = "¡Correcto! Excelente elección.";
                    feedbackText.color = Mint;
                    feedbackText.gameObject.SetActive(true);
                }
            }
            else
            {
                char correctLetter = (char)('A' + correctIndex);
                if (feedbackText != null)
                {
                    feedbackText.text = $"Incorrecto. La respuesta correcta era la opción {correctLetter}.";
                    feedbackText.color = Coral;
                    feedbackText.gameObject.SetActive(true);
                }
            }

            // Update all button visuals
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null)
                {
                    optionButtons[i].ApplyFeedback(selectedIndex, correctIndex);
                }
            }

            // Reveal Next Button
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                if (nextButtonText != null)
                {
                    bool isLast = (_currentQuestionIndex >= questions.Count - 1);
                    nextButtonText.text = isLast ? "Ver resultados" : "Siguiente";
                }
            }
        }

        public void OnNextButtonClicked()
        {
            if (_showingInstructions) { StartQuiz(); return; }
            if (!_isAnswered) return;
            if (_currentQuestionIndex < questions.Count - 1)
            {
                _currentQuestionIndex++;
                LoadQuestion(_currentQuestionIndex);
            }
            else
            {
                ShowResults();
            }
        }

        public void ShowResults()
        {
            if (questionPanel != null) questionPanel.SetActive(false);
            if (resultsPanel != null) resultsPanel.SetActive(true);

            int total = questions.Count;
            int incorrect = total - _correctCount;
            float percentage = ((float)_correctCount / total) * 100f;

            if (resultsTitleText != null)
            {
                resultsTitleText.text = "¡Quiz completado!";
            }

            if (correctCountText != null)
            {
                correctCountText.text = $"Respuestas correctas: {_correctCount}";
            }

            if (incorrectCountText != null)
            {
                incorrectCountText.text = $"Respuestas incorrectas: {incorrect}";
            }

            if (scoreText != null)
            {
                scoreText.text = $"Puntaje: {_correctCount}/{total}";
            }

            if (percentageText != null)
            {
                percentageText.text = $"Porcentaje de aciertos: {Mathf.RoundToInt(percentage)}%";
            }

            if (resultMessageText != null)
            {
                resultMessageText.text = _correctCount >= 4
                    ? "¡Gran trabajo! Comparte lo que aprendiste sobre la cultura Wayuu y ayuda a transmitir su memoria."
                    : _correctCount == 3
                        ? "¡Buen esfuerzo! Sigue explorando la ranchería para conocer más sobre la cultura Wayuu."
                        : "¡Sigue aprendiendo! Lo harás mejor la próxima vez.";
            }
        }

        public void RestartQuiz()
        {
            StartQuiz();
        }
    }
}
