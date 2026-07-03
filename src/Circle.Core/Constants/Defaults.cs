namespace Circle.Core.Constants;

public static class DefaultFinanceCategories
{
    public static readonly string[] Names =
    [
        "Groceries", "Medicine", "Restaurant", "Telecom", "Transport",
        "Utilities", "Education", "Clothing", "Entertainment", "Health", "Other"
    ];

    public static readonly string[] NamesRu =
    [
        "Продукты", "Лекарства", "Ресторан", "Связь", "Транспорт",
        "ЖКХ", "Образование", "Одежда", "Развлечения", "Здоровье", "Прочее"
    ];
}

public static class StoreForwardLimits
{
    public const int TtlDays = 7;
    public const long MaxBytesPerPeer = 50 * 1024 * 1024;
}
