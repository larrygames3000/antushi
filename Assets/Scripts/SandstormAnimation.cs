using UnityEngine;

public class SandstormAnimation : MonoBehaviour
{
    public float fps = 30f;

    private Texture2D[] frames;
    private Renderer rend;
    private MaterialPropertyBlock properties;

    private float timer;
    private int currentFrame;

    [Range(1f, 4f)]
    public float interpolationMultiplier = 1f;

    private static readonly int FrameA =
        Shader.PropertyToID("_FrameA");

    private static readonly int FrameB =
        Shader.PropertyToID("_FrameB");

    private static readonly int Blend =
        Shader.PropertyToID("_Blend");

    void Awake()
    {
        rend = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();
    }

    void Start()
    {
        frames = Resources.LoadAll<Texture2D>("Sandstorm");

        // Ordenar los fotogramas numéricamente
        System.Array.Sort(frames, (a, b) =>
            string.Compare(a.name, b.name,
                System.StringComparison.Ordinal));

        if (frames.Length > 1)
            UpdateFrame();
    }

    void Update()
    {
        if (frames == null || frames.Length < 2)
            return;

        timer += Time.deltaTime * fps;

        currentFrame = Mathf.FloorToInt(timer) % frames.Length;

        float blend = Mathf.Clamp01((timer - Mathf.Floor(timer)) * interpolationMultiplier);

        UpdateFrame(blend);
    }

    void UpdateFrame(float blend = 0f)
    {
        int nextFrame = (currentFrame + 1) % frames.Length;

        rend.GetPropertyBlock(properties);

        properties.SetTexture(FrameA, frames[currentFrame]);
        properties.SetTexture(FrameB, frames[nextFrame]);
        properties.SetFloat(Blend, blend);

        rend.SetPropertyBlock(properties);
    }
}