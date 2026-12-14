using InfraVerseXR.Gameplay;
using UnityEditor;
using UnityEngine;

// Outil : aperçu de la pose de marche du technicien en mode édition (cliquer plusieurs fois ; « Reconstruire » remet la pose).
public static class WalkPosePreview
{
    private static int step;

    [MenuItem("InfraVerse/Aperçu pose de marche")]
    private static void Preview()
    {
        var av = Object.FindAnyObjectByType<TechnicianAvatar>();
        if (av == null) return;
        step = (step + 1) % 3;
        float s = step == 0 ? 0f : step == 1 ? 35f : -35f;
        Set(av.legL, s); Set(av.legR, -s);
        Set(av.kneeL, step == 1 ? 10f : step == 2 ? 50f : 0f);
        Set(av.kneeR, step == 1 ? 50f : step == 2 ? 10f : 0f);
        Set(av.armL, -s * 0.8f); Set(av.armR, s * 0.8f);
        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    private static void Set(Transform? t, float x)
    {
        if (t != null) t.localRotation = Quaternion.Euler(x, 0f, 0f);
    }
}
