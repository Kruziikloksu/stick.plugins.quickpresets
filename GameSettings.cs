using System;
using System.Collections.Generic;
using System.Reflection;
using LevelEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickPresets
{
    internal static class GameSettings
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly MethodInfo Set = typeof(Toggle).GetMethod("Set", Private, null,
            new[] { typeof(bool), typeof(bool) }, null);

        static T Field<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, Private).GetValue(target);
        }

        static void Call(object target, string name, params object[] args)
        {
            target.GetType().GetMethod(name, Private).Invoke(target, args);
        }

        // Avoid firing the original save and pool rebuild callbacks once per checkbox.
        static void Sync(Toggle toggle, bool on, object categoryOwner = null)
        {
            if (!toggle) return;
            if (toggle.isOn != on) Set.Invoke(toggle, new object[] { on, false });
            if (categoryOwner != null) Call(categoryOwner, "UpdateCategoryColor", toggle);
        }

        internal static Preset Capture(bool maps, string name)
        {
            var snapshot = new Preset(maps, name);
            Transfer(snapshot, false);
            return snapshot;
        }

        internal static string Apply(Preset preset)
        {
            if (MatchmakingHandler.IsNetworkMatch && !MultiplayerManager.IsAllowedToChangeOptions)
                throw new InvalidOperationException("当前房间不允许你改设置。请由非公开房间的房主应用。");
            var before = Capture(preset.Maps, preset.Name);
            try
            {
                int enabled = Transfer(preset, true);
                PlayerPrefs.Save();
                if (preset.Maps)
                    return enabled == 0 ? "官方图已全关。若没有其他可选图，原版会回退到全部地图。" :
                        "已应用「" + preset.Name + "」，下次选图生效。官方图已勾选 " + enabled + " 张。";
                return "已应用「" + preset.Name + "」，掉落频率 " + preset.Summary + "，菜单选中 " + enabled + " 种。";
            }
            catch
            {
                Transfer(before, true);
                PlayerPrefs.Save();
                throw;
            }
        }

        static int Transfer(Preset preset, bool apply)
        {
            if (!GameManager.Instance) throw new InvalidOperationException("请等待游戏初始化完成。");
            return preset.Maps ? Maps(preset, apply) : Drops(preset, apply);
        }

        static int Maps(Preset p, bool apply)
        {
            var handler = MapSelectionHandler.Instance;
            if (!handler) throw new InvalidOperationException("地图列表尚未就绪。");
            var categories = Field<List<MapSelectionHandler.MapCategoryUI>>(handler, "m_Categories");
            var levels = handler.GetComponent<LevelSelection>();
            var saved = Field<MapSelectionHandler.SavedMaps>(handler, "m_Saved");
            if (saved == null || saved.SaveableCategories == null)
                throw new InvalidOperationException("请等待地图初始化完成。");
            int total = 0, enabled = 0;
            for (int world = 0; world < (int)MapWorldsEnum.CustomLocal; world++)
            {
                var type = (MapWorldsEnum)world;
                var category = categories.Find(c => string.Equals(c.CategoryName, type.ToString(), StringComparison.OrdinalIgnoreCase));
                if (category == null) continue;
                int[] official = levels.GetLevelsWithWorld(type);
                if (official.Length == 0) continue;
                if (apply)
                {
                    category.IsActive = p.On(256 + world);
                    Sync(category.CategoryToggle, category.IsActive, handler);
                    // Do not reserialize the live workshop/local toggles, which can be temporarily
                    // disabled by the game when joining a network match.
                    var slot = Array.Find(saved.SaveableCategories, c => c != null &&
                        string.Equals(c.CategoryName, category.CategoryName, StringComparison.OrdinalIgnoreCase));
                    if (slot != null)
                    {
                        slot.CategoryActive = category.IsActive;
                        for (int j = 0; j < slot.Indexes.Length && j < slot.Actives.Length; j++)
                        {
                            int index;
                            if (int.TryParse(slot.Indexes[j], out index) && index >= 0 && index < 256 &&
                                Array.IndexOf(official, index) >= 0) slot.Actives[j] = p.On(index);
                        }
                    }
                }
                else p.Set(256 + world, category.IsActive);
                foreach (var map in category.CategoryMaps)
                {
                    int id;
                    if (map.MapTypeEnum != MapType.Landfall || !int.TryParse(map.MapIndex, out id) ||
                        id < 0 || id >= 256 || Array.IndexOf(official, id) < 0) continue;
                    total++;
                    if (apply)
                    {
                        map.IsLocallyActive = p.On(id);
                        Sync(map.MapToggle, map.IsLocallyActive);
                    }
                    else p.Set(id, map.IsLocallyActive);
                    if (category.IsActive && map.IsLocallyActive) enabled++;
                }
            }
            if (total == 0) throw new InvalidOperationException("官方地图尚未加载。");
            if (!apply) p.RandomOrder = Field<bool>(handler, "m_RandomOrderMaps");
            else
            {
                typeof(MapSelectionHandler).GetField("m_RandomOrderMaps", Private).SetValue(handler, p.RandomOrder);
                Sync(Field<Toggle>(handler, "m_RandomOrderMapsToggle"), p.RandomOrder);
                // GetRandomLevel reads the live categories, retaining its place in ordered rotation.
                saved.RandomOrderedMaps = p.RandomOrder;
                PlayerPrefs.SetString("SavedMaps", JsonUtility.ToJson(saved));
            }
            return enabled;
        }

        // Active cells from level0's seven vanilla grids, mapped to the original prefab IDs.
        static readonly string[] Groups = { "Pistols", "Rifles", "explosives", "Snake", "Lava", "Melee", "Other" };
        static readonly int[][] PublicIds = {
            new[] { 0, 6, 61, 16, 31 }, new[] { 1, 60, 32, 5, 62, 10, 20 },
            new[] { 3, 12, 22 }, new[] { 24, 37, 25, 26, 33, 64 },
            new[] { 38, 39, 35, 36, 40 }, new[] { 2, 4, 63 }, new[] { 21, 28, 7, 41, 27, 19, 23 }
        };

        // Average repeat intervals from SpawnRandomWeapon. Keep the elapsed fraction
        // when changing speed, without scaling the map's fixed delay.
        static float Interval(int rate) { return rate == 1 ? 4f : rate == 3 ? 10f : 6.5f; }

        static void SetSpawnRate(int rate)
        {
            var manager = GameManager.Instance;
            int previous = OptionsHolder.weaponsSpawn;
            if (rate < 0 || rate > 3) throw new ArgumentException("无效的掉落频率。");
            foreach (var button in manager.transform.root.GetComponentsInChildren<OptionsButton>(true))
            {
                if (!button || !button.transform.parent || button.transform.parent.name != "weaponSpawns" ||
                    button.values == null || rate >= button.values.Length) continue;
                typeof(OptionsButton).GetField("currentIndex", Private).SetValue(button, rate);
                var label = Field<TextMeshProUGUI>(button, "text");
                if (label) label.text = button.values[rate];
            }
            PlayerPrefs.SetInt("weaponSpawns", rate);
            if (previous == rate) return;
            OptionsHolder.weaponsSpawn = rate;
            if (GameManager.inFight && rate != 2)
            {
                float extra = Field<float>(manager, "extraSpawnWeaponTime");
                float left = Field<float>(manager, "randomWeaponCounter");
                if (previous == 2)
                {
                    // A disabled timer can be negative or still have its initial 99 seconds.
                    left = extra + (rate == 1 ? UnityEngine.Random.Range(.5f, 1f) :
                        rate == 3 ? UnityEngine.Random.Range(4f, 8f) : UnityEngine.Random.Range(2f, 4f));
                }
                else if (left > extra && left > 0)
                    left = extra + (left - extra) * Interval(rate) / Interval(previous);
                typeof(GameManager).GetField("randomWeaponCounter", Private).SetValue(manager, left);
            }
            if (MatchmakingHandler.IsNetworkMatch)
                typeof(OptionsHolder).GetMethod("SendOptionsOverNetwork", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, null);
        }

        static int Drops(Preset p, bool apply)
        {
            var handler = Field<WeaponSelectionHandler>(GameManager.Instance, "m_WeaponSelectionHandler");
            if (!handler) throw new InvalidOperationException("掉落列表尚未就绪。");
            var cats = Field<List<WeaponSelectionHandler.WeaponCategoryUI>>(handler, "m_Categories");
            var items = Field<List<WeaponSelectionHandler.SingleWeaponUI>>(handler, "m_Weapons");
            var saved = Field<WeaponSelectionHandler.SavedWeapons>(handler, "m_Saved");
            int offset = Field<int>(handler, "m_NumberOfWeapons");
            if (saved == null || saved.Actives == null || items.Count == 0)
                throw new InvalidOperationException("掉落列表尚未就绪。");
            int enabled = 0, matched = 0;
            var tags = apply ? handler.GetComponentsInChildren<WeaponCategoryTAG>(true) : null;
            var refresh = new bool[256];
            var refill = new List<byte>();
            for (int group = 0; group < Groups.Length; group++)
            {
                string name = Groups[group];
                var cat = cats.Find(c => c != null && c.Category == name);
                if (cat == null) continue;
                Toggle[] grid = null;
                if (apply)
                {
                    cat.IsActive = p.On(256 + group);
                    if (offset + cat.Index < saved.Actives.Length) saved.Actives[offset + cat.Index] = cat.IsActive;
                    var tag = Array.Find(tags, t => t && t.name == name);
                    if (tag)
                    {
                        var toggle = tag.transform.Find("Toggle");
                        if (toggle && tag.transform.Find("Panel")) Sync(toggle.GetComponent<Toggle>(), cat.IsActive, handler);
                        var root = tag.transform.Find("Grid");
                        if (root) grid = root.GetComponentsInChildren<Toggle>(true);
                    }
                }
                else p.Set(256 + group, cat.IsActive);
                foreach (int id in PublicIds[group])
                {
                    var item = items.Find(w => w != null && w.Category == name && w.WeaponIndex == id);
                    if (item == null) continue;
                    matched++;
                    if (!apply) { p.Set(id, item.IsLocallyActive); continue; }
                    item.IsLocallyActive = p.On(id);
                    if (id < saved.Actives.Length) saved.Actives[id] = item.IsLocallyActive;
                    refresh[id] = true;
                    if (cat.IsActive && item.IsLocallyActive)
                    {
                        enabled++;
                        for (int i = 0; i < item.Rarity; i++) refill.Add(item.WeaponIndex);
                    }
                    if (grid == null) continue;
                    foreach (var toggle in grid)
                    {
                        if (!toggle) continue;
                        var label = toggle.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (!label || label.text != item.WeaponName) continue;
                        Sync(toggle, item.IsLocallyActive);
                        break;
                    }
                }
            }
            if (matched == 0) throw new InvalidOperationException("未找到原版掉落菜单。");
            if (!apply)
            {
                p.SpawnRate = OptionsHolder.weaponsSpawn;
                return matched;
            }
            // Same weights as GenerateWeaponRarityArray, without redrawing other mods' remaining entries.
            var pool = Field<List<byte>>(handler, "m_WeaponRaritiesArray");
            pool.RemoveAll(id => refresh[id]);
            pool.AddRange(refill);
            PlayerPrefs.SetString("SavedWeapons", JsonUtility.ToJson(saved));
            SetSpawnRate(p.SpawnRate);
            return enabled;
        }
    }
}
