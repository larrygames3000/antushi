using UnityEngine;

public class MovimientoAguaPozo : MonoBehaviour
{
    public float velocidadX = 0.02f;
    public float velocidadY = 0.01f;
    private Renderer rend;

    void Start()
    {
        rend = GetComponent<Renderer>();
    }

    void Update()
    {
        float offsetX = Time.time * velocidadX;
        float offsetY = Time.time * velocidadY;
        rend.material.SetTextureOffset("_DetailNormalMap", new Vector2(offsetX, offsetY));
    }
}
