using System;
using System.Collections.Generic;
using UnityEngine;

namespace SqueezeDemo
{
    [Serializable]
    public class MaterialDef
    {
        public string id;
        public string name;
        public int cost;
        public int baseValue;
        public string[] tags;
        public string color;
        public string bagSound;
    }

    [Serializable]
    public class PresetDef
    {
        public string name;
        public string filling;
        public string addon;
        public string deco;
        public string bag;
    }

    [Serializable]
    public class DemoConfig
    {
        public int moldBonus = 3;
        public MaterialDef[] fillings;
        public MaterialDef[] addons;
        public MaterialDef[] decos;
        public MaterialDef[] bags;
        public PresetDef[] presets;
    }

    public class Recipe
    {
        public MaterialDef filling;
        public MaterialDef addon;
        public MaterialDef deco;
        public MaterialDef bag;
        public int baseValue;
        public int unitCost;
        public readonly List<string> sensoryTags = new List<string>();

        public bool HasTag(string tag)
        {
            return sensoryTags.Contains(tag);
        }
    }

    public static class DemoCatalog
    {
        public static readonly string[] SensoryOrder = { "脆", "爆浆", "拉丝", "软糯", "闪" };

        public static DemoConfig Load()
        {
            var asset = Resources.Load<TextAsset>("demo-config");
            if (asset != null)
            {
                var config = JsonUtility.FromJson<DemoConfig>(asset.text);
                if (config != null && config.fillings != null && config.fillings.Length > 0 &&
                    config.addons != null && config.decos != null && config.bags != null)
                {
                    return config;
                }
            }

            Debug.LogWarning("demo-config.json 未找到或不完整，使用内置配方表。");
            return Fallback();
        }

        public static Recipe BuildRecipe(DemoConfig config, MaterialDef filling, MaterialDef addon,
            MaterialDef deco, MaterialDef bag)
        {
            var recipe = new Recipe
            {
                filling = filling,
                addon = addon,
                deco = deco,
                bag = bag
            };

            recipe.baseValue = config.moldBonus + filling.baseValue + addon.baseValue + deco.baseValue + bag.baseValue;
            recipe.unitCost = filling.cost + addon.cost + deco.cost + bag.cost;

            var found = new HashSet<string>();
            AddTags(found, filling.tags);
            AddTags(found, addon.tags);
            AddTags(found, deco.tags);
            AddTags(found, bag.tags);

            foreach (var tag in SensoryOrder)
            {
                if (found.Contains(tag))
                {
                    recipe.sensoryTags.Add(tag);
                }
            }

            return recipe;
        }

        private static void AddTags(HashSet<string> target, string[] tags)
        {
            if (tags == null) return;
            foreach (var tag in tags)
            {
                if (!string.IsNullOrEmpty(tag))
                {
                    target.Add(tag);
                }
            }
        }

        public static int IndexOf(MaterialDef[] list, string id)
        {
            for (var i = 0; i < list.Length; i++)
            {
                if (list[i].id == id) return i;
            }
            return 0;
        }

        public static Color ParseColor(string hex, Color fallback)
        {
            Color color;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out color))
            {
                return color;
            }
            return fallback;
        }

        private static MaterialDef M(string id, string name, int cost, int baseValue, string color, params string[] tags)
        {
            return new MaterialDef
            {
                id = id,
                name = name,
                cost = cost,
                baseValue = baseValue,
                color = color,
                tags = tags
            };
        }

        private static MaterialDef Bag(string id, string name, int cost, int baseValue, string sound, string color)
        {
            return new MaterialDef
            {
                id = id,
                name = name,
                cost = cost,
                baseValue = baseValue,
                tags = new string[0],
                bagSound = sound,
                color = color
            };
        }

        private static DemoConfig Fallback()
        {
            return new DemoConfig
            {
                moldBonus = 3,
                fillings = new[]
                {
                    M("cream", "奶油", 5, 10, "#FFF3D6", "软糯"),
                    M("jam", "果酱", 7, 14, "#E9485A", "爆浆"),
                    M("crunch", "脆珠馅", 9, 17, "#F0A24A", "脆"),
                    M("mochi", "麻糬", 10, 19, "#E8D2B5", "拉丝")
                },
                addons = new[]
                {
                    M("none", "无", 0, 0, "#FFFFFF"),
                    M("crunch", "脆珠", 4, 8, "#F5B041", "脆"),
                    M("glitter", "闪粉", 4, 8, "#FFE066", "闪"),
                    M("stretch", "拉丝糖", 5, 9, "#F7E2C6", "拉丝")
                },
                decos = new[]
                {
                    M("none", "无", 0, 0, "#FFFFFF"),
                    M("shell", "脆壳糖衣", 3, 8, "#F7D9E3", "脆"),
                    M("candy", "彩色糖粒", 4, 8, "#FFB703", "闪")
                },
                bags = new[]
                {
                    Bag("clear", "透明脆袋", 3, 6, "crisp", "#BFE8FF"),
                    Bag("frosted", "磨砂袋", 4, 7, "muffled", "#D9D9E8")
                },
                presets = new[]
                {
                    new PresetDef { name = "脆壳爆浆", filling = "jam", addon = "none", deco = "shell", bag = "clear" },
                    new PresetDef { name = "拉丝闪粉", filling = "mochi", addon = "glitter", deco = "candy", bag = "frosted" },
                    new PresetDef { name = "软糯", filling = "cream", addon = "none", deco = "none", bag = "clear" },
                    new PresetDef { name = "极脆", filling = "crunch", addon = "crunch", deco = "shell", bag = "clear" }
                }
            };
        }
    }
}
