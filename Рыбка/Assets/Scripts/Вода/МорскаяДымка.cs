using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds gentle distance haze to the main fishing scene without changing
/// the scene's sky, lighting, ambient colors, or fog color.
/// </summary>
internal static class МорскаяДымка
{
    private const string GameSceneName = "SampleScene";

    // Haze begins close enough to soften the sea and shoreline, then
    // gradually becomes more visible toward the horizon.
    private const float FogStartDistance = 35f;
    private const float FogEndDistance = 360f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneCallback()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!string.Equals(scene.name, GameSceneName, System.StringComparison.Ordinal))
            return;

        // Keep the existing scene fog color; only refine its distance falloff.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = FogStartDistance;
        RenderSettings.fogEndDistance = FogEndDistance;
    }
}
