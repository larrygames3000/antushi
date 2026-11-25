using UnityEngine;

/// <summary>
/// Ubica el Canvas de progreso en espacio de mundo frente al jugador en VR
/// usando seguimiento horizontal diferido (lazy yaw follow) para evitar que
/// quede fijo en una esquina del visor ni obstruya la exploración.
/// </summary>
public class HUDProgresoVR : MonoBehaviour
{
    [Header("Referencia de cámara XR")]
    [SerializeField] private Transform vista;

    [Header("Ubicación cómoda en VR")]
    [SerializeField] private float distancia = 1.55f;
    [SerializeField] private float desplazamientoVertical = -0.28f;
    [SerializeField] private float desplazamientoLateral = 0f;
    [SerializeField] private float inclinacionLectura = 12f;

    [Header("Zona muerta y suavizado")]
    [SerializeField] private float anguloUmbral = 36f;
    [SerializeField] private float distanciaUmbral = 0.45f;
    [SerializeField] private float velocidadSeguimiento = 5f;

    private Vector3 posicionObjetivo;
    private Quaternion rotacionObjetivo;
    private bool reubicando;

    private void OnEnable()
    {
        if (vista == null && Camera.main != null)
            vista = Camera.main.transform;

        ColocarInmediato();
    }

    /// <summary>
    /// Posiciona el panel de inmediato frente a la dirección horizontal actual de la vista.
    /// </summary>
    public void ColocarInmediato()
    {
        if (vista == null) return;
        CalcularPoseObjetivo(out posicionObjetivo, out rotacionObjetivo);
        transform.SetPositionAndRotation(posicionObjetivo, rotacionObjetivo);
        reubicando = false;
    }

    private void LateUpdate()
    {
        if (vista == null) return;

        if (!reubicando && NecesitaReubicarse())
        {
            CalcularPoseObjetivo(out posicionObjetivo, out rotacionObjetivo);
            reubicando = true;
        }
        else if (reubicando)
        {
            // Actualiza el destino suavemente mientras el jugador sigue girando o desplazándose.
            CalcularPoseObjetivo(out posicionObjetivo, out rotacionObjetivo);
        }

        if (!reubicando) return;

        float factor = 1f - Mathf.Exp(-velocidadSeguimiento * Time.unscaledDeltaTime);
        transform.position = Vector3.Lerp(transform.position, posicionObjetivo, factor);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, factor);

        if ((transform.position - posicionObjetivo).sqrMagnitude < 0.0001f
            && Quaternion.Angle(transform.rotation, rotacionObjetivo) < 0.25f)
        {
            transform.SetPositionAndRotation(posicionObjetivo, rotacionObjetivo);
            reubicando = false;
        }
    }

    private bool NecesitaReubicarse()
    {
        Vector3 miradaPlana = ObtenerFrenteHorizontal();
        Vector3 haciaPanel = transform.position - vista.position;
        float deltaAltura = Mathf.Abs(haciaPanel.y - desplazamientoVertical);
        if (deltaAltura > 0.35f) return true;

        haciaPanel.y = 0f;
        float distSqr = haciaPanel.sqrMagnitude;
        float distIdeal = distancia;
        if (Mathf.Abs(Mathf.Sqrt(distSqr) - distIdeal) > distanciaUmbral) return true;

        if (distSqr < 0.0001f) return true;
        float angulo = Vector3.Angle(miradaPlana, haciaPanel);
        return angulo > anguloUmbral;
    }

    private void CalcularPoseObjetivo(out Vector3 posicion, out Quaternion rotacion)
    {
        Vector3 frente = ObtenerFrenteHorizontal();
        Vector3 derecha = new Vector3(frente.z, 0f, -frente.x);

        posicion = vista.position
            + frente * distancia
            + derecha * desplazamientoLateral
            + Vector3.up * desplazamientoVertical;

        Quaternion yaw = Quaternion.LookRotation(frente, Vector3.up);
        rotacion = yaw * Quaternion.Euler(inclinacionLectura, 0f, 0f);
    }

    private Vector3 ObtenerFrenteHorizontal()
    {
        Vector3 frente = vista.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.0001f)
            return Vector3.forward;
        return frente.normalized;
    }
}
