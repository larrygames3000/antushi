using System;
using UnityEngine;

public class PilarProgreso : MonoBehaviour
{
    public Animator animator;
    public bool pilar1, pilar2, pilar3, pilar4, pilar5;

    public event Action ProgresoCambiado;
    public bool SextoDesbloqueado { get; private set; }
    public int Completados => (pilar1 ? 1 : 0) + (pilar2 ? 1 : 0) + (pilar3 ? 1 : 0)
        + (pilar4 ? 1 : 0) + (pilar5 ? 1 : 0);

    private int ultimoEstado = -1;

    public bool EstaCompleto(int numero) => numero switch
    {
        1 => pilar1, 2 => pilar2, 3 => pilar3, 4 => pilar4, 5 => pilar5, _ => false
    };

    // Las casillas públicas también pueden cambiar desde el Inspector u otros scripts.
    private void Update() => PublicarCambios();

    private void PublicarCambios()
    {
        int estado = (pilar1 ? 1 : 0) | (pilar2 ? 2 : 0) | (pilar3 ? 4 : 0)
            | (pilar4 ? 8 : 0) | (pilar5 ? 16 : 0);
        if (estado == ultimoEstado) return;
        ultimoEstado = estado;
        if (Completados == 5 && !SextoDesbloqueado)
        {
            SextoDesbloqueado = true;
            if (animator != null) animator.SetTrigger("activarPilar");
        }
        ProgresoCambiado?.Invoke();
    }

    // Firmas utilizadas por los eventos persistentes de los botones Meta.
    public void registroP1() { pilar1 = true; PublicarCambios(); }
    public void registroP2() { pilar2 = true; PublicarCambios(); }
    public void registroP3() { pilar3 = true; PublicarCambios(); }
    public void registroP4() { pilar4 = true; PublicarCambios(); }
    public void registroP5() { pilar5 = true; PublicarCambios(); }
}
