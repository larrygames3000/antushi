using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace WayuuQuiz
{
    public class QuizOptionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Header("UI Element References")]
        [SerializeField] private int optionIndex = 0;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image badgeImage;
        [SerializeField] private TextMeshProUGUI letterText;
        [SerializeField] private TextMeshProUGUI answerText;
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform rectTransform;

        [Header("Colors - Normal")]
        [SerializeField] private Color normalBgColor = new Color32(52, 37, 29, 235);
        [SerializeField] private Color normalFrameColor = new Color32(221, 164, 109, 255);
        [SerializeField] private Color normalBadgeColor = new Color32(132, 56, 32, 255);
        [SerializeField] private Color normalTextColor = new Color32(245, 230, 206, 255);

        [Header("Colors - Hover / Poke Proximate")]
        [SerializeField] private Color hoverBgColor = new Color32(75, 48, 35, 255);
        [SerializeField] private Color hoverFrameColor = new Color32(245, 230, 206, 255);

        [Header("Colors - Correct Feedback")]
        [SerializeField] private Color correctBgColor = new Color32(27, 94, 32, 250);
        [SerializeField] private Color correctFrameColor = new Color32(76, 175, 80, 255);
        [SerializeField] private Color correctBadgeColor = new Color32(46, 125, 50, 255);

        [Header("Colors - Incorrect Feedback")]
        [SerializeField] private Color incorrectBgColor = new Color32(142, 0, 0, 250);
        [SerializeField] private Color incorrectFrameColor = new Color32(229, 57, 53, 255);
        [SerializeField] private Color incorrectBadgeColor = new Color32(198, 40, 40, 255);

        private Action<int> _onSelectCallback;
        private bool _isInteractable = true;
        private bool _isHovered = false;
        private Vector3 _baseScale = Vector3.one;
        private Coroutine _scaleCoroutine;

        public int OptionIndex => optionIndex;

        internal void ApplyReadablePresentation()
        {
            normalBgColor = new Color32(63, 42, 31, 255);
            normalFrameColor = new Color32(224, 174, 118, 255);
            normalBadgeColor = new Color32(132, 56, 32, 255);
            normalTextColor = QuizManager.Cream;
            hoverBgColor = new Color32(94, 54, 35, 255);
            hoverFrameColor = QuizManager.Cream;
            correctBgColor = new Color32(30, 77, 45, 255);
            correctBadgeColor = new Color32(42, 99, 52, 255);
            incorrectBgColor = new Color32(115, 35, 31, 255);
            incorrectBadgeColor = new Color32(148, 46, 40, 255);

            QuizManager.ConfigureText(letterText, 35, 35, normalTextColor);
            QuizManager.ConfigureText(answerText, 31, 36, normalTextColor);
            if (TryGetComponent(out LayoutElement layout))
            {
                layout.minHeight = layout.preferredHeight = 94;
            }

            ApplyColors(normalBgColor, normalFrameColor, normalBadgeColor, normalTextColor);
        }

        private void Awake()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (button == null) button = GetComponent<Button>();
            if (rectTransform != null) _baseScale = rectTransform.localScale;

            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        public void Setup(int index, string letter, string text, Action<int> onSelectCallback)
        {
            optionIndex = index;
            _onSelectCallback = onSelectCallback;

            if (letterText != null) letterText.text = letter;
            if (answerText != null) answerText.text = text;

            ResetToNormal();
        }

        public void ResetToNormal()
        {
            _isInteractable = true;
            _isHovered = false;

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (button != null) button.interactable = true;

            ApplyColors(normalBgColor, normalFrameColor, normalBadgeColor, normalTextColor);

            if (rectTransform != null) rectTransform.localScale = _baseScale;
        }

        public void ApplyFeedback(int selectedIndex, int correctIndex)
        {
            _isInteractable = false;
            if (button != null) button.interactable = false;

            if (optionIndex == correctIndex)
            {
                // This option is the correct one (whether chosen or not)
                ApplyColors(correctBgColor, correctFrameColor, correctBadgeColor, Color.white);
                if (canvasGroup != null) canvasGroup.alpha = 1f;
                AnimateScale(1.03f, 0.15f);
            }
            else if (optionIndex == selectedIndex)
            {
                // Chosen by the user, but was incorrect
                ApplyColors(incorrectBgColor, incorrectFrameColor, incorrectBadgeColor, Color.white);
                if (canvasGroup != null) canvasGroup.alpha = 1f;
                AnimateScale(0.97f, 0.15f);
            }
            else
            {
                // Keep the other answers legible after the selection.
                ApplyColors(normalBgColor, normalFrameColor, normalBadgeColor, normalTextColor);
                AnimateScale(1f, 0.1f);
            }
        }

        private void ApplyColors(Color bg, Color frame, Color badge, Color text)
        {
            if (backgroundImage != null) backgroundImage.color = bg;
            if (frameImage != null) frameImage.color = frame;
            if (badgeImage != null) badgeImage.color = badge;
            if (answerText != null) answerText.color = text;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            HandleClick();
        }

        private void HandleClick()
        {
            if (!_isInteractable) return;
            _onSelectCallback?.Invoke(optionIndex);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isInteractable) return;
            _isHovered = true;
            if (backgroundImage != null) backgroundImage.color = hoverBgColor;
            if (frameImage != null) frameImage.color = hoverFrameColor;
            AnimateScale(1.025f, 0.12f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isInteractable) return;
            _isHovered = false;
            if (backgroundImage != null) backgroundImage.color = normalBgColor;
            if (frameImage != null) frameImage.color = normalFrameColor;
            AnimateScale(1f, 0.12f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_isInteractable) return;
            AnimateScale(0.98f, 0.08f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isInteractable) return;
            AnimateScale(_isHovered ? 1.025f : 1f, 0.08f);
        }

        private void AnimateScale(float targetScaleMult, float duration)
        {
            if (rectTransform == null) return;
            if (_scaleCoroutine != null) StopCoroutine(_scaleCoroutine);
            _scaleCoroutine = StartCoroutine(ScaleRoutine(rectTransform.localScale, _baseScale * targetScaleMult, duration));
        }

        private IEnumerator ScaleRoutine(Vector3 from, Vector3 to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (rectTransform != null) rectTransform.localScale = Vector3.Lerp(from, to, t);
                yield return null;
            }
            if (rectTransform != null) rectTransform.localScale = to;
            _scaleCoroutine = null;
        }
    }
}
