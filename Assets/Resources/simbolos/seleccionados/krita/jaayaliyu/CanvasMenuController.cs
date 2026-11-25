using System.Collections;
using UnityEngine;

public class CanvasMenuController : MonoBehaviour
{
    [Header("Configuración de Animación")]
    [Tooltip("Duración de la animación en segundos")]
    [SerializeField] private float animationDuration = 0.25f;

    [Tooltip("Curva de animación para suavizado o rebote")]
    [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Tooltip("¿El menú arranca cerrado al iniciar la escena?")]
    [SerializeField] private bool startClosed = true;

    [Header("Objetivo (Opcional)")]
    [Tooltip("Si deseas animar un contenedor hijo en lugar de todo el Canvas. Si se deja vacío, animará este mismo GameObject.")]
    [SerializeField] private Transform targetTransform;

    private Vector3 _originalScale;
    private Coroutine _currentAnimCoroutine;
    private bool _isOpen = false;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (targetTransform == null)
        {
            targetTransform = transform;
        }

        // Guarda la escala que configuraste en el editor (muy importante para World Space Canvas)
        _originalScale = targetTransform.localScale;
        if (_originalScale == Vector3.zero)
        {
            _originalScale = Vector3.one;
        }

        if (startClosed)
        {
            targetTransform.localScale = Vector3.zero;
            gameObject.SetActive(false);
            _isOpen = false;
        }
        else
        {
            targetTransform.localScale = _originalScale;
            _isOpen = true;
        }
    }

    /// <summary>
    /// Alterna entre abierto y cerrado (ideal para vincular al botón Poke).
    /// </summary>
    public void Toggle()
    {
        if (_isOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        if (_isOpen && gameObject.activeSelf) return;

        if (_currentAnimCoroutine != null)
        {
            StopCoroutine(_currentAnimCoroutine);
        }

        gameObject.SetActive(true);
        _currentAnimCoroutine = StartCoroutine(AnimateScale(targetTransform.localScale, _originalScale, true));
    }

    public void Close()
    {
        if (!isActiveAndEnabled) return;
        if (!_isOpen && !gameObject.activeSelf) return;

        if (_currentAnimCoroutine != null)
        {
            StopCoroutine(_currentAnimCoroutine);
        }

        _currentAnimCoroutine = StartCoroutine(AnimateScale(targetTransform.localScale, Vector3.zero, false));
    }

    private IEnumerator AnimateScale(Vector3 fromScale, Vector3 toScale, bool opening)
    {
        _isOpen = opening;
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime; // unscaled por si pausas el juego
            float t = Mathf.Clamp01(elapsed / animationDuration);
            float curveValue = scaleCurve.Evaluate(t);

            targetTransform.localScale = Vector3.LerpUnclamped(fromScale, toScale, curveValue);
            yield return null;
        }

        targetTransform.localScale = toScale;

        // Si terminó de cerrar, desactivamos el GameObject para ahorrar rendimiento
        if (!opening)
        {
            gameObject.SetActive(false);
        }

        _currentAnimCoroutine = null;
    }
}
