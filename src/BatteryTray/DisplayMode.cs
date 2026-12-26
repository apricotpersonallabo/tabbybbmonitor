namespace BatteryTray;

internal enum DisplayMode { Auto, Compact, Touch }

internal static class DisplayLayout
{
    public static bool IsTouch(DisplayMode mode, bool supported) =>
        mode == DisplayMode.Touch || mode == DisplayMode.Auto && supported;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    public static bool UseTouch(DisplayMode mode) => IsTouch(mode, GetSystemMetrics(95) > 0); // SM_MAXIMUMTOUCHES

    public static int Pixels(int logical, int dpi) => (logical * dpi + 48) / 96;

    public static bool SinglePane(int availableWidth, int dpi) => availableWidth < Pixels(840, dpi);

    public static Size WindowSize(Size area, int dpi) =>
        new(Math.Min(area.Width, Pixels(1200, dpi)), Math.Min(area.Height, Pixels(800, dpi)));
}

internal static partial class I18n
{
    public static (string Label, string Auto, string Compact, string Touch, string Back) DisplayText =>
        CurrentLanguage switch
        {
            "ja" => ("表示モード", "自動", "コンパクト", "タッチ", "戻る"),
            "zh-Hans" => ("显示模式", "自动", "紧凑", "触控", "返回"),
            "zh-Hant" => ("顯示模式", "自動", "精簡", "觸控", "返回"),
            "ko" => ("표시 모드", "자동", "간결하게", "터치", "뒤로"),
            "it" => ("Visualizzazione", "Automatica", "Compatta", "Tocco", "Indietro"),
            "es" => ("Modo de visualización", "Automático", "Compacto", "Táctil", "Volver"),
            "hi" => ("डिस्प्ले मोड", "स्वचालित", "कॉम्पैक्ट", "टच", "वापस"),
            "fr" => ("Affichage", "Automatique", "Compact", "Tactile", "Retour"),
            "ru" => ("Режим отображения", "Авто", "Компактный", "Сенсорный", "Назад"),
            "pt" => ("Modo de exibição", "Automático", "Compacto", "Toque", "Voltar"),
            "ar" => ("وضع العرض", "تلقائي", "مضغوط", "لمس", "رجوع"),
            "tr" => ("Görünüm", "Otomatik", "Kompakt", "Dokunmatik", "Geri"),
            "de" => ("Anzeigemodus", "Automatisch", "Kompakt", "Touch", "Zurück"),
            "id" => ("Mode tampilan", "Otomatis", "Ringkas", "Sentuh", "Kembali"),
            "vi" => ("Chế độ hiển thị", "Tự động", "Thu gọn", "Cảm ứng", "Quay lại"),
            "pl" => ("Tryb wyświetlania", "Automatyczny", "Kompaktowy", "Dotykowy", "Wstecz"),
            "th" => ("โหมดแสดงผล", "อัตโนมัติ", "กะทัดรัด", "สัมผัส", "กลับ"),
            _ => ("Display mode", "Automatic", "Compact", "Touch", "Back")
        };
}
