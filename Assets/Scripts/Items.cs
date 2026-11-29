using System.Collections.Generic;
using UnityEngine;

public enum Slot { Weapon, Helmet, Armor }
public enum Faction { Legion, Dynasty, Heralds, ShadowGuild }

public class Item
{
    public string id, name;
    public Slot slot;
    public Faction faction;
    public int tier;      // 1..3, 4 = ultra (glowing, with a perk, counts toward the faction's ultra set)
    public int style;     // helmet/armor look 0..3
    // 0 sword 1 axe 2 spear 3 hammer 4 dagger 5 katana 6 greatsword 7 scythe 8 halberd 9 mace 10 trident 11 nunchaku
    public int wtype;
    public float damage, reach, speed, crit;
    public int defense;
    public long price;
    public Perk perk;     // ultra weapons: what every landed weapon hit does on top of the damage
    public bool Ultra { get { return tier >= 4; } }
}

// passive effects of ultra weapons
public enum Perk { None, Burn, Quake, Thunder, Surge, Radiance, Pierce, Drain, Venom }


// a look for the hero: clothes, skin tone and a few extra details; armour and helmet go on top
public class Skin
{
    public string id, name, desc;
    public Color cloth, skinCol, accent, cape, eye;
    public bool glowEyes, metal;
    public int extra;
    public long price;
}

public static class Db
{
    public static readonly List<Item> All = new List<Item>();
    public static readonly Dictionary<string, Item> ById = new Dictionary<string, Item>();

    static readonly string[] TierName = { "Iron", "Steel", "Mythic" };
    static readonly float[] TierMul = { 1f, 1.7f, 2.6f };

    // ---------- economy: what things cost (rewards are in GameMain.Rewards) ----------
    // an arcade win pays 2 000 + 150 x level^2, a full campaign about 4.4M, an ultra set about 11M
    static readonly float[] WPrice = { 1500f, 9000f, 45000f };             // weapons per tier, +20% per heavier type
    static readonly long[] HPrice = { 1200, 7000, 35000, 70000 };          // helmets by style
    static readonly long[] APrice = { 2000, 10000, 50000, 100000 };        // armor by style

    // base stats per weapon type, before the faction's own style is applied
    static readonly float[] Dmg = { 10, 14, 9, 18, 6, 11, 16, 13, 14, 12, 10, 8 };
    static readonly float[] Reach = { 1.7f, 1.6f, 2.4f, 1.5f, 1.1f, 1.9f, 2.2f, 2.3f, 2.6f, 1.4f, 2.5f, 1.5f };
    static readonly float[] Spd = { 1f, 0.8f, 0.95f, 0.6f, 1.5f, 1.25f, 0.7f, 0.85f, 0.75f, 0.9f, 1f, 1.6f };

    // each faction fights its own way
    //                                      Legion Dynasty Heralds Shadow
    static readonly float[] DmgMod   = { 1.30f, 0.90f, 1.00f, 1.00f };   // Legion: heavy hitters
    static readonly float[] SpdMod   = { 0.90f, 1.40f, 1.05f, 1.10f };   // Dynasty: fast combos
    static readonly float[] ReachMod = { 1.00f, 1.00f, 1.20f, 1.00f };   // Heralds: long, precise
    static readonly float[] CritMod  = { 0.05f, 0.08f, 0.30f, 0.12f };  // Heralds: precision = crits

    static readonly int[][] WTypes =
    {
        new[] { 0, 6, 3, 1, 8, 9 },    // Legion: gladius, greatsword, warhammer, axe, halberd, mace
        new[] { 11, 4, 0, 2, 7 },      // Dynasty: nunchaku, twin dirk, jian, guandao, moon scythe
        new[] { 5, 0, 2, 10, 4 },      // Heralds: katana, blade, lance, trident, dagger
        new[] { 4, 7, 0, 2, 10 },      // Shadow Guild: kris, scythe, fang, spear, trident
    };
    static readonly string[][] WNames =
    {
        new[] { "Gladius", "Imperator Greatsword", "Warhammer", "Legion Axe", "Legion Halberd", "Legion Mace" },
        new[] { "Dragon Nunchaku", "Twin Dirk", "Jian", "Guandao", "Moon Scythe" },
        new[] { "Dawn Katana", "Herald Blade", "Lance of Dawn", "Halo Trident", "Light Dagger" },
        new[] { "Shade Kris", "Death Scythe", "Night Fang", "Void Spear", "Nightmare Trident" },
    };
    static readonly string[] Traits =
    {
        "тяжёлое оружие: огромный урон, медленные удары",
        "быстрые серии ударов, нунчаки",
        "точность: длинный выпад и частые криты, катана",
        "хитрость: быстрые удары и криты",
    };

    static readonly string[][] HNames =
    {
        new[] { "Legion Cap", "Crested Helm", "Centurion Horns", "Iron Visage" },
        new[] { "Bamboo Cap", "Jade Crest", "Dragon Horns", "Emperor Mask" },
        new[] { "Herald Hood", "Dawn Crest", "Seraph Horns", "Sun Visor" },
        new[] { "Shade Cowl", "Night Crest", "Demon Horns", "Void Mask" },
    };
    static readonly string[][] ANames =
    {
        new[] { "Legion Tunic", "Chainmail", "Plate Cuirass", "Fortress Armor" },
        new[] { "Silk Robe", "Scale Vest", "Lacquer Plate", "Dragon Armor" },
        new[] { "Herald Robe", "Light Mail", "Radiant Plate", "Sunforged Armor" },
        new[] { "Shadow Garb", "Dark Mail", "Night Plate", "Abyss Armor" },
    };

    public static readonly Skin[] Skins =
    {
        new Skin { id = "S0", name = "Классика", desc = "простая тёмная одежда", cloth = C(0.2f, 0.2f, 0.26f), skinCol = C(0.92f, 0.74f, 0.57f), accent = C(0.26f, 0.17f, 0.12f), eye = Color.black, price = 0 },
        new Skin { id = "S1", name = "Ниндзя", desc = "чёрный костюм, красная повязка, маска", cloth = C(0.07f, 0.07f, 0.09f), skinCol = C(0.92f, 0.74f, 0.57f), accent = C(0.8f, 0.1f, 0.1f), eye = Color.black, extra = 1, price = 25000 },
        new Skin { id = "S2", name = "Самурай", desc = "алое кимоно, золотой пояс, пучок", cloth = C(0.52f, 0.08f, 0.1f), skinCol = C(0.9f, 0.72f, 0.55f), accent = C(0.92f, 0.78f, 0.34f), eye = Color.black, extra = 2, price = 60000 },
        new Skin { id = "S3", name = "Королевский", desc = "белые одежды, золото, пурпурный плащ", cloth = C(0.9f, 0.9f, 0.95f), skinCol = C(0.95f, 0.8f, 0.66f), accent = C(0.95f, 0.8f, 0.3f), cape = C(0.45f, 0.1f, 0.6f), eye = C(0.1f, 0.3f, 0.8f), extra = 3, price = 120000 },
        new Skin { id = "S4", name = "Зомби", desc = "зелёная кожа, лохмотья, светящиеся глаза", cloth = C(0.28f, 0.32f, 0.22f), skinCol = C(0.55f, 0.72f, 0.46f), accent = C(0.35f, 0.25f, 0.18f), eye = C(0.5f, 1f, 0.3f), glowEyes = true, extra = 5, price = 200000 },
        new Skin { id = "S5", name = "Демон", desc = "красная кожа, рога, огненный взгляд", cloth = C(0.14f, 0.02f, 0.03f), skinCol = C(0.72f, 0.18f, 0.15f), accent = C(0.1f, 0.08f, 0.08f), eye = C(1f, 0.6f, 0.1f), glowEyes = true, extra = 4, price = 350000 },
        new Skin { id = "S6", name = "Робот", desc = "металлический корпус, антенна, ядро", cloth = C(0.42f, 0.45f, 0.5f), skinCol = C(0.62f, 0.65f, 0.7f), accent = C(0.2f, 0.9f, 1f), eye = C(0.2f, 0.9f, 1f), glowEyes = true, metal = true, extra = 6, price = 600000 },
        new Skin { id = "S7", name = "Золотой воин", desc = "золото с головы до ног и сияющая аура", cloth = C(0.85f, 0.66f, 0.2f), skinCol = C(0.95f, 0.8f, 0.45f), accent = C(1f, 0.9f, 0.5f), eye = Color.white, glowEyes = true, metal = true, extra = 7, price = 1500000 },
    };

    static Color C(float r, float g, float b) { return new Color(r, g, b); }

    public static string Trait(Faction f) { return Traits[(int)f]; }

    public static Color FactionColor(Faction f)
    {
        switch (f)
        {
            case Faction.Legion: return new Color(0.8f, 0.15f, 0.15f);
            case Faction.Dynasty: return new Color(0.15f, 0.65f, 0.4f);
            case Faction.Heralds: return new Color(0.3f, 0.55f, 0.95f);
            default: return new Color(0.55f, 0.2f, 0.75f);
        }
    }

    public static Color Tinted(Faction f, int tier)
    {
        Color b = FactionColor(f);
        if (tier <= 1) return Color.Lerp(b, Color.gray, 0.45f);
        if (tier == 3) return Color.Lerp(b, Color.white, 0.25f);
        if (tier >= 4) return Color.Lerp(b, new Color(1f, 0.84f, 0.35f), 0.3f);   // ultra: gilded
        return b;
    }

    // ---------- ultra gear: one set per faction, absurdly expensive ----------
    public static readonly string[] PerkText =
    {
        "",
        "каждый удар поджигает врага на 3 с",
        "каждый удар оглушает: враг замирает на 0.6 с",
        "30% шанс ударить молнией: паралич на 1.2 с",
        "энергия за удары копится втрое быстрее",
        "криты лечат тебя на 40% нанесённого урона",
        "удары пробивают любую броню и блок",
        "вампиризм: 25% урона уходит тебе в здоровье",
        "каждый удар отравляет на 4 с, яд складывается",
    };

    public static readonly string[] SetName = { "Несокрушимый легат", "Гнев дракона", "Нимб рассвета", "Неуловимая тень" };
    public static readonly string[] SetText =
    {
        "здоровье ×1.6, урон по тебе ещё −15%",
        "энергия копится вдвое быстрее, раунд начинается с 1 зарядом",
        "регенерация 2% здоровья в секунду",
        "30% ударов по тебе проходят сквозь тень",
    };

    // the ultra weapon of a faction: 0 = the first (bosses carry it), 1 = the second
    public static Item UltraWeapon(Faction f, int i) { return Get("U_W_" + (int)f + "_" + i); }

    static void AddUltra()
    {
        // per faction: name, weapon type, perk, damage, crit, price
        var w = new[]
        {
            new { f = 0, i = 0, n = "Клинок Императора",       t = 6,  p = Perk.Burn,     d = 96f,  c = 0.15f, pr = 5000000L },
            new { f = 0, i = 1, n = "Молот Титана",            t = 3,  p = Perk.Quake,    d = 112f, c = 0.12f, pr = 4000000L },
            new { f = 1, i = 0, n = "Нунчаки Небесного Дракона", t = 11, p = Perk.Thunder, d = 52f,  c = 0.2f,  pr = 5000000L },
            new { f = 1, i = 1, n = "Коса Лунного Дракона",    t = 7,  p = Perk.Surge,    d = 70f,  c = 0.18f, pr = 4000000L },
            new { f = 2, i = 0, n = "Катана Серафима",         t = 5,  p = Perk.Radiance, d = 74f,  c = 0.6f,  pr = 5000000L },
            new { f = 2, i = 1, n = "Копьё Архангела",         t = 2,  p = Perk.Pierce,   d = 66f,  c = 0.45f, pr = 4000000L },
            new { f = 3, i = 0, n = "Коса Пустоты",            t = 7,  p = Perk.Drain,    d = 80f,  c = 0.3f,  pr = 5000000L },
            new { f = 3, i = 1, n = "Кинжал Безлунья",         t = 4,  p = Perk.Venom,    d = 44f,  c = 0.35f, pr = 4000000L },
        };
        foreach (var x in w)
            Add(new Item
            {
                id = "U_W_" + x.f + "_" + x.i, name = x.n, slot = Slot.Weapon, faction = (Faction)x.f, tier = 4, wtype = x.t,
                damage = x.d, crit = x.c, perk = x.p, price = x.pr,
                reach = Mathf.Round(Reach[x.t] * ReachMod[x.f] * 1.1f * 100f) / 100f,
                speed = Mathf.Round(Spd[x.t] * SpdMod[x.f] * 1.15f * 100f) / 100f,
            });
        string[] hn = { "Корона Легата", "Маска Нефритового Дракона", "Нимб Архонта", "Венец Безлунья" };
        string[] an = { "Доспех Вечного Легиона", "Чешуя Небесного Дракона", "Латы Рассвета", "Плащ Пустоты" };
        for (int f = 0; f < 4; f++)
        {
            Add(new Item { id = "U_H_" + f, name = hn[f], slot = Slot.Helmet, faction = (Faction)f, tier = 4, style = 3, defense = 110, price = 2500000L });
            Add(new Item { id = "U_A_" + f, name = an[f], slot = Slot.Armor, faction = (Faction)f, tier = 4, style = 3, defense = 160, price = 3500000L });
        }
    }

    // a full ultra set of one faction: any ultra weapon of it plus its ultra helmet and armor; -1 if none
    public static int SetOf(Item w, Item h, Item a)
    {
        if (w == null || h == null || a == null || !w.Ultra || !h.Ultra || !a.Ultra) return -1;
        if (w.faction != h.faction || w.faction != a.faction) return -1;
        return (int)w.faction;
    }

    static Db()
    {
        for (int f = 0; f < 4; f++)
        {
            Faction fac = (Faction)f;
            for (int t = 1; t <= 3; t++)
                for (int i = 0; i < WTypes[f].Length; i++)
                {
                    int w = WTypes[f][i];
                    float m = TierMul[t - 1];
                    Add(new Item
                    {
                        id = "W_" + f + "_" + w + "_" + t, name = TierName[t - 1] + " " + WNames[f][i],
                        slot = Slot.Weapon, faction = fac, tier = t, wtype = w,
                        damage = Mathf.Round(Dmg[w] * m * DmgMod[f]),
                        reach = Mathf.Round(Reach[w] * ReachMod[f] * 100f) / 100f,
                        speed = Mathf.Round(Spd[w] * SpdMod[f] * 100f) / 100f,
                        crit = CritMod[f] + (t - 1) * 0.03f,
                        price = (long)(WPrice[t - 1] * (1 + i * 0.2f) / 100f) * 100,
                    });
                }
            for (int i = 0; i < 4; i++)
            {
                Add(new Item
                {
                    id = "H_" + f + "_" + i, name = HNames[f][i], slot = Slot.Helmet, faction = fac,
                    tier = Mathf.Min(3, i + 1), style = i, defense = 8 + i * 10, price = HPrice[i],
                });
                Add(new Item
                {
                    id = "A_" + f + "_" + i, name = ANames[f][i], slot = Slot.Armor, faction = fac,
                    tier = Mathf.Min(3, i + 1), style = i, defense = 12 + i * 14, price = APrice[i],
                });
            }
        }
        AddUltra();
    }

    static void Add(Item it) { All.Add(it); ById[it.id] = it; }

    // no weapon: fighting with bare fists, keeping the faction's style and powers
    public static bool IsFist(Item it) { return it != null && it.id.StartsWith("FIST_"); }
    public static Item Fists(Faction f)
    {
        string id = "FIST_" + (int)f;
        Item it;
        if (!ById.TryGetValue(id, out it))
        {
            it = new Item { id = id, name = "Кулаки", slot = Slot.Weapon, faction = f, tier = 1, wtype = 4, damage = 7, reach = 0.8f, speed = 1.3f, crit = 0.1f };
            ById[id] = it;
        }
        return it;
    }

    public static Item Get(string id) { Item it; return id != null && ById.TryGetValue(id, out it) ? it : null; }
}
