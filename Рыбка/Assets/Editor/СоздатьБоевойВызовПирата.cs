using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
internal static class СоздатьБоевойВызовПирата
{
    private const string ПутьККлипу = "Assets/Анимация/Скелет/БоевойВызовПирата.anim";
    private const string ПутьККонтроллеру = "Assets/Анимация/Скелет/ЧЕРЕП1.controller";
    private const float Длительность = 0.95f;

    static СоздатьБоевойВызовПирата()
    {
        EditorApplication.delayCall += СоздатьИПодключить;
    }

    private static void СоздатьИПодключить()
    {
        AnimationClip клип = AssetDatabase.LoadAssetAtPath<AnimationClip>(ПутьККлипу);
        if (клип == null)
        {
            клип = new AnimationClip
            {
                name = "БоевойВызовПирата",
                frameRate = 60f
            };

            СоздатьУглы(клип, "Туловище/Туловище", "x", (0f, 0f), (0.18f, 6f), (0.42f, 9f), (0.62f, -7f), (0.8f, 3f), (Длительность, 0f));
            СоздатьУглы(клип, "Туловище/Туловище", "y", (0f, 0f), (0.18f, -3f), (0.42f, -7f), (0.62f, 8f), (0.8f, 0f), (Длительность, 0f));
            СоздатьУглы(клип, "Туловище/Туловище", "z", (0f, 0f), (0.18f, -6f), (0.42f, -9f), (0.62f, 10f), (0.8f, -3f), (Длительность, 0f));

            // Пират резко поднимает саблю, замирает в угрожающей стойке и рубит по дуге.
            const string верхняяРука = "Туловище/Туловище/Руки/Рука/Рука";
            СоздатьУглы(клип, верхняяРука, "x", (0f, 0f), (0.18f, -16f), (0.42f, -20f), (0.62f, 22f), (0.8f, 8f), (Длительность, 0f));
            СоздатьУглы(клип, верхняяРука, "y", (0f, 18.162f), (0.18f, 18.162f), (0.42f, 18.162f), (0.62f, 18.162f), (0.8f, 18.162f), (Длительность, 18.162f));
            СоздатьУглы(клип, верхняяРука, "z", (0f, 0f), (0.18f, -34f), (0.42f, -48f), (0.62f, 42f), (0.8f, 12f), (Длительность, 0f));

            const string локотьСабли = "Туловище/Туловище/Руки/Рука/Рука/Локоть";
            СоздатьУглы(клип, локотьСабли, "x", (0f, 0f), (0.18f, -8f), (0.42f, -14f), (0.62f, 18f), (0.8f, 5f), (Длительность, 0f));
            СоздатьУглы(клип, локотьСабли, "y", (0f, 0f), (0.18f, 0f), (0.42f, -8f), (0.62f, 12f), (0.8f, 2f), (Длительность, 0f));
            СоздатьУглы(клип, локотьСабли, "z", (0f, 0f), (0.18f, -12f), (0.42f, -20f), (0.62f, 30f), (0.8f, 8f), (Длительность, 0f));

            const string свободнаяРука = "Туловище/Туловище/Руки/Рука 2/Рука";
            СоздатьУглы(клип, свободнаяРука, "x", (0f, 0f), (0.18f, -6f), (0.42f, -12f), (0.62f, 8f), (0.8f, 2f), (Длительность, 0f));
            СоздатьУглы(клип, свободнаяРука, "y", (0f, -16.177f), (0.18f, -16.177f), (0.42f, -16.177f), (0.62f, -16.177f), (0.8f, -16.177f), (Длительность, -16.177f));
            СоздатьУглы(клип, свободнаяРука, "z", (0f, 0f), (0.18f, 16f), (0.42f, 24f), (0.62f, -14f), (0.8f, -4f), (Длительность, 0f));

            СоздатьУглы(клип, "Череп/Череп", "x", (0f, 0f), (0.18f, 5f), (0.42f, 9f), (0.62f, -6f), (0.8f, 3f), (Длительность, 0f));
            СоздатьУглы(клип, "Череп/Череп", "y", (0f, 0f), (0.18f, -8f), (0.42f, -12f), (0.62f, 12f), (0.8f, 4f), (Длительность, 0f));
            СоздатьУглы(клип, "Череп/Череп", "z", (0f, 0f), (0.18f, -6f), (0.42f, -12f), (0.62f, 8f), (0.8f, -3f), (Длительность, 0f));

            AnimationClipSettings параметры = AnimationUtility.GetAnimationClipSettings(клип);
            параметры.startTime = 0f;
            параметры.stopTime = Длительность;
            параметры.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(клип, параметры);
            AssetDatabase.CreateAsset(клип, ПутьККлипу);
        }

        AnimatorController контроллер = AssetDatabase.LoadAssetAtPath<AnimatorController>(ПутьККонтроллеру);
        if (контроллер == null) return;

        AnimatorState состояние = НайтиСостояние(контроллер);
        if (состояние == null || состояние.motion == клип) return;
        состояние.motion = клип;
        EditorUtility.SetDirty(состояние);
        EditorUtility.SetDirty(контроллер);
        AssetDatabase.SaveAssets();
        Debug.Log("Создано и подключено новое боевое предупреждение скелета-пирата.");
    }

    private static void СоздатьУглы(AnimationClip клип, string путь, string ось, params (float время, float значение)[] точки)
    {
        Keyframe[] ключи = new Keyframe[точки.Length];
        for (int i = 0; i < точки.Length; i++)
            ключи[i] = new Keyframe(точки[i].время, точки[i].значение);

        EditorCurveBinding связь = EditorCurveBinding.FloatCurve(
            путь,
            typeof(Transform),
            "localEulerAnglesRaw." + ось);
        AnimationUtility.SetEditorCurve(клип, связь, new AnimationCurve(ключи));
    }

    private static AnimatorState НайтиСостояние(AnimatorController контроллер)
    {
        foreach (AnimatorControllerLayer слой in контроллер.layers)
        {
            AnimatorState результат = НайтиСостояние(слой.stateMachine);
            if (результат != null) return результат;
        }
        return null;
    }

    private static AnimatorState НайтиСостояние(AnimatorStateMachine машина)
    {
        foreach (ChildAnimatorState ребёнок in машина.states)
            if (ребёнок.state.name == "Предупреждение") return ребёнок.state;

        foreach (ChildAnimatorStateMachine вложенная in машина.stateMachines)
        {
            AnimatorState результат = НайтиСостояние(вложенная.stateMachine);
            if (результат != null) return результат;
        }
        return null;
    }
}
