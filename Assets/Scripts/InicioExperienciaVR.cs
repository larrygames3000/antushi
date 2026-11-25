using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using Oculus.Interaction.Surfaces;
using UnityEngine;
using UnityEngine.UI;

public sealed class InicioExperienciaVR : MonoBehaviour
{
    [SerializeField] private Camera vista;
    [SerializeField] private Transform rigInteraccion;
    [SerializeField] private Canvas panel;
    [SerializeField] private Button iniciar;
    [SerializeField, Min(0.2f)] private float distancia = 0.5f;
    [SerializeField, Min(0.1f)] private float ancho = 0.86f;

    private readonly List<Behaviour> locomocionSuspendida = new();
    private bool iniciando;

    private void Awake()
    {
        if (vista == null || rigInteraccion == null || panel == null || iniciar == null)
        {
            Debug.LogError("La pantalla de inicio necesita la cámara, el rig, el canvas y el botón.", this);
            gameObject.SetActive(false);
            return;
        }

        transform.SetParent(vista.transform, false);
        transform.localPosition = Vector3.forward * Mathf.Max(distancia, vista.nearClipPlane + 0.05f);
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one * (ancho / ((RectTransform)panel.transform).rect.width);
        panel.worldCamera = vista;

        ConfigurarBotonVR();
        iniciar.onClick.AddListener(SolicitarInicio);
    }

    private void OnEnable()
    {
        foreach (var conexion in rigInteraccion.GetComponentsInChildren<LocomotionEventsConnection>(true))
            Suspender(conexion);
        foreach (var locomotor in rigInteraccion.GetComponentsInChildren<FirstPersonLocomotor>(true))
            Suspender(locomotor);
        foreach (var locomotor in rigInteraccion.GetComponentsInChildren<FlyingLocomotor>(true))
            Suspender(locomotor);
        foreach (var locomotor in rigInteraccion.GetComponentsInChildren<PlayerLocomotor>(true))
            Suspender(locomotor);
    }

    private void ConfigurarBotonVR()
    {
        var receptor = panel.gameObject.AddComponent<PointableCanvas>();
        receptor.InjectCanvas(panel);

        var boton = (RectTransform)iniciar.transform;
        var plano = iniciar.gameObject.AddComponent<PlaneSurface>();
        var limites = iniciar.gameObject.AddComponent<BoundsClipper>();
        limites.Position = boton.rect.center;
        limites.Size = new Vector3(boton.rect.width, boton.rect.height, 24f);
        var superficie = iniciar.gameObject.AddComponent<ClippedPlaneSurface>();
        superficie.InjectAllClippedPlaneSurface(plano, new[] { limites });

        var rayo = iniciar.gameObject.AddComponent<RayInteractable>();
        rayo.InjectSurface(superficie);
        rayo.InjectOptionalPointableElement(receptor);

        var toque = iniciar.gameObject.AddComponent<PokeInteractable>();
        toque.InjectSurfacePatch(superficie);
        toque.InjectOptionalPointableElement(receptor);
    }

    private void Suspender(Behaviour control)
    {
        if (!control.enabled) return;

        locomocionSuspendida.Add(control);
        control.enabled = false;
    }

    private void SolicitarInicio() => iniciando = true;

    private void LateUpdate()
    {
        // Deja que el módulo de punteros termine de procesar el clic antes de retirar su Canvas.
        if (iniciando)
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        foreach (var control in locomocionSuspendida)
        {
            if (control != null)
                control.enabled = true;
        }
        locomocionSuspendida.Clear();
        iniciando = false;
    }

    private void OnDestroy()
    {
        if (iniciar != null)
            iniciar.onClick.RemoveListener(SolicitarInicio);
    }
}
