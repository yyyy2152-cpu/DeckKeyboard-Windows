using System;
using System.Globalization;

namespace DeckKeyboard;

internal static class UiLanguage
{
    internal static bool English { get; set; } =
        !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase);
    internal static string Text(string ru, string en) => English ? en : ru;
}
