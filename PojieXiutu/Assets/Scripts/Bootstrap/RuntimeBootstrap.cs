using UnityEngine;

public static class RuntimeBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (Object.FindObjectOfType<GameRoot>() == null)
        {
            var root = new GameObject("GameRoot");
            root.AddComponent<GameRoot>();
            Object.DontDestroyOnLoad(root);
        }

        UIBuilder.BuildOrGet();
    }
}
