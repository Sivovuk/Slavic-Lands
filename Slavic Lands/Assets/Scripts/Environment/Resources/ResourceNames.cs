namespace Gameplay.Resources
{
    /// <summary>Serbian display names for resources (UI text). Keep in sync with <see cref="ResourceType"/>.</summary>
    public static class ResourceNames
    {
        public static string GetDisplayName(ResourceType type) => type switch
        {
            ResourceType.Wood => "Drvo",
            ResourceType.Stone => "Kamen",
            ResourceType.Hide => "Koža",
            ResourceType.Food => "Hrana",
            ResourceType.Coal => "Ugalj",
            ResourceType.Iron => "Gvožđe",
            ResourceType.Gold => "Zlato",
            ResourceType.Crystal => "Kristal",
            ResourceType.RawMeat => "Sirovo meso",
            ResourceType.Feathers => "Perje",
            ResourceType.Arrows => "Strele",
            ResourceType.Sapling => "Mladice",
            ResourceType.Gros => "Groš",
            ResourceType.CookedMeat => "Kuvano meso",
            ResourceType.HealthPotion => "Napitak zdravlja",
            ResourceType.Herb => "Lekovita biljka",
            ResourceType.WolfPelt => "Vučja koža",
            ResourceType.BearPelt => "Medveđa koža",
            ResourceType.DeerHide => "Jelenja koža",
            ResourceType.Trophy => "Trofej",
            ResourceType.DragonScale => "Zmajeva krljušt",
            _ => type.ToString()
        };

    }
}
