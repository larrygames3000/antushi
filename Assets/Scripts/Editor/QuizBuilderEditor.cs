using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using WayuuQuiz;
using Oculus.Interaction;

namespace WayuuQuiz.Editor
{
    [InitializeOnLoad]
    public static class QuizBuilderEditor
    {
        private const string FONT_PATH = "Assets/TextMesh Pro/Fonts/OriginalSurfer-Regular SDF.asset";
        private const string QUIZ_BG_PATH = "Assets/Sprites UI/Quiz.png";
        private const string ROUNDED_FILL_PATH = "Assets/Sprites UI/Quiz_Rounded_Fill.png";
        private const string ROUNDED_FRAME_PATH = "Assets/Sprites UI/Quiz_Rounded_Frame.png";
        private const string BADGE_FILL_PATH = "Assets/Sprites UI/Quiz_Badge_Fill.png";

        static QuizBuilderEditor()
        {
            EditorApplication.delayCall += () =>
            {
                BuildQuizInCurrentScene(false);
            };
        }

        [MenuItem("Wayuu/Construir Quiz en Escena UI")]
        public static void BuildQuizManual()
        {
            BuildQuizInCurrentScene(true);
        }

        public static void BuildQuizInCurrentScene(bool forceRebuild)
        {
            Scene activeScene = EditorSceneManager.GetActiveScene();
            if (!string.Equals(activeScene.name, "Ui", StringComparison.OrdinalIgnoreCase)
                || EditorApplication.isPlayingOrWillChangePlaymode) return;

            // Find existing Quiz or informaciones
            GameObject quizRoot = GameObject.Find("Quiz");
            if (quizRoot == null)
            {
                quizRoot = GameObject.Find("informaciones");
                if (quizRoot != null)
                {
                    quizRoot.name = "Quiz";
                }
            }

            if (quizRoot == null)
            {
                Debug.LogWarning("[QuizBuilder] No se encontró GameObject 'Quiz' ni 'informaciones' en la escena.");
                return;
            }

            // Unpack prefab instance if it is one so modifications save cleanly
            if (PrefabUtility.IsPartOfPrefabInstance(quizRoot))
            {
                PrefabUtility.UnpackPrefabInstance(quizRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            // Find Canvas under Quiz
            Canvas canvas = quizRoot.GetComponentInChildren<Canvas>(true);
            if (canvas == null)
            {
                Debug.LogError("[QuizBuilder] No se encontró Canvas dentro de Quiz.");
                return;
            }

            GameObject canvasGO = canvas.gameObject;
            canvasGO.name = "QuizCanvas";

            // Ensure Canvas is active
            canvasGO.SetActive(true);
            canvas.enabled = true;
            canvas.renderMode = RenderMode.WorldSpace;

            // Make sure CanvasMenuController is configured not to hide canvas immediately during editing
            global::CanvasMenuController menuController = canvasGO.GetComponent<global::CanvasMenuController>();
            if (menuController != null)
            {
                SerializedObject soMenu = new SerializedObject(menuController);
                SerializedProperty spStartClosed = soMenu.FindProperty("startClosed");
                if (spStartClosed != null) spStartClosed.boolValue = false;
                soMenu.ApplyModifiedProperties();
            }

            // Ensure GraphicRaycaster
            if (!canvasGO.TryGetComponent(out GraphicRaycaster raycaster))
            {
                raycaster = canvasGO.AddComponent<GraphicRaycaster>();
            }

            // Ensure PointableCanvas (Meta XR Poke Interaction)
            PointableCanvas pointableCanvas = canvasGO.GetComponent<PointableCanvas>();
            if (pointableCanvas == null)
            {
                pointableCanvas = canvasGO.AddComponent<PointableCanvas>();
            }
            pointableCanvas.InjectCanvas(canvas);

            // Load assets
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            Texture quizBgTex = AssetDatabase.LoadAssetAtPath<Texture>(QUIZ_BG_PATH);
            Sprite roundedFill = AssetDatabase.LoadAssetAtPath<Sprite>(ROUNDED_FILL_PATH);
            Sprite roundedFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ROUNDED_FRAME_PATH);
            Sprite badgeFill = AssetDatabase.LoadAssetAtPath<Sprite>(BADGE_FILL_PATH);

            if (font == null)
            {
                Debug.LogWarning($"[QuizBuilder] No se pudo cargar la fuente en {FONT_PATH}, usando default.");
            }

            // Check or update RawImage background
            RawImage rawImage = canvasGO.GetComponentInChildren<RawImage>(true);
            if (rawImage != null && quizBgTex != null)
            {
                rawImage.texture = quizBgTex;
                rawImage.color = Color.white;
                RectTransform rrt = rawImage.rectTransform;
                rrt.anchorMin = Vector2.zero;
                rrt.anchorMax = Vector2.one;
                rrt.offsetMin = Vector2.zero;
                rrt.offsetMax = Vector2.zero;
            }

            // Delete old missing prefabs or buttons that were removed
            for (int i = canvasGO.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasGO.transform.GetChild(i);
                if (child.name.StartsWith("Btn_Cerrar") || child.name.Contains("Missing Prefab"))
                {
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
            }

            // Check if QuestionPanel already exists
            Transform existingQPanel = canvasGO.transform.Find("QuestionPanel");
            if (existingQPanel != null && !forceRebuild)
            {
                Debug.Log("[QuizBuilder] QuestionPanel ya existe. Verificando QuizManager...");
                QuizManager existingQm = canvasGO.GetComponent<QuizManager>();
                if (existingQm != null)
                {
                    existingQm.EnsureDefaultQuestions();
                    return;
                }
            }

            // If rebuilding, destroy previous panels
            if (existingQPanel != null) Undo.DestroyObjectImmediate(existingQPanel.gameObject);
            Transform existingRPanel = canvasGO.transform.Find("ResultsPanel");
            if (existingRPanel != null) Undo.DestroyObjectImmediate(existingRPanel.gameObject);

            // -------------------------------------------------------------
            // 1. QUESTION PANEL
            // -------------------------------------------------------------
            GameObject qPanelGO = CreateUIObject("QuestionPanel", canvasGO.transform);
            RectTransform qPanelRT = qPanelGO.GetComponent<RectTransform>();
            SetStretch(qPanelRT);

            // A. Indicator Text ("Pregunta: 1 de 5")
            GameObject indicatorGO = CreateUIObject("IndicatorText", qPanelGO.transform);
            RectTransform indRT = indicatorGO.GetComponent<RectTransform>();
            SetAnchorTop(indRT, new Vector2(0, -185), new Vector2(740, 36));
            TextMeshProUGUI indTMP = indicatorGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(indTMP, font, "Pregunta: 1 de 5", 24, TextAlignmentOptions.Center, new Color32(221, 164, 109, 255), false);

            // B. Question Text
            GameObject qTextGO = CreateUIObject("QuestionText", qPanelGO.transform);
            RectTransform qTextRT = qTextGO.GetComponent<RectTransform>();
            SetAnchorTop(qTextRT, new Vector2(0, -230), new Vector2(740, 110));
            TextMeshProUGUI qTMP = qTextGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(qTMP, font, "¿Texto de la pregunta?", 26, TextAlignmentOptions.Top, new Color32(245, 230, 206, 255), true);
            qTMP.enableAutoSizing = true;
            qTMP.fontSizeMin = 18;
            qTMP.fontSizeMax = 26;

            // C. Feedback Text
            GameObject feedbackGO = CreateUIObject("FeedbackText", qPanelGO.transform);
            RectTransform fbRT = feedbackGO.GetComponent<RectTransform>();
            SetAnchorTop(fbRT, new Vector2(0, -352), new Vector2(740, 34));
            TextMeshProUGUI fbTMP = feedbackGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(fbTMP, font, "", 22, TextAlignmentOptions.Center, new Color32(76, 175, 80, 255), false);
            feedbackGO.SetActive(false);

            // D. Options Container (Vertical)
            GameObject optionsContainer = CreateUIObject("OptionsContainer", qPanelGO.transform);
            RectTransform ocRT = optionsContainer.GetComponent<RectTransform>();
            SetAnchorTop(ocRT, new Vector2(0, -392), new Vector2(740, 395));
            VerticalLayoutGroup vlg = optionsContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childAlignment = UnityEngine.TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Create 4 option buttons
            QuizOptionButton[] optionButtons = new QuizOptionButton[4];
            string[] letters = { "A", "B", "C", "D" };

            for (int i = 0; i < 4; i++)
            {
                optionButtons[i] = CreateOptionButton(
                    $"Option_{letters[i]}",
                    optionsContainer.transform,
                    i,
                    letters[i],
                    font,
                    roundedFill,
                    roundedFrame,
                    badgeFill
                );
            }

            // E. Next Button
            GameObject nextBtnGO = CreateUIObject("NextButton", qPanelGO.transform);
            RectTransform nextBtnRT = nextBtnGO.GetComponent<RectTransform>();
            SetAnchorTop(nextBtnRT, new Vector2(0, -815), new Vector2(340, 65));

            Image nextBg = nextBtnGO.AddComponent<Image>();
            nextBg.sprite = roundedFill;
            nextBg.type = Image.Type.Sliced;
            nextBg.color = new Color32(132, 56, 32, 255); // Wayuu red

            GameObject nextFrameGO = CreateUIObject("Frame", nextBtnGO.transform);
            SetStretch(nextFrameGO.GetComponent<RectTransform>());
            Image nextFrame = nextFrameGO.AddComponent<Image>();
            nextFrame.sprite = roundedFrame;
            nextFrame.type = Image.Type.Sliced;
            nextFrame.color = new Color32(221, 164, 109, 255); // Sand gold

            Button nextButton = nextBtnGO.AddComponent<Button>();
            nextButton.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = nextButton.colors;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            nextButton.colors = cb;

            GameObject nextTextGO = CreateUIObject("Text", nextBtnGO.transform);
            SetStretch(nextTextGO.GetComponent<RectTransform>());
            TextMeshProUGUI nextBtnTMP = nextTextGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(nextBtnTMP, font, "Siguiente", 24, TextAlignmentOptions.Center, new Color32(245, 230, 206, 255), true);
            nextBtnGO.SetActive(false);

            // -------------------------------------------------------------
            // 2. RESULTS PANEL
            // -------------------------------------------------------------
            GameObject rPanelGO = CreateUIObject("ResultsPanel", canvasGO.transform);
            RectTransform rPanelRT = rPanelGO.GetComponent<RectTransform>();
            SetStretch(rPanelRT);

            // Title: "¡Quiz completado!"
            GameObject rTitleGO = CreateUIObject("ResultsTitle", rPanelGO.transform);
            RectTransform rTitleRT = rTitleGO.GetComponent<RectTransform>();
            SetAnchorTop(rTitleRT, new Vector2(0, -200), new Vector2(740, 50));
            TextMeshProUGUI rTitleTMP = rTitleGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(rTitleTMP, font, "¡Quiz completado!", 36, TextAlignmentOptions.Center, new Color32(233, 189, 135, 255), true);

            // Separator line
            GameObject rSepGO = CreateUIObject("Separator", rPanelGO.transform);
            RectTransform rSepRT = rSepGO.GetComponent<RectTransform>();
            SetAnchorTop(rSepRT, new Vector2(0, -255), new Vector2(580, 4));
            Image rSepImg = rSepGO.AddComponent<Image>();
            rSepImg.color = new Color32(132, 56, 32, 255);

            // Card container for stats
            GameObject cardGO = CreateUIObject("StatsCard", rPanelGO.transform);
            RectTransform cardRT = cardGO.GetComponent<RectTransform>();
            SetAnchorTop(cardRT, new Vector2(0, -280), new Vector2(680, 260));

            Image cardBg = cardGO.AddComponent<Image>();
            cardBg.sprite = roundedFill;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = new Color32(42, 26, 19, 240);

            GameObject cardFrameGO = CreateUIObject("Frame", cardGO.transform);
            SetStretch(cardFrameGO.GetComponent<RectTransform>());
            Image cardFrame = cardFrameGO.AddComponent<Image>();
            cardFrame.sprite = roundedFrame;
            cardFrame.type = Image.Type.Sliced;
            cardFrame.color = new Color32(132, 56, 32, 255);

            VerticalLayoutGroup cardVlg = cardGO.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(25, 25, 22, 22);
            cardVlg.spacing = 12;
            cardVlg.childAlignment = UnityEngine.TextAnchor.MiddleCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = true;

            // Stats items
            TextMeshProUGUI scoreTMP = CreateCardItem("ScoreText", cardGO.transform, font, "Calificación final: 5 / 5", 28, new Color32(233, 189, 135, 255));
            TextMeshProUGUI percentTMP = CreateCardItem("PercentageText", cardGO.transform, font, "Porcentaje de aciertos: 100%", 24, new Color32(245, 230, 206, 255));
            TextMeshProUGUI correctTMP = CreateCardItem("CorrectCountText", cardGO.transform, font, "Respuestas correctas: 5", 22, new Color32(76, 175, 80, 255));
            TextMeshProUGUI incorrectTMP = CreateCardItem("IncorrectCountText", cardGO.transform, font, "Respuestas incorrectas: 0", 22, new Color32(239, 83, 80, 255));

            // Feedback result message
            GameObject rMsgGO = CreateUIObject("ResultMessage", rPanelGO.transform);
            RectTransform rMsgRT = rMsgGO.GetComponent<RectTransform>();
            SetAnchorTop(rMsgRT, new Vector2(0, -565), new Vector2(700, 100));
            TextMeshProUGUI rMsgTMP = rMsgGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(rMsgTMP, font, "¡Excelente trabajo! Has respondido correctamente 4 de 5 preguntas.", 24, TextAlignmentOptions.Center, new Color32(245, 230, 206, 255), true);
            rMsgTMP.enableAutoSizing = true;
            rMsgTMP.fontSizeMin = 18;
            rMsgTMP.fontSizeMax = 24;

            // Restart Button ("Volver a intentar")
            GameObject restartBtnGO = CreateUIObject("RestartButton", rPanelGO.transform);
            RectTransform restartBtnRT = restartBtnGO.GetComponent<RectTransform>();
            SetAnchorTop(restartBtnRT, new Vector2(0, -700), new Vector2(360, 70));

            Image restartBg = restartBtnGO.AddComponent<Image>();
            restartBg.sprite = roundedFill;
            restartBg.type = Image.Type.Sliced;
            restartBg.color = new Color32(132, 56, 32, 255);

            GameObject restartFrameGO = CreateUIObject("Frame", restartBtnGO.transform);
            SetStretch(restartFrameGO.GetComponent<RectTransform>());
            Image restartFrame = restartFrameGO.AddComponent<Image>();
            restartFrame.sprite = roundedFrame;
            restartFrame.type = Image.Type.Sliced;
            restartFrame.color = new Color32(221, 164, 109, 255);

            Button restartBtn = restartBtnGO.AddComponent<Button>();
            restartBtn.transition = Selectable.Transition.ColorTint;
            restartBtn.colors = cb;

            GameObject restartTextGO = CreateUIObject("Text", restartBtnGO.transform);
            SetStretch(restartTextGO.GetComponent<RectTransform>());
            TextMeshProUGUI restartBtnTMP = restartTextGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(restartBtnTMP, font, "Volver a intentar", 25, TextAlignmentOptions.Center, new Color32(245, 230, 206, 255), true);

            rPanelGO.SetActive(false);

            // -------------------------------------------------------------
            // 3. QUIZ MANAGER SETUP
            // -------------------------------------------------------------
            QuizManager qm = canvasGO.GetComponent<QuizManager>();
            if (qm == null) qm = canvasGO.AddComponent<QuizManager>();

            SerializedObject so = new SerializedObject(qm);
            so.FindProperty("quizCanvas").objectReferenceValue = canvas;
            so.FindProperty("questionPanel").objectReferenceValue = qPanelGO;
            so.FindProperty("resultsPanel").objectReferenceValue = rPanelGO;
            so.FindProperty("indicatorText").objectReferenceValue = indTMP;
            so.FindProperty("questionText").objectReferenceValue = qTMP;
            so.FindProperty("feedbackText").objectReferenceValue = fbTMP;

            SerializedProperty spOptions = so.FindProperty("optionButtons");
            spOptions.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                spOptions.GetArrayElementAtIndex(i).objectReferenceValue = optionButtons[i];
            }

            so.FindProperty("nextButton").objectReferenceValue = nextButton;
            so.FindProperty("nextButtonText").objectReferenceValue = nextBtnTMP;

            so.FindProperty("resultsTitleText").objectReferenceValue = rTitleTMP;
            so.FindProperty("correctCountText").objectReferenceValue = correctTMP;
            so.FindProperty("incorrectCountText").objectReferenceValue = incorrectTMP;
            so.FindProperty("scoreText").objectReferenceValue = scoreTMP;
            so.FindProperty("percentageText").objectReferenceValue = percentTMP;
            so.FindProperty("resultMessageText").objectReferenceValue = rMsgTMP;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;

            so.ApplyModifiedProperties();

            // Populate the questions
            qm.EnsureDefaultQuestions();

            // Save as Prefab
            try
            {
                string prefabPath = "Assets/Prefabs/Quiz.prefab";
                PrefabUtility.SaveAsPrefabAssetAndConnect(quizRoot, prefabPath, InteractionMode.AutomatedAction);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[QuizBuilder] Prefab save warning: " + ex.Message);
            }

            // Mark dirty and save scene
            EditorUtility.SetDirty(qm);
            EditorUtility.SetDirty(canvasGO);
            EditorUtility.SetDirty(quizRoot);
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[QuizBuilder] ¡Quiz construido e integrado exitosamente en Scene UI!");
        }

        private static QuizOptionButton CreateOptionButton(
            string name,
            Transform parent,
            int index,
            string letter,
            TMP_FontAsset font,
            Sprite roundedFill,
            Sprite roundedFrame,
            Sprite badgeFill)
        {
            GameObject btnGO = CreateUIObject(name, parent);
            RectTransform btnRT = btnGO.GetComponent<RectTransform>();
            LayoutElement le = btnGO.AddComponent<LayoutElement>();
            le.preferredHeight = 84;
            le.minHeight = 76;

            CanvasGroup cg = btnGO.AddComponent<CanvasGroup>();

            // Background
            Image bg = btnGO.AddComponent<Image>();
            bg.sprite = roundedFill;
            bg.type = Image.Type.Sliced;
            bg.color = new Color32(52, 37, 29, 235);

            // Frame
            GameObject frameGO = CreateUIObject("Frame", btnGO.transform);
            SetStretch(frameGO.GetComponent<RectTransform>());
            Image frame = frameGO.AddComponent<Image>();
            frame.sprite = roundedFrame;
            frame.type = Image.Type.Sliced;
            frame.color = new Color32(221, 164, 109, 255);

            // Badge for letter (A, B, C, D)
            GameObject badgeGO = CreateUIObject("LetterBadge", btnGO.transform);
            RectTransform badgeRT = badgeGO.GetComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(0, 0.5f);
            badgeRT.anchorMax = new Vector2(0, 0.5f);
            badgeRT.pivot = new Vector2(0, 0.5f);
            badgeRT.anchoredPosition = new Vector2(16, 0);
            badgeRT.sizeDelta = new Vector2(52, 52);

            Image badgeImg = badgeGO.AddComponent<Image>();
            badgeImg.sprite = badgeFill;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = new Color32(132, 56, 32, 255);

            GameObject badgeTextGO = CreateUIObject("Text", badgeGO.transform);
            SetStretch(badgeTextGO.GetComponent<RectTransform>());
            TextMeshProUGUI badgeTMP = badgeTextGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(badgeTMP, font, letter, 26, TextAlignmentOptions.Center, new Color32(245, 230, 206, 255), true);

            // Text for answer
            GameObject answerGO = CreateUIObject("AnswerText", btnGO.transform);
            RectTransform answerRT = answerGO.GetComponent<RectTransform>();
            answerRT.anchorMin = Vector2.zero;
            answerRT.anchorMax = Vector2.one;
            answerRT.pivot = new Vector2(0.5f, 0.5f);
            answerRT.offsetMin = new Vector2(82, 4);
            answerRT.offsetMax = new Vector2(-16, -4);

            TextMeshProUGUI answerTMP = answerGO.AddComponent<TextMeshProUGUI>();
            SetupTMP(answerTMP, font, $"Opción {letter}", 21, TextAlignmentOptions.Left, new Color32(245, 230, 206, 255), false);
            answerTMP.enableAutoSizing = true;
            answerTMP.fontSizeMin = 16;
            answerTMP.fontSizeMax = 22;

            Button btn = btnGO.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            QuizOptionButton qob = btnGO.AddComponent<QuizOptionButton>();
            SerializedObject so = new SerializedObject(qob);
            so.FindProperty("optionIndex").intValue = index;
            so.FindProperty("backgroundImage").objectReferenceValue = bg;
            so.FindProperty("frameImage").objectReferenceValue = frame;
            so.FindProperty("badgeImage").objectReferenceValue = badgeImg;
            so.FindProperty("letterText").objectReferenceValue = badgeTMP;
            so.FindProperty("answerText").objectReferenceValue = answerTMP;
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("rectTransform").objectReferenceValue = btnRT;
            so.ApplyModifiedProperties();

            return qob;
        }

        private static TextMeshProUGUI CreateCardItem(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = 30;
            le.preferredHeight = 36;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            SetupTMP(tmp, font, text, size, TextAlignmentOptions.Center, color, false);
            return tmp;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            if (go.layer < 0) go.layer = 5;
            return go;
        }

        private static void SetStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchorTop(RectTransform rt, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetupTMP(TextMeshProUGUI tmp, TMP_FontAsset font, string text, float size, TextAlignmentOptions align, Color color, bool bold)
        {
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            if (bold) tmp.fontStyle = FontStyles.Bold;
        }
    }
}
