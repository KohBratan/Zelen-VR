using System.Diagnostics;
using UnityEngine;

// Условные логи разработки. Информационные сообщения и предупреждения
// компилируются только в редакторе и development-сборках; в release
// вызовы выкидываются компилятором. Реальные ошибки конфигурации
// (LogError) сюда не переносятся — они остаются видимыми всегда.
public static class ZLog
{
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Info(string tekst, Object kontekst = null)
    {
        UnityEngine.Debug.Log(tekst, kontekst);
    }

    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Preduprezhdenie(string tekst, Object kontekst = null)
    {
        UnityEngine.Debug.LogWarning(tekst, kontekst);
    }
}
