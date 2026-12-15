using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Контейнер предметов: сетка максимум в 2 строки (GridLayoutGroup, FixedRowCount).
// Pivot = (1, 0.5): правый край приклеивается к левому краю кнопки категории,
// сетка плавно "раскладывается" влево.
[RequireComponent(typeof(GridLayoutGroup))]
[RequireComponent(typeof(ContentSizeFitter))]
public class StrokaPredmetov : MonoBehaviour
{
    [Header("Префаб кнопки (с KnopkaPredmeta)")]
    public KnopkaPredmeta prefabKnopki;

    [Header("Максимум строк в сетке")]
    public int maksimalnoStrok = 2;

    [Header("Отступ от кнопки категории (единицы RectTransform)")]
    public float otstupOtKnopkiKategorii = 20f;

    [Header("Доп. смещение по X (единицы RectTransform; + вправо, - влево)")]
    public float smeshchenieX = 0f;

    [Header("Длительность плавного открытия/закрытия, сек")]
    public float dlitelnostAnimatsii = 0.18f;

    private RectTransform rect;
    private GridLayoutGroup setka;
    private CanvasGroup gruppa;
    private readonly List<KnopkaPredmeta> knopki = new List<KnopkaPredmeta>();
    private readonly GridNavigation navigatsiya = new GridNavigation();
    private Coroutine animatsiya;

    public int Kolichestvo { get { return knopki.Count; } }
    public int TekushiyIndeks { get { return navigatsiya.TekushiyIndeks; } }
    public List<KnopkaPredmeta> Knopki { get { return knopki; } }

    void Awake() { GarantirovatInitsializatsiyu(); }

    private void GarantirovatInitsializatsiyu()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (setka == null) setka = GetComponent<GridLayoutGroup>();
        if (gruppa == null)
        {
            gruppa = GetComponent<CanvasGroup>();
            if (gruppa == null) gruppa = gameObject.AddComponent<CanvasGroup>();
        }

        LayoutElement element = GetComponent<LayoutElement>();
        if (element == null) element = gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
    }

    // ===== Генерация =====

    public void Ochistit()
    {
        for (int i = knopki.Count - 1; i >= 0; i--)
        {
            if (knopki[i] != null)
            {
                knopki[i].gameObject.SetActive(false);
                Destroy(knopki[i].gameObject);
            }
        }
        knopki.Clear();
        navigatsiya.Nastroit(0, 1);
    }

    public KnopkaPredmeta DobavitKnopku()
    {
        if (prefabKnopki == null)
        {
            Debug.LogError("StrokaPredmetov: не назначен prefabKnopki!");
            return null;
        }
        KnopkaPredmeta k = Instantiate(prefabKnopki, transform, false);
        k.gameObject.SetActive(true);
        knopki.Add(k);
        return k;
    }

    private void PrimenitNastroykiSetki(int kolichestvo)
    {
        GarantirovatInitsializatsiyu();

        // 1 кнопка -> 1 строка, иначе максимум 2
        int strok = Mathf.Clamp(Mathf.Min(maksimalnoStrok, kolichestvo), 1, Mathf.Max(1, maksimalnoStrok));
        setka.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        setka.constraintCount = strok;
        setka.startCorner = GridLayoutGroup.Corner.UpperLeft;
        setka.startAxis = GridLayoutGroup.Axis.Horizontal;
        setka.childAlignment = TextAnchor.MiddleRight;

        // Размер ячейки = размер префаба кнопки
        if (prefabKnopki != null)
        {
            RectTransform pr = prefabKnopki.GetComponent<RectTransform>();
            if (pr != null) setka.cellSize = pr.rect.size;
        }
    }

    // ===== Открытие / закрытие =====

    public void Otkryt(RectTransform knopkaKategorii, int indeksStarta)
    {
        if (knopki.Count == 0) return;
        if (knopkaKategorii == null)
        {
            Debug.LogWarning("StrokaPredmetov.Otkryt: не передана кнопка категории!");
            return;
        }

        GarantirovatInitsializatsiyu();
        gameObject.SetActive(true);
        PrimenitNastroykiSetki(knopki.Count);
        int strok = setka != null ? Mathf.Max(1, setka.constraintCount) : 1;
        navigatsiya.NastroitPoKolichestvuStrok(knopki.Count, strok);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Pozitsionirovat(knopkaKategorii);

        // -1 = первый вход: правая верхняя кнопка (ближайшая к категории)
        int indeks = indeksStarta >= 0 ? indeksStarta : navigatsiya.Kolonok - 1;
        navigatsiya.UstanovitIndeks(indeks);
        PodsvetitTekushiy();
        ZapustitAnimatsiyu(true);
    }

    private void Pozitsionirovat(RectTransform knopkaKategorii)
    {
        GarantirovatInitsializatsiyu();

        Vector3[] ugol = new Vector3[4];
        knopkaKategorii.GetWorldCorners(ugol);
        Vector3 levyiKrai = (ugol[0] + ugol[1]) * 0.5f;

        float masshtab = Mathf.Abs(knopkaKategorii.lossyScale.x);
        float sdvigX = (smeshchenieX - otstupOtKnopkiKategorii) * masshtab;
        Vector3 targetWorldPos = levyiKrai + knopkaKategorii.right * sdvigX;

        RectTransform parentRect = rect.parent as RectTransform;
        if (parentRect != null)
        {
            rect.localPosition = parentRect.InverseTransformPoint(targetWorldPos);
            rect.localRotation = knopkaKategorii.localRotation;
        }
        else
        {
            Debug.LogWarning("StrokaPredmetov: родитель не RectTransform! Перемести объект под Canvas.");
            rect.position = targetWorldPos;
            rect.rotation = knopkaKategorii.rotation;
        }
    }

    public void Zakryt()
    {
        if (!gameObject.activeInHierarchy) return;
        ZapustitAnimatsiyu(false);
    }

    public void ZakrytMgnovenno()
    {
        if (!gameObject.activeInHierarchy) return;
        if (animatsiya != null) { StopCoroutine(animatsiya); animatsiya = null; }
        Vector3 s = rect.localScale; s.x = 1f; rect.localScale = s;
        gruppa.alpha = 0f;
        gameObject.SetActive(false);
    }

    private void ZapustitAnimatsiyu(bool otkrytie)
    {
        if (animatsiya != null) StopCoroutine(animatsiya);
        animatsiya = StartCoroutine(Animatsiya(otkrytie));
    }

    private IEnumerator Animatsiya(bool otkrytie)
    {
        gruppa.blocksRaycasts = otkrytie;
        gruppa.interactable = otkrytie;

        float nachS = otkrytie ? 0f : 1f, konS = otkrytie ? 1f : 0f;
        float nachA = otkrytie ? 0f : 1f, konA = otkrytie ? 1f : 0f;
        float dlit = Mathf.Max(0.01f, dlitelnostAnimatsii);
        float t = 0f;

        while (t < dlit)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dlit));
            Vector3 s = rect.localScale; s.x = Mathf.Lerp(nachS, konS, k); rect.localScale = s;
            gruppa.alpha = Mathf.Lerp(nachA, konA, k);
            yield return null;
        }

        Vector3 fin = rect.localScale; fin.x = konS; rect.localScale = fin;
        gruppa.alpha = konA;
        animatsiya = null;
        if (!otkrytie) gameObject.SetActive(false);
    }

    // ===== Навигация по сетке =====

    public bool ShagVpravo()
    {
        if (!navigatsiya.ShagVpravo()) return false;
        PodsvetitTekushiy();
        return true;
    }

    public bool ShagVlevo()
    {
        if (!navigatsiya.ShagVlevo()) return false;
        PodsvetitTekushiy();
        return true;
    }

    public void ShagVniz()
    {
        if (navigatsiya.ShagVniz()) PodsvetitTekushiy();
    }

    public void ShagVverkh()
    {
        if (navigatsiya.ShagVverkh()) PodsvetitTekushiy();
    }

    public void PodsvetitTekushiy()
    {
        if (EventSystem.current == null) return;
        int indeks = navigatsiya.TekushiyIndeks;
        if (indeks >= 0 && indeks < knopki.Count && knopki[indeks] != null)
            EventSystem.current.SetSelectedGameObject(knopki[indeks].gameObject);
    }

    public void Podtverdit()
    {
        int indeks = navigatsiya.TekushiyIndeks;
        if (indeks < 0 || indeks >= knopki.Count) return;
        KnopkaPredmeta k = knopki[indeks];
        if (k != null && k.knopka != null && k.knopka.interactable)
            k.knopka.onClick.Invoke();
    }
}