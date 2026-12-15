// Типизированные категории насаждений. Serialized-поле Nasazhdenie.kategoriya
// остаётся строкой для совместимости с префабами; новая логика использует enum.
public enum PlantCategory
{
    Unknown,
    Tree,
    Bush,
    Flower,
    Grass,
    FlowerBed,
    Section
}

// Единый преобразователь существующих строковых категорий в PlantCategory.
public static class PlantCategoryConverter
{
    public static PlantCategory IzStroki(string kategoriya)
    {
        switch (kategoriya)
        {
            case "Деревья":
            case "Дерево":
                return PlantCategory.Tree;
            case "Кусты":
            case "Куст":
                return PlantCategory.Bush;
            case "Цветы":
                return PlantCategory.Flower;
            case "Газон":
                return PlantCategory.Grass;
            case "Клумбы":
                return PlantCategory.FlowerBed;
            case "Секции":
                return PlantCategory.Section;
            default:
                return PlantCategory.Unknown;
        }
    }

    public static string VStroku(PlantCategory kategoriya)
    {
        switch (kategoriya)
        {
            case PlantCategory.Tree: return "Деревья";
            case PlantCategory.Bush: return "Кусты";
            case PlantCategory.Flower: return "Цветы";
            case PlantCategory.Grass: return "Газон";
            case PlantCategory.FlowerBed: return "Клумбы";
            case PlantCategory.Section: return "Секции";
            default: return string.Empty;
        }
    }

    public static bool EtoDerevoIliKust(PlantCategory kategoriya)
    {
        return kategoriya == PlantCategory.Tree || kategoriya == PlantCategory.Bush;
    }

    public static bool EtoRastenieDlyaKlumby(PlantCategory kategoriya)
    {
        return EtoDerevoIliKust(kategoriya) || kategoriya == PlantCategory.Flower;
    }
}
