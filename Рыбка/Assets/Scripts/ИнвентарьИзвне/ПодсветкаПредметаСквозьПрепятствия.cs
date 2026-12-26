using System.Collections.Generic;
using UnityEngine;

/// <summary>Показывает белым только те фрагменты мирового предмета, которые закрыты сценой.</summary>
[DisallowMultipleComponent]
public sealed class ПодсветкаПредметаСквозьПрепятствия : MonoBehaviour
{
    private const string ShaderName = "Hidden/WorldItemOccludedWhite";
    private const float СтандартноеЗатуханиеОт = 3f;
    private const float СтандартноеЗатуханиеДо = 8f;
    private const float ЗатуханиеЖивойРыбыОт = -2f;
    private const float ЗатуханиеЖивойРыбыДо = -1f;
    private readonly List<KeyValuePair<Renderer, Renderer>> накладки =
        new List<KeyValuePair<Renderer, Renderer>>();
    private Material материал;
    private РыбаМертва состояниеРыбы;
    private bool используетсяСтандартноеЗатухание;

    private void Awake()
    {
        Shader shader = Resources.Load<Shader>("WorldItemOccludedWhite");
        if (shader == null) shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogWarning($"Не найден шейдер {ShaderName}; подсветка предмета отключена.", this);
            enabled = false;
            return;
        }

        материал = new Material(shader)
        {
            name = "World Item Occluded White (runtime)",
            hideFlags = HideFlags.HideAndDontSave,
            renderQueue = 3050
        };
        материал.SetFloat("_FadeNear", СтандартноеЗатуханиеОт);
        материал.SetFloat("_FadeFar", СтандартноеЗатуханиеДо);

        // Живая рыба не затухает по расстоянию, но проверка перекрытия остаётся прежней.
        // После смерти возвращаем обычный диапазон затухания мировых предметов.
        состояниеРыбы = GetComponentInParent<РыбаМертва>();
        if (состояниеРыбы == null)
            состояниеРыбы = GetComponentInChildren<РыбаМертва>(true);
        используетсяСтандартноеЗатухание = состояниеРыбы == null || состояниеРыбы.ужеСделали;
        ПрименитьЗатухание();

        MeshFilter rootMesh = GetComponent<MeshFilter>();
        bool rootIsPlaceholderCube = rootMesh != null && rootMesh.sharedMesh != null &&
                                     rootMesh.sharedMesh.name == "Cube" && transform.childCount > 0;
        Renderer[] исходные = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer source in исходные)
        {
            if (source == null || (rootIsPlaceholderCube && source.transform == transform)) continue;

            if (source is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
                СоздатьНакладку(skinned);
            else if (source is MeshRenderer meshRenderer)
            {
                MeshFilter filter = meshRenderer.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                    СоздатьНакладку(meshRenderer, filter.sharedMesh);
            }
        }
    }

    private void СоздатьНакладку(MeshRenderer source, Mesh mesh)
    {
        GameObject go = new GameObject("Occluded item highlight");
        go.layer = source.gameObject.layer;
        go.transform.SetParent(source.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer overlay = go.AddComponent<MeshRenderer>();
        НастроитьRenderer(overlay, source);
        накладки.Add(new KeyValuePair<Renderer, Renderer>(source, overlay));
    }

    private void СоздатьНакладку(SkinnedMeshRenderer source)
    {
        GameObject go = new GameObject("Occluded item highlight");
        go.layer = source.gameObject.layer;
        go.transform.SetParent(source.transform, false);
        SkinnedMeshRenderer overlay = go.AddComponent<SkinnedMeshRenderer>();
        overlay.sharedMesh = source.sharedMesh;
        overlay.bones = source.bones;
        overlay.rootBone = source.rootBone;
        overlay.localBounds = source.localBounds;
        overlay.updateWhenOffscreen = source.updateWhenOffscreen;
        НастроитьRenderer(overlay, source);
        накладки.Add(new KeyValuePair<Renderer, Renderer>(source, overlay));
    }

    private void НастроитьRenderer(Renderer overlay, Renderer source)
    {
        int count = overlay is SkinnedMeshRenderer skinned
            ? skinned.sharedMesh.subMeshCount
            : overlay.GetComponent<MeshFilter>().sharedMesh.subMeshCount;
        Material[] материалы = new Material[Mathf.Max(1, count)];
        for (int i = 0; i < материалы.Length; i++) материалы[i] = материал;
        overlay.sharedMaterials = материалы;
        overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        overlay.receiveShadows = false;
        overlay.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        overlay.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        overlay.allowOcclusionWhenDynamic = false;
        overlay.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        overlay.sortingLayerID = source.sortingLayerID;
        overlay.sortingOrder = source.sortingOrder;
    }

    private void LateUpdate()
    {
        if (состояниеРыбы != null)
        {
            bool нужноСтандартноеЗатухание = состояниеРыбы.ужеСделали;
            if (нужноСтандартноеЗатухание != используетсяСтандартноеЗатухание)
            {
                используетсяСтандартноеЗатухание = нужноСтандартноеЗатухание;
                ПрименитьЗатухание();
            }
        }

        foreach (var pair in накладки)
        {
            if (pair.Value == null) continue;
            pair.Value.enabled = pair.Key != null && pair.Key.enabled && pair.Key.gameObject.activeInHierarchy;
        }
    }

    private void ПрименитьЗатухание()
    {
        if (материал == null) return;

        материал.SetFloat("_FadeNear", используетсяСтандартноеЗатухание
            ? СтандартноеЗатуханиеОт
            : ЗатуханиеЖивойРыбыОт);
        материал.SetFloat("_FadeFar", используетсяСтандартноеЗатухание
            ? СтандартноеЗатуханиеДо
            : ЗатуханиеЖивойРыбыДо);
    }

    private void OnDestroy()
    {
        foreach (var pair in накладки)
            if (pair.Value != null) Destroy(pair.Value.gameObject);
        if (материал != null) Destroy(материал);
    }
}
