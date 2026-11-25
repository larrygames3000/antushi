using System;
using System.Collections;
using UnityEngine;

public class PilarProgreso : MonoBehaviour
{
    public Animator animator;
    public bool pilar1, pilar2, pilar3, pilar4, pilar5;
    private bool pilar6Activado;

    public event Action ProgresoCambiado;
    public event Action<int> PilarCompletado;
    public int Completados => (pilar1 ? 1 : 0) + (pilar2 ? 1 : 0) + (pilar3 ? 1 : 0)
        + (pilar4 ? 1 : 0) + (pilar5 ? 1 : 0);


    public bool EstaCompleto(int numero) => numero switch
    {
        1 => pilar1, 2 => pilar2, 3 => pilar3, 4 => pilar4, 5 => pilar5, _ => false
    };

    private void Start() => StartCoroutine(ComprobarProgreso());

    private IEnumerator ComprobarProgreso()
    {
        while (!pilar6Activado)
        {
            yield return new WaitForSeconds(0.5f);
            if (Completados < 5) continue;
            pilar6Activado = true;
            if (animator != null) animator.SetTrigger("activarPilar");
        }
    }

    private void RegistrarPilar(int numero, ref bool estado)
    {
        if (estado) return;
        estado = true;
        PilarCompletado?.Invoke(numero);
        ProgresoCambiado?.Invoke();
    }

    // Firmas utilizadas por los eventos persistentes de los botones Meta.
    public void registroP1() => RegistrarPilar(1, ref pilar1);
    public void registroP2() => RegistrarPilar(2, ref pilar2);
    public void registroP3() => RegistrarPilar(3, ref pilar3);
    public void registroP4() => RegistrarPilar(4, ref pilar4);
    public void registroP5() => RegistrarPilar(5, ref pilar5);
}
