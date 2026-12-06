using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Êîíòåéíåð ïðåäìåòîâ: ñåòêà ìàêñèìóì â 2 ñòðîêè (GridLayoutGroup, FixedRowCount).
// Pivot = (1, 0.5): ïðàâûé êðàé ïðèêëåèâàåòñÿ ê ëåâîìó êðàþ êíîïêè êàòåãîðèè,
// ñåòêà ïëàâíî "ðàñêëàäûâàåòñÿ" âëåâî.
[RequireComponent(typeof(GridLayoutGroup))]
[RequireComponent(typeof(ContentSizeFitter))]
public class StrokaPredmetov : MonoBehaviour
{
    [Header("Ïðåôàá êíîïêè (ñ KnopkaPredmeta)")]
    public KnopkaPredmeta prefabKnopki;

    [Header("Ìàêñèìóì ñòðîê â ñåòêå")]
    public int maksimalnoStrok = 2;

    [Header("Îòñòóï îò êíîïêè êàòåãîðèè (åäèíèöû RectTransform)")]
    public float otstupOtKnopkiKategorii = 20f;

    [Header("Äîï. ñìåùåíèå ïî X (åäèíèöû RectTransform; + âïðàâî, - âëåâî)")]
    public float smeshchenieX = 0f;

    [Header("Äëèòåëüíîñòü ïëàâíîãî îòêðûòèÿ/çàêðûòèÿ, ñåê")]
    public float dlitelnostAnimatsii = 0.18f;

    private RectTransform rect;
    private GridLayoutGroup setka;
    private CanvasGroup gruppa;
    private readonly List<KnopkaPredmeta> knopki = new List<KnopkaPredmeta>();
    private int tekushiyIndeks;
    private Coroutine animatsiya;

    public int Kolichestvo { get { return knopki.Count; } }
    public int TekushiyIndeks { get { return tekushiyIndeks; } }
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

    // ===== Ãåíåðàöèÿ =====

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
        tekushiyIndeks = 0;
    }

    public KnopkaPredmeta DobavitKnopku()
    {
        if (prefabKnopki == null)
        {
            Debug.LogError("StrokaPredmetov: íå íàçíà÷åí prefabKnopki!");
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

        // 1 êíîïêà -> 1 ñòðîêà, èíà÷å ìàêñèìóì 2
        int strok = Mathf.Clamp(Mathf.Min(maksimalnoStrok, kolichestvo), 1, Mathf.Max(1, maksimalnoStrok));
        setka.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        setka.constraintCount = strok;
        setka.startCorner = GridLayoutGroup.Corner.UpperLeft;
        setka.startAxis = GridLayoutGroup.Axis.Horizontal;
        setka.childAlignment = TextAnchor.MiddleRight;

        // Ðàçìåð ÿ÷åéêè = ðàçìåð ïðåôàáà êíîïêè
        if (prefabKnopki != null)
        {
            RectTransform pr = prefabKnopki.GetComponent<RectTransform>();
            if (pr != null) setka.cellSize = pr.rect.size;
        }
    }

    private int KolonokVSetke()
    {
        if (knopki.Count == 0) return 1;
        int strok = setka != null ? Mathf.Max(1, setka.constraintCount) : Mathf.Max(1, maksimalnoStrok);
        return Mathf.Max(1, Mathf.CeilToInt(knopki.Count / (float)strok));
    }

    // ===== Îòêðûòèå / çàêðûòèå =====

    public void Otkryt(RectTransform knopkaKategorii, int indeksStarta)
    {
        if (knopki.Count == 0) return;
        if (knopkaKategorii == null)
        {
            Debug.LogWarning("StrokaPredmetov.Otkryt: íå ïåðåäàíà êíîïêà êàòåãîðèè!");
            return;
        }

        GarantirovatInitsializatsiyu();
        if (!gameObject.activeInHierarchy)
        {
            Vector3 scale = rect.localScale;
            scale.x = 0f;
            rect.localScale = scale;
            gruppa.alpha = 0f;
        }
        gameObject.SetActive(true);
        PrimenitNastroykiSetki(knopki.Count);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Pozitsionirovat(knopkaKategorii);

        // -1 = ïåðâûé âõîä: ïðàâàÿ âåðõíÿÿ êíîïêà (áëèæàéøàÿ ê êàòåãîðèè)
        int indeks = indeksStarta >= 0 ? indeksStarta : KolonokVSetke() - 1;
        tekushiyIndeks = Mathf.Clamp(indeks, 0, knopki.Count - 1);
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
            rect.rotation = knopkaKategorii.rotation;
        }
        else
        {
            Debug.LogWarning("StrokaPredmetov: ðîäèòåëü íå RectTransform! Ïåðåìåñòè îáúåêò ïîä Canvas.");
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
        GarantirovatInitsializatsiyu();
        if (animatsiya != null) { StopCoroutine(animatsiya); animatsiya = null; }
        Vector3 s = rect.localScale; s.x = 0f; rect.localScale = s;
        gruppa.alpha = 0f;
        gruppa.interactable = false;
        gruppa.blocksRaycasts = false;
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

        float nachS = rect.localScale.x, konS = otkrytie ? 1f : 0f;
        float nachA = gruppa.alpha, konA = otkrytie ? 1f : 0f;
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

    // ===== Íàâèãàöèÿ ïî ñåòêå =====

    public bool ShagVpravo()
    {
        int cols = KolonokVSetke();
        int nachaloStroki = (tekushiyIndeks / cols) * cols;
        int posledniyVRyadu = Mathf.Min(nachaloStroki + cols - 1, knopki.Count - 1);
        if (tekushiyIndeks >= posledniyVRyadu) return false;
        tekushiyIndeks++;
        PodsvetitTekushiy();
        return true;
    }

    public bool ShagVlevo()
    {
        int cols = KolonokVSetke();
        if (tekushiyIndeks % cols <= 0) return false;
        tekushiyIndeks--;
        PodsvetitTekushiy();
        return true;
    }

    public void ShagVniz()
    {
        int cols = KolonokVSetke();
        int strok = setka != null ? Mathf.Max(1, setka.constraintCount) : 1;
        int ryad = tekushiyIndeks / cols;
        if (ryad >= strok - 1) return;

        int kolonka = tekushiyIndeks % cols;
        int target = (ryad + 1) * cols + kolonka;
        if (target >= knopki.Count) target = knopki.Count - 1; // íèæíÿÿ ñòðîêà êîðî÷å
        tekushiyIndeks = target;
        PodsvetitTekushiy();
    }

    public void ShagVverkh()
    {
        int cols = KolonokVSetke();
        int ryad = tekushiyIndeks / cols;
        if (ryad <= 0) return;

        int kolonka = tekushiyIndeks % cols;
        int target = (ryad - 1) * cols + kolonka;
        if (target >= knopki.Count) target = knopki.Count - 1;
        tekushiyIndeks = target;
        PodsvetitTekushiy();
    }

    public void PodsvetitTekushiy()
    {
        if (EventSystem.current == null) return;
        if (tekushiyIndeks >= 0 && tekushiyIndeks < knopki.Count && knopki[tekushiyIndeks] != null)
            EventSystem.current.SetSelectedGameObject(knopki[tekushiyIndeks].gameObject);
    }

    public void Podtverdit()
    {
        if (tekushiyIndeks < 0 || tekushiyIndeks >= knopki.Count) return;
        KnopkaPredmeta k = knopki[tekushiyIndeks];
        if (k != null && k.knopka != null && k.knopka.isActiveAndEnabled && k.knopka.IsInteractable())
            k.knopka.onClick.Invoke();
    }
}