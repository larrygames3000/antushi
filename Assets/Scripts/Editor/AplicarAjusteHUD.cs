using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
static class AplicarAjusteHUD
{
    static AplicarAjusteHUD() => EditorApplication.delayCall += Run;

    static void Run()
    {
        if (!System.IO.File.Exists("Temp/aplicar-ajuste-hud")
            || SceneManager.GetActiveScene().path != "Assets/Scenes/desierto.unity"
            || EditorApplication.isPlayingOrWillChangePlaymode) return;

        System.IO.File.Delete("Temp/aplicar-ajuste-hud");
        var hud = GameObject.Find("Misiones");
        var progreso = GameObject.Find("Progreso").GetComponent<PilarProgreso>();
        var rig = GameObject.Find("TrackingSpace").transform;
        hud.transform.SetParent(rig, false);
        hud.transform.localPosition = new Vector3(-0.25f, 1.35f, 1.35f);
        hud.transform.localRotation = Quaternion.identity;
        hud.GetComponent<Canvas>().worldCamera = Camera.main;

        var panel = hud.transform.Find("Panel de misión") as RectTransform;
        var objectives = panel.Find("Objetivos") as RectTransform;
        objectives.sizeDelta = new Vector2(objectives.sizeDelta.x, 188);

        var barRoot = new GameObject("Barra de progreso", typeof(RectTransform), typeof(Image));
        var barRect = (RectTransform)barRoot.transform;
        barRect.SetParent(panel, false);
        barRect.anchorMin = barRect.anchorMax = barRect.pivot = new Vector2(0, 1);
        barRect.anchoredPosition = new Vector2(18, -269);
        barRect.sizeDelta = new Vector2(408, 12);
        barRoot.GetComponent<Image>().color = new Color32(90, 68, 53, 255);
        barRoot.GetComponent<Image>().raycastTarget = false;

        var fillRoot = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        var fillRect = (RectTransform)fillRoot.transform;
        fillRect.SetParent(barRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        var fill = fillRoot.GetComponent<Image>();
        fill.color = new Color32(255, 190, 116, 255);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.raycastTarget = false;

        var ui = progreso.GetComponent<MisionRancheriaUI>();
        var so = new SerializedObject(ui);
        so.FindProperty("barraProgreso").objectReferenceValue = fill;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
}
