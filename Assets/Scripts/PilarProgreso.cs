using System.Collections;
using UnityEngine;

public class PilarProgreso : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Animator animator;
    public bool pilar1 = false;
    public bool pilar2 = false;
    public bool pilar3 = false;
    public bool pilar4 = false;
    public bool pilar5 = false;

    void Start()
    {
        StartCoroutine(ComprobarProgreso());
    }

    IEnumerator ComprobarProgreso()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            if (pilar1 && pilar2 && pilar3 && pilar4 && pilar5)
            {
                animator.SetTrigger("activarPilar");// Código para activar el quiz del jugador
                yield break;
            }
        }
    }

    public void registroP1()
    {
        pilar1 = true;
    }

    public void registroP2()
    {
        pilar2 = true;
    }

    public void registroP3()
    {
        pilar3 = true;
    }

    public void registroP4()
    {
        pilar4 = true;
    }

    public void registroP5()
    {
        pilar5 = true;
    }
}