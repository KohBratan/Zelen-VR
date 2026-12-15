using System;

// Чистая навигация по сетке/списку без зависимости от EventSystem и MonoBehaviour.
// Считает индексы; Unity-адаптеры (StrokaPredmetov, DzhoystikNavigatsiyaInventarya)
// применяют результат к Selectable и EventSystem.
//
// Раскладка сетки: построчная (row-major), индекс = строка * колонок + колонка.
// Последняя строка может быть неполной.
public sealed class GridNavigation
{
    private int kolichestvo;
    private int kolonok = 1;
    private Func<int, bool> dostupnost;

    public int TekushiyIndeks { get; private set; }
    public int Kolichestvo { get { return kolichestvo; } }
    public int Kolonok { get { return kolonok; } }
    public int Strok { get { return kolonok > 0 ? (kolichestvo + kolonok - 1) / kolonok : 0; } }
    public bool Pusto { get { return kolichestvo == 0; } }

    // Полная настройка: число элементов и колонок. dostupnost — необязательный
    // фильтр доступных элементов (null = все доступны).
    public void Nastroit(int kolichestvoElementov, int kolichestvoKolonok, Func<int, bool> dostupnostElementov = null)
    {
        kolichestvo = Math.Max(0, kolichestvoElementov);
        kolonok = Math.Max(1, kolichestvoKolonok);
        dostupnost = dostupnostElementov;
        int perviy = PervyDostupny();
        TekushiyIndeks = perviy >= 0 ? perviy : 0;
    }

    // Сетка с фиксированным числом строк (GridLayoutGroup FixedRowCount):
    // колонок = ceil(элементов / строк).
    public void NastroitPoKolichestvuStrok(int kolichestvoElementov, int kolichestvoStrok, Func<int, bool> dostupnostElementov = null)
    {
        int strok = Math.Max(1, kolichestvoStrok);
        int cols = kolichestvoElementov > 0 ? Math.Max(1, (int)Math.Ceiling(kolichestvoElementov / (double)strok)) : 1;
        Nastroit(kolichestvoElementov, cols, dostupnostElementov);
    }

    // Сетка с фиксированным числом колонок (GridLayoutGroup FixedColumnCount).
    public void NastroitPoKolichestvuKolonok(int kolichestvoElementov, int kolichestvoKolonok, Func<int, bool> dostupnostElementov = null)
    {
        Nastroit(kolichestvoElementov, Math.Max(1, kolichestvoKolonok), dostupnostElementov);
    }

    public bool Dostupen(int indeks)
    {
        return indeks >= 0 && indeks < kolichestvo && (dostupnost == null || dostupnost(indeks));
    }

    // Первый доступный элемент; -1, если доступных нет (или список пуст).
    public int PervyDostupny()
    {
        for (int i = 0; i < kolichestvo; i++)
            if (Dostupen(i)) return i;
        return -1;
    }

    // Принудительно установить индекс (с ограничением по диапазону).
    public void UstanovitIndeks(int indeks)
    {
        if (kolichestvo == 0) { TekushiyIndeks = 0; return; }
        TekushiyIndeks = Math.Min(Math.Max(indeks, 0), kolichestvo - 1);
    }

    // Шаг влево/вправо в пределах текущей строки. false — край строки, индекс не изменён.
    public bool ShagVpravo() { return ShagGorizontalno(1); }
    public bool ShagVlevo() { return ShagGorizontalno(-1); }

    public bool ShagGorizontalno(int napravlenie)
    {
        if (Pusto) return false;
        int kandidat = TekushiyIndeks + napravlenie;
        if (kandidat < 0 || kandidat >= kolichestvo) return false;
        int kolonkaKandidata = kandidat % kolonok;
        // Шаг вправо в первую колонку или влево в последнюю = переход на другую строку.
        if (napravlenie > 0 && kolonkaKandidata == 0) return false;
        if (napravlenie < 0 && kolonkaKandidata == kolonok - 1) return false;
        if (!Dostupen(kandidat)) return false;
        TekushiyIndeks = kandidat;
        return true;
    }

    // Шаг вверх/вниз по той же колонке. false — граница сетки, индекс не изменён.
    public bool ShagVniz() { return ShagVertikalno(1); }
    public bool ShagVverkh() { return ShagVertikalno(-1); }

    // Нециклический шаг: за границей — false; неполная последняя строка — последний элемент.
    public bool ShagVertikalno(int napravlenie)
    {
        if (Pusto) return false;
        int strokVsego = Strok;
        int stroka = TekushiyIndeks / kolonok;
        int novayaStroka = stroka + napravlenie;
        if (novayaStroka < 0 || novayaStroka >= strokVsego) return false;
        int kandidat = novayaStroka * kolonok + TekushiyIndeks % kolonok;
        if (kandidat >= kolichestvo) kandidat = kolichestvo - 1; // нижняя строка короче
        if (!Dostupen(kandidat)) return false;
        TekushiyIndeks = kandidat;
        return true;
    }

    // Циклический шаг по вертикали: строки идут по кругу, недоступные и
    // выходящие за пределы неполной строки кандидаты пропускаются.
    // Если в колонке нет доступного элемента — false, индекс не изменён.
    public bool ShagVertikalnoTsiklicheski(int napravlenie)
    {
        if (Pusto) return false;
        int strokVsego = Strok;
        int kolonka = TekushiyIndeks % kolonok;
        int stroka = TekushiyIndeks / kolonok;
        for (int popytka = 0; popytka < strokVsego; popytka++)
        {
            stroka = (stroka + napravlenie + strokVsego) % strokVsego;
            int kandidat = stroka * kolonok + kolonka;
            if (kandidat < kolichestvo && Dostupen(kandidat))
            {
                TekushiyIndeks = kandidat;
                return true;
            }
        }
        return false;
    }
}
