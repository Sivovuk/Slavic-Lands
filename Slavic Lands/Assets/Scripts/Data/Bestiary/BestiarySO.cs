using System.Collections.Generic;
using UnityEngine;

namespace Data.Bestiary
{
    /// <summary>
    /// Bestiary texts (Phase 7). One entry per creature kind; <see cref="Entry.Kind"/> must match the EntitySO asset
    /// name (EntityBase.KindName). The first kill unlocks the lore, <see cref="Entry.KillsForTip"/> kills the tactical tip.
    /// The asset lives in Resources/Bestiary; without it the defaults below are used.
    /// </summary>
    [CreateAssetMenu(fileName = "Bestiary", menuName = "Slavic Lands/Bestiary")]
    public class BestiarySO : ScriptableObject
    {
        public enum Category { Animal, DungeonCreature, Boss }

        [System.Serializable]
        public class Entry
        {
            public string Kind;
            public string DisplayName;
            public Category Category;
            [TextArea(2, 5)] public string Lore;
            [TextArea(2, 4)] public string Tip;
            [Min(1)] public int KillsForTip = 3;
        }

        public const string ResourcePath = "Bestiary/Bestiary";

        [SerializeField] private List<Entry> _entries = CreateDefaults();

        public IReadOnlyList<Entry> Entries => _entries;

        private static BestiarySO _loaded;

        /// <summary>The project asset, or a runtime instance with the default texts.</summary>
        public static BestiarySO Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<BestiarySO>(ResourcePath);
            if (_loaded == null) _loaded = CreateInstance<BestiarySO>();
            return _loaded;
        }

        public Entry Find(string kind)
        {
            foreach (var entry in _entries)
                if (entry.Kind == kind) return entry;
            return null;
        }

        private static Entry E(string kind, string name, Category category, string lore, string tip, int killsForTip = 3) =>
            new Entry { Kind = kind, DisplayName = name, Category = category, Lore = lore, Tip = tip, KillsForTip = killsForTip };

        public static List<Entry> CreateDefaults() => new List<Entry>
        {
            // --- Animals ---
            E("Rabbit", "Zec", Category.Animal,
                "Plašljiva šumska životinja. Stari kažu da zec koji pretrči put najavljuje nevolju.",
                "Beži čim te vidi. Luk je najbrži način da ga uloviš. Daje meso."),
            E("Stag", "Jelen", Category.Animal,
                "Gospodar proplanaka, Živina životinja. Njegovi rogovi se kače iznad vrata za zdravlje doma.",
                "Ne napada, ali beži brzo. Prikradi se ili ga gađaj lukom. Jelenja koža ide Živi."),
            E("Wolf", "Vuk", Category.Animal,
                "Dažbogov pas. Vuk se ne pominje imenom posle mraka, da ne bi čuo i došao.",
                "Napada čim te vidi, a noću vidi dalje. Blokiraj crveni nalet, pa uzvrati. Vučja koža ide Dažbogu."),
            E("Bear", "Medved", Category.Animal,
                "Velesov stražar. Lovci ga zovu „onaj koji zna med“, jer mu se pravo ime ne izgovara.",
                "Udara teško i dugo izdrži. Ne stoj u mestu: dash u stranu, pa napad sa leđa. Medveđa koža ide Velesu."),
            E("Eagle", "Orao", Category.Animal,
                "Perunova ptica, sedi na vrhu svetskog drveta i gleda na sve tri strane sveta.",
                "Ne napada, ali leti, pa ga dohvata samo luk. Perje ide Perunu i za strele."),

            // --- Dungeon creatures ---
            E("Drekavac", "Drekavac", Category.DungeonCreature,
                "Duša nekrštenog deteta koja vrišti u noći. Kažu da onaj ko čuje njegov krik ne spava do zore.",
                "Juri pravo na tebe. Kad zatreperi crveno, podigni štit ili se izmakni, pa udari."),
            E("Rusalka", "Rusalka", Category.DungeonCreature,
                "Udavljena devojka koja peva sa vode i mami putnike. Njena pesma je lepa koliko i opasna.",
                "Drži se na razdaljini i baca vodu. Približi se brzo, između dva hica."),
            E("Milosnica", "Milosnica", Category.DungeonCreature,
                "Vila koja ne dodiruje zemlju. Ljubazna je samo prema onome ko je ne gleda u oči.",
                "Nikad ne sleće. Samo luk je dohvata. Pomeri se kad zasija plavo."),
            E("Nezit", "Nežit", Category.DungeonCreature,
                "Nečastivi duh bolesti koji se uvlači u kosti. Bele luk na pragu ga drži dalje od kuće.",
                "Napada izbliza i ne odustaje. Udarac štitom ga ošamuti i prekine napad."),
            E("Talason", "Talason", Category.DungeonCreature,
                "Senka ubijenog čoveka zazidana u temelj. Čuva podzemne hodnike umesto zidova koje drži.",
                "Gađa iz daljine i hica su mu spori. Prilazi u cik-cak, ne pravo."),
            E("Psoglav", "Psoglav", Category.DungeonCreature,
                "Čovek sa psećom glavom i jednim okom na čelu. Živi u pećinama i hrani se onima koji zalutaju.",
                "Brz i jak u blizini. Blokiraj crveni nalet, pa uzvrati Zamahom."),
            E("Vampir", "Vampir", Category.DungeonCreature,
                "Mrtvac koji ustaje iz groba i pije krv živih. Glog i beli luk su mu najgori neprijatelji.",
                "Krade život udarcima i ume da se stvori iza tebe. Ne okreći mu leđa, drži štit ka njemu."),
            E("Todorac", "Todorac", Category.DungeonCreature,
                "Konjanik u gvozdenom oklopu koji jaše u Todorovoj nedelji i gazi sve na putu.",
                "Zalet se vidi izdaleka. Izmakni se u stranu dash-om i udari dok se okreće."),
            E("Lesi", "Leši", Category.DungeonCreature,
                "Šumski duh koji zavodi putnike u krug. Vidi se samo kad on to hoće.",
                "Baca rasute hice iz daljine. Kreći se bočno, ne stoj na jednom mestu."),
            E("Ala", "Ala", Category.DungeonCreature,
                "Demon oluje koji donosi grad i proždire useve. Lebdi u crnom oblaku nad poljima.",
                "Leti visoko i gađa odozgo. Samo luk je dohvata, a Perunov blagoslov pomaže."),

            // --- Bosses ---
            E("Patuljak", "Patuljak", Category.Boss,
                "Kralj podzemnih rudnika, čuvar blaga dubokih ležišta. Kuje oružje koje niko ne sme da nosi.",
                "Pazi na narandžasti krug: udar o zemlju se ne blokira, izađi iz njega. Kad pobesni, napada brže.", 1),
            E("Zmaj", "Zmaj", Category.Boss,
                "Ognjeni zmaj iz najdublje tame. Narod veruje da zmajevi brane polja od Ale, ali ovaj čuva samo sebe.",
                "Izbliza udara, izdaleka baca vatru. Ponesi napitke i strele, i ne ostaj dugo u mestu.", 1),
        };
    }
}
