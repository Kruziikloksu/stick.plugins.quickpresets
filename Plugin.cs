using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace QuickPresets
{
    [BepInPlugin(Id, "Quick Presets", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        const string Id = "local.stickfight.quickpresets";
        enum Mode { List, New, Rename, Import, Replace, Delete }
        ConfigEntry<KeyboardShortcut> shortcut;
        readonly Library[] libraries = new Library[2];
        Library Current { get { return libraries[tab]; } }
        static bool open;
        int tab;
        Mode mode;
        GameObject blocker;
        Preset selected;
        Preset tracked, active;
        float nextCheck;
        string ActiveKey { get { return Id + (tab == 0 ? ".maps" : ".drops"); } }
        string draft = "", status = "";
        Vector2 scroll;
        GUIStyle title, text, button, field, small, badge;
        Font font;
        bool focus;
        Harmony harmony;

        void Awake()
        {
            shortcut = Config.Bind("General", "Toggle", new KeyboardShortcut(KeyCode.P, KeyCode.LeftControl),
                "打开或关闭地图与掉落预设面板");
            string root = Path.Combine(Paths.ConfigPath, "QuickPresets");
            libraries[0] = new Library(root, true);
            libraries[1] = new Library(root, false);
            harmony = new Harmony(Id);
            harmony.Patch(AccessTools.Method(typeof(Controller), "Update"),
                prefix: new HarmonyMethod(typeof(Plugin), "BeforeControls"),
                finalizer: new HarmonyMethod(typeof(Plugin), "AfterControls"));
            harmony.Patch(AccessTools.Method(typeof(ChatManager), "StartTyping"),
                prefix: new HarmonyMethod(typeof(Plugin), "AllowChat"));
        }

        // Use the game's own chat input guard for the duration of local controls only.
        static void BeforeControls(Controller __instance, out bool __state)
        {
            __state = open && __instance.HasControl && !ChatManager.isTyping;
            if (__state) ChatManager.isTyping = true;
        }
        static void AfterControls(bool __state) { if (__state) ChatManager.isTyping = false; }
        static bool AllowChat() { return !open; }

        void Update()
        {
            bool editor = LevelEditor.LevelCreator.Instance && LevelEditor.LevelCreator.Instance.isActiveAndEnabled;
            if (open)
            {
                if (editor || !GameManager.Instance || shortcut.Value.IsDown() || Input.GetKeyDown(KeyCode.Escape)) Close();
                else if (mode == Mode.List && tracked != null && Time.unscaledTime >= nextCheck) CheckActive();
                return;
            }
            if (!shortcut.Value.IsDown() || ChatManager.isTyping || editor || !GameManager.Instance) return;
            blocker = new GameObject("QuickPresets input", typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var image = new GameObject("Backdrop", typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas.transform, false);
            image.rectTransform.anchorMin = image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMax = Vector2.zero;
            image.color = new Color(0, 0, 0, .22f);
            open = true;
            Run(() => Switch(tab));
        }

        void Switch(int page)
        {
            tab = page;
            mode = Mode.List;
            selected = null;
            active = tracked = null;
            scroll = Vector2.zero;
            int bad = Current.Load(s => Logger.LogWarning(s));
            status = bad == 0 ? "" : "已跳过 " + bad + " 个损坏的预设文件。";
            string file = PlayerPrefs.GetString(ActiveKey, "");
            tracked = Current.Items.Find(p => Path.GetFileName(p.FilePath) == file);
            CheckActive();
        }

        // The file ID survives renaming and disambiguates identical presets. Only
        // the original menu state determines whether the badge is still visible.
        void Track(Preset row)
        {
            tracked = row;
            if (row == null) PlayerPrefs.DeleteKey(ActiveKey);
            else PlayerPrefs.SetString(ActiveKey, Path.GetFileName(row.FilePath));
            PlayerPrefs.Save();
            CheckActive();
        }

        void CheckActive()
        {
            nextCheck = Time.unscaledTime + .4f;
            active = null;
            if (tracked == null) return;
            try
            {
                if (tracked.Matches(GameSettings.Capture(tracked.Maps, tracked.Name))) active = tracked;
            }
            catch (Exception ex)
            {
                // The menu can be temporarily unavailable during scene changes.
                nextCheck += 2f;
                Logger.LogDebug(ex.Message);
            }
        }

        void Close()
        {
            open = false;
            if (blocker) Destroy(blocker);
            blocker = null;
        }
        void OnDisable() { Close(); }
        void OnDestroy() { if (harmony != null) harmony.UnpatchSelf(); if (font) Destroy(font); }

        void Run(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                status = ex is ArgumentException || ex is InvalidOperationException ? ex.Message :
                    ex is FormatException || ex is EndOfStreamException ? "分享码无效，请复制完整的预设码。" :
                    "操作失败，详情请查看 BepInEx 日志。";
                Logger.LogWarning(ex);
            }
        }

        void Begin(Mode next, Preset item = null)
        {
            mode = next;
            selected = item;
            draft = item == null ? "" : item.Name;
            status = "";
            focus = true;
            GUI.FocusControl(null);
        }

        void Confirm()
        {
            if (mode == Mode.Delete)
            {
                Current.Delete(selected);
                if (tracked == selected) Track(null);
                status = "已删除「" + selected.Name + "」。";
            }
            else
            {
                Preset value;
                if (mode == Mode.Rename || mode == Mode.Import)
                {
                    value = new Preset(tab == 0, draft) { RandomOrder = selected.RandomOrder, SpawnRate = selected.SpawnRate };
                    Array.Copy(selected.Bits, value.Bits, value.Bits.Length);
                }
                else value = GameSettings.Capture(tab == 0, draft);
                Current.Save(value, mode == Mode.Replace || mode == Mode.Rename ? selected : null);
                if (mode == Mode.New || mode == Mode.Replace) Track(value);
                else if (mode == Mode.Rename && tracked == selected)
                {
                    tracked = value;
                    CheckActive();
                }
                status = mode == Mode.Import ? "已导入「" + value.Name + "」，点击应用即可切换。" :
                    "已保存「" + value.Name + "」。";
                scroll.y = Mathf.Max(0, Current.Items.IndexOf(value) * 44 - 88);
            }
            mode = Mode.List;
            selected = null;
            GUI.FocusControl(null);
        }

        void Styles()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 16);
            text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, richText = false,
                alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, wordWrap = false };
            title = new GUIStyle(text) { fontSize = 22, fontStyle = FontStyle.Bold };
            small = new GUIStyle(text) { fontSize = 14, wordWrap = true };
            small.normal.textColor = new Color(.76f, .83f, .89f);
            badge = new GUIStyle(text) { fontSize = 15, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            badge.normal.textColor = new Color(.49f, 1f, .87f);
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, richText = false };
            field = new GUIStyle(GUI.skin.textField) { font = font, fontSize = 17, richText = false,
                alignment = TextAnchor.MiddleLeft };
        }

        bool Btn(float x, float y, float w, string label)
        {
            return GUI.Button(new Rect(x, y, w, 32), label, button);
        }
        static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void OnGUI()
        {
            if (!open) return;
            if (text == null || !font) Styles();
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -10000;
            float scale = Mathf.Min(1.4f, Screen.width / 770f, Screen.height / 505f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 730 * scale) / 2,
                (Screen.height - 470 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            GUI.BeginGroup(new Rect(0, 0, 730, 470));
            try
            {
                Fill(new Rect(0, 0, 730, 470), new Color(.045f, .081f, .115f, .99f));
                GUI.Label(new Rect(22, 12, 270, 38), "快速预设", title);
                if (Btn(630, 15, 78, "关闭")) { Close(); return; }
                if (mode == Mode.List) ListPanel();
                else EditPanel();
                GUI.Label(new Rect(22, 417, 683, 46), status, small);
            }
            finally
            {
                GUI.EndGroup();
                GUI.matrix = matrix;
                GUI.depth = depth;
            }
        }

        void ListPanel()
        {
            for (int i = 0; i < 2; i++)
            {
                if (Btn(22 + i * 122, 64, 116, i == 0 ? "官方地图" : "武器掉落") && tab != i)
                    Run(() => Switch(i));
                if (tab == i) Fill(new Rect(23 + i * 122, 96, 114, 3), new Color(.25f, .8f, .76f));
            }
            if (Btn(431, 64, 135, "保存当前设置")) Begin(Mode.New);
            if (Btn(574, 64, 134, "剪贴板导入")) Run(() => Begin(Mode.Import, Preset.Decode(GUIUtility.systemCopyBuffer, tab == 0)));
            GUI.Label(new Rect(22, 105, 685, 36), tab == 0 ?
                "仅切换官方分类、单图和随机顺序。工坊与本地地图保留原设置。" :
                "切换原版菜单公开的分类、单项和掉落频率。额外项目的开关保持不变。", small);
            var list = Current.Items;
            if (list.Count == 0)
            {
                GUI.Label(new Rect(90, 233, 570, 50), "本页还没有预设。调整原版设置后，点击「保存当前设置」。", text);
                return;
            }
            scroll = GUI.BeginScrollView(new Rect(22, 146, 686, 265), scroll, new Rect(0, 0, 660, list.Count * 44));
            try
            {
                int first = Mathf.Max(0, (int)(scroll.y / 44));
                for (int i = first; i < list.Count && i < first + 8; i++)
                {
                    var row = list[i];
                    int y = i * 44;
                    bool usingRow = row == active;
                    Fill(new Rect(0, y, 660, 40), usingRow ? new Color(.07f, .26f, .26f) : new Color(.10f, .16f, .2f));
                    if (usingRow) Fill(new Rect(0, y, 3, 40), badge.normal.textColor);
                    GUI.Label(new Rect(9, y, 203, 40), row.Name, text);
                    GUI.Label(new Rect(216, y, 76, 40), row.Maps ? row.Summary : "频率 " + row.Summary, small);
                    if (usingRow) GUI.Label(new Rect(293, y + 4, 65, 32), "使用中", badge);
                    else if (Btn(293, y + 4, 65, "应用")) Run(() => {
                        status = GameSettings.Apply(row);
                        Track(row);
                    });
                    if (Btn(363, y + 4, 80, "复制码")) Run(() => {
                        GUIUtility.systemCopyBuffer = row.Encode();
                        status = "已复制「" + row.Name + "」的" + (tab == 0 ? "地图" : "掉落") + "预设码。";
                    });
                    if (Btn(448, y + 4, 73, "重命名")) Begin(Mode.Rename, row);
                    if (Btn(526, y + 4, 62, "覆盖")) Begin(Mode.Replace, row);
                    if (Btn(593, y + 4, 62, "删除")) Begin(Mode.Delete, row);
                }
            }
            finally { GUI.EndScrollView(); }
        }

        void EditPanel()
        {
            string prompt = mode == Mode.New ? "保存当前设置" : mode == Mode.Import ? "导入预设，可修改名称" :
                mode == Mode.Rename ? "重命名" : mode == Mode.Delete ? "确认删除以下预设？" : "用当前设置覆盖以下预设？";
            GUI.Label(new Rect(60, 120, 620, 42), (tab == 0 ? "官方地图  /  " : "武器掉落  /  ") + prompt, title);
            if (mode == Mode.Delete || mode == Mode.Replace)
                GUI.Label(new Rect(60, 184, 610, 44), draft, text);
            else
            {
                GUI.SetNextControlName("PresetName");
                draft = GUI.TextField(new Rect(60, 184, 610, 42), draft, 32, field);
                if (focus) { GUI.FocusControl("PresetName"); focus = false; }
                GUI.Label(new Rect(60, 230, 610, 34), (selected == null ? "" :
                    (selected.Maps ? "选图 " : "掉落频率 ") + selected.Summary + "    ") +
                    "名称最多 32 个字符。同一页内不能重名。", small);
            }
            if (Btn(451, 291, 103, "取消")) Begin(Mode.List);
            else if (Btn(565, 291, 105, mode == Mode.Delete ? "确认删除" : mode == Mode.Replace ? "确认覆盖" : "保存"))
                Run(Confirm);
        }
    }
}
