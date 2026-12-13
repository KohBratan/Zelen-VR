using UnityEngine;

// Замена вида насаждения: создаёт объект из нового префаба, сохраняя
// трансформацию, родителя, фиксацию и sourcePrefab. Старый объект
// уничтожается только после успешного создания нового.
public static class SpeciesReplacementService
{
    // Возвращает Nasazhdenie нового объекта или null, если замена невозможна.
    // Ссылку инвентаря на новый объект устанавливает вызывающий код.
    public static Nasazhdenie Zamenit(Nasazhdenie staryy, GameObject novyyPrefab)
    {
        if (staryy == null || novyyPrefab == null) return null;

        Transform t = staryy.transform;
        Vector3 pos = t.position;
        Quaternion rot = t.rotation;
        Vector3 scale = t.localScale;
        Transform parent = t.parent;
        bool zafiks = staryy.zafiksirovano;

        GameObject novoe = Object.Instantiate(novyyPrefab, pos, rot, parent);
        if (novoe == null) return null;
        novoe.transform.localScale = scale;

        Nasazhdenie nas = novoe.GetComponent<Nasazhdenie>();
        if (nas != null)
        {
            nas.sourcePrefab = novyyPrefab;
            nas.zafiksirovano = zafiks;
        }

        if (Application.isPlaying) Object.Destroy(staryy.gameObject);
        else Object.DestroyImmediate(staryy.gameObject);
        return nas;
    }
}
