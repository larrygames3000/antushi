using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Activa y desactiva los Canvas de información de los pilares según la cercanía
/// del jugador para evitar mantener múltiples World Space Canvas activos a la vez.
/// </summary>
public class PilarProximidadGestor : MonoBehaviour
{
    [Serializable]
    public class EntradaPilar
    {
        public Transform puntoReferencia;
        public GameObject miniInfo;
        public GameObject informaciones;
        [Tooltip("Activa MiniInfo automáticamente al acercarse. Desactivar si usa otro disparador (ej. SImbolos_clanes).")]
        public bool activarMiniInfoPorCercania = true;
    }

    [SerializeField] private Transform jugador;
    [SerializeField] private float distanciaActivar = 4.0f;
    [SerializeField] private float distanciaDesactivar = 5.5f;
    [SerializeField] private float intervaloComprobacion = 0.2f;
    [SerializeField] private EntradaPilar[] pilares = Array.Empty<EntradaPilar>();

    private float distActivarSqr;
    private float distDesactivarSqr;

    private void Awake()
    {
        if (jugador == null && Camera.main != null)
            jugador = Camera.main.transform;

        distActivarSqr = distanciaActivar * distanciaActivar;
        distDesactivarSqr = distanciaDesactivar * distanciaDesactivar;

        // Inicia con todos los paneles de pilares desactivados para reducir carga inicial.
        for (int i = 0; i < pilares.Length; i++)
        {
            EntradaPilar p = pilares[i];
            if (p.miniInfo != null) p.miniInfo.SetActive(false);
            if (p.informaciones != null) p.informaciones.SetActive(false);
        }
    }

    private void OnEnable()
    {
        StartCoroutine(ComprobarCercania());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator ComprobarCercania()
    {
        WaitForSeconds wait = new WaitForSeconds(intervaloComprobacion);
        while (true)
        {
            ActualizarPilares();
            yield return wait;
        }
    }

    private void ActualizarPilares()
    {
        if (jugador == null) return;

        Vector3 posJugador = jugador.position;
        for (int i = 0; i < pilares.Length; i++)
        {
            EntradaPilar p = pilares[i];
            Transform refTransform = p.puntoReferencia;
            if (refTransform == null && p.miniInfo != null)
                refTransform = p.miniInfo.transform;
            if (refTransform == null) continue;

            Vector3 delta = refTransform.position - posJugador;
            delta.y = 0f;
            float distSqr = delta.sqrMagnitude;

            bool infoAbierta = p.informaciones != null && p.informaciones.activeSelf;
            bool miniAbierto = p.miniInfo != null && p.miniInfo.activeSelf;

            if (distSqr <= distActivarSqr)
            {
                // Si el usuario está leyendo la ficha extendida, no reactivamos MiniInfo encima.
                if (p.activarMiniInfoPorCercania && !infoAbierta && p.miniInfo != null && !miniAbierto)
                    p.miniInfo.SetActive(true);
            }
            else if (distSqr >= distDesactivarSqr)
            {
                if (miniAbierto) p.miniInfo.SetActive(false);
                if (infoAbierta) p.informaciones.SetActive(false);
            }
        }
    }
}
