using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace HowToFishSettingsMod
{
    public sealed partial class Plugin
    {
        private Rect trainerWindow = new Rect(30f, 30f, 820f, 860f);
        private Vector2 trainerScroll;
        private string actionStatus = "就绪。所有设置会保存到本 Mod 的 cfg。";
        private string moneyText = "1000";
        private string teleportX = "0";
        private string teleportY = "0";
        private string teleportZ = "0";
        private readonly List<SpawnEntry> spawnableEntries = new List<SpawnEntry>();
        private readonly List<BaitEntry> baitEntries = new List<BaitEntry>();
        private readonly Dictionary<ConfigEntry<float>, string> numericInputs = new Dictionary<ConfigEntry<float>, string>();
        private int spawnPage;
        private int baitPage;

        private Font panelFont;
        private GUIStyle trainerWindowStyle;
        private GUIStyle labelStyle;
        private GUIStyle centeredLabelStyle;
        private GUIStyle sectionStyle;
        private GUIStyle buttonStyle;
        private GUIStyle compactButtonStyle;
        private GUIStyle enabledButtonStyle;
        private GUIStyle disabledButtonStyle;
        private GUIStyle dangerButtonStyle;
        private GUIStyle textFieldStyle;
        private GUIStyle statusStyle;
        private GUIStyle scrollbarStyle;
        private GUIStyle scrollbarThumbStyle;
        private GUIStyle scrollbarButtonStyle;

        private void OnGUI()
        {
            EnsurePanelStyles();
            DrawCrosshair();
            if (!panelVisible) return;

            trainerWindow.width = Mathf.Min(820f, Screen.width - 30f);
            trainerWindow.height = Mathf.Min(860f, Screen.height - 30f);
            trainerWindow.x = Mathf.Clamp(trainerWindow.x, 0f, Mathf.Max(0f, Screen.width - 80f));
            trainerWindow.y = Mathf.Clamp(trainerWindow.y, 0f, Mathf.Max(0f, Screen.height - 40f));
            trainerWindow = GUI.Window(948201, trainerWindow, DrawTrainerWindow,
                "How to Fish 设置面板 2.2.3  ·  F10 关闭", trainerWindowStyle);
        }

        private void EnsurePanelStyles()
        {
            if (trainerWindowStyle != null) return;

            panelFont = Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 20);

            Texture2D panelBackground = CreateRoundedTexture(64, 15, new Color32(24, 26, 31, 255));
            Texture2D purple = CreateRoundedTexture(48, 13, new Color32(128, 67, 226, 255));
            Texture2D purpleHover = CreateRoundedTexture(48, 13, new Color32(154, 91, 246, 255));
            Texture2D purpleActive = CreateRoundedTexture(48, 13, new Color32(102, 48, 194, 255));
            Texture2D darkButton = CreateRoundedTexture(48, 13, new Color32(52, 56, 64, 255));
            Texture2D darkHover = CreateRoundedTexture(48, 13, new Color32(68, 73, 84, 255));
            Texture2D enabled = CreateRoundedTexture(48, 13, new Color32(92, 180, 120, 255));
            Texture2D enabledHover = CreateRoundedTexture(48, 13, new Color32(108, 205, 139, 255));
            Texture2D danger = CreateRoundedTexture(48, 13, new Color32(184, 66, 76, 255));
            Texture2D dangerHover = CreateRoundedTexture(48, 13, new Color32(215, 80, 91, 255));
            Texture2D textBackground = CreateRoundedTexture(48, 12, new Color32(39, 42, 49, 255));

            trainerWindowStyle = new GUIStyle();
            SetAllBackgrounds(trainerWindowStyle, panelBackground, Color.white);
            trainerWindowStyle.border = new RectOffset(16, 16, 16, 16);
            trainerWindowStyle.padding = new RectOffset(24, 24, 45, 22);
            trainerWindowStyle.font = panelFont;
            trainerWindowStyle.fontSize = 20;
            trainerWindowStyle.fontStyle = FontStyle.Bold;
            trainerWindowStyle.alignment = TextAnchor.UpperCenter;

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.font = panelFont;
            labelStyle.fontSize = 17;
            labelStyle.normal.textColor = new Color32(236, 238, 244, 255);
            labelStyle.wordWrap = true;
            labelStyle.padding = new RectOffset(5, 5, 6, 6);

            centeredLabelStyle = new GUIStyle(labelStyle);
            centeredLabelStyle.alignment = TextAnchor.MiddleCenter;

            sectionStyle = new GUIStyle(labelStyle);
            sectionStyle.fontSize = 20;
            sectionStyle.fontStyle = FontStyle.Bold;
            sectionStyle.normal.textColor = new Color32(191, 150, 255, 255);
            sectionStyle.margin = new RectOffset(0, 0, 18, 8);

            buttonStyle = MakeButtonStyle(purple, purpleHover, purpleActive, 17, 42);
            compactButtonStyle = MakeButtonStyle(darkButton, darkHover, purpleActive, 18, 36);
            enabledButtonStyle = MakeButtonStyle(enabled, enabledHover, purpleActive, 16, 36);
            disabledButtonStyle = MakeButtonStyle(darkButton, darkHover, purpleActive, 16, 36);
            dangerButtonStyle = MakeButtonStyle(danger, dangerHover, purpleActive, 16, 42);

            textFieldStyle = new GUIStyle(GUI.skin.textField);
            textFieldStyle.normal.background = textBackground;
            textFieldStyle.focused.background = textBackground;
            textFieldStyle.hover.background = textBackground;
            textFieldStyle.border = new RectOffset(13, 13, 13, 13);
            textFieldStyle.padding = new RectOffset(12, 12, 7, 7);
            textFieldStyle.font = panelFont;
            textFieldStyle.fontSize = 17;
            textFieldStyle.normal.textColor = Color.white;
            textFieldStyle.focused.textColor = Color.white;
            textFieldStyle.fixedHeight = 38f;

            statusStyle = new GUIStyle(labelStyle);
            statusStyle.fontSize = 16;
            statusStyle.normal.textColor = new Color32(132, 211, 255, 255);

            scrollbarStyle = new GUIStyle();
            SetAllBackgrounds(scrollbarStyle, darkButton, Color.white);
            scrollbarStyle.fixedWidth = 16f;
            scrollbarStyle.border = new RectOffset(13, 13, 13, 13);
            scrollbarStyle.margin = new RectOffset(5, 0, 4, 4);

            scrollbarThumbStyle = new GUIStyle();
            SetAllBackgrounds(scrollbarThumbStyle, purple, Color.white);
            scrollbarThumbStyle.fixedWidth = 16f;
            scrollbarThumbStyle.border = new RectOffset(13, 13, 13, 13);

            scrollbarButtonStyle = new GUIStyle();
            scrollbarButtonStyle.fixedWidth = 0f;
            scrollbarButtonStyle.fixedHeight = 0f;
        }

        private static void SetAllBackgrounds(GUIStyle style, Texture2D background, Color textColor)
        {
            GUIStyleState[] states = new GUIStyleState[]
            {
                style.normal, style.hover, style.active, style.focused,
                style.onNormal, style.onHover, style.onActive, style.onFocused
            };
            for (int index = 0; index < states.Length; index++)
            {
                states[index].background = background;
                states[index].textColor = textColor;
            }
        }

        private GUIStyle MakeButtonStyle(Texture2D normal, Texture2D hover, Texture2D active, int fontSize, float height)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.focused.background = hover;
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            style.focused.textColor = Color.white;
            style.onNormal.background = normal;
            style.onHover.background = hover;
            style.onActive.background = active;
            style.onFocused.background = hover;
            style.onNormal.textColor = Color.white;
            style.onHover.textColor = Color.white;
            style.onActive.textColor = Color.white;
            style.onFocused.textColor = Color.white;
            style.border = new RectOffset(13, 13, 13, 13);
            style.padding = new RectOffset(14, 14, 7, 7);
            style.margin = new RectOffset(4, 4, 4, 4);
            style.font = panelFont;
            style.fontSize = fontSize;
            style.fontStyle = FontStyle.Bold;
            style.alignment = TextAnchor.MiddleCenter;
            style.fixedHeight = height;
            return style;
        }

        private static Texture2D CreateRoundedTexture(int size, int radius, Color32 color)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "HowToFishModRoundedUI";
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32 transparent = new Color32(color.r, color.g, color.b, 0);
            Color32[] pixels = new Color32[size * size];
            float innerMin = radius - 0.5f;
            float innerMax = size - radius - 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nearestX = Mathf.Clamp(x, innerMin, innerMax);
                    float nearestY = Mathf.Clamp(y, innerMin, innerMax);
                    float dx = x - nearestX;
                    float dy = y - nearestY;
                    pixels[y * size + x] = dx * dx + dy * dy <= radius * radius ? color : transparent;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DrawCrosshair()
        {
            if (!ShowCrosshair.Value) return;
            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 10f, Screen.height * 0.5f - 1.5f, 20f, 3f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 1.5f, Screen.height * 0.5f - 10f, 3f, 20f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawTrainerWindow(int windowId)
        {
            GUIStyle oldVerticalScrollbar = GUI.skin.verticalScrollbar;
            GUIStyle oldVerticalThumb = GUI.skin.verticalScrollbarThumb;
            GUIStyle oldUpButton = GUI.skin.verticalScrollbarUpButton;
            GUIStyle oldDownButton = GUI.skin.verticalScrollbarDownButton;
            GUI.skin.verticalScrollbar = scrollbarStyle;
            GUI.skin.verticalScrollbarThumb = scrollbarThumbStyle;
            GUI.skin.verticalScrollbarUpButton = scrollbarButtonStyle;
            GUI.skin.verticalScrollbarDownButton = scrollbarButtonStyle;

            trainerScroll = GUILayout.BeginScrollView(trainerScroll, false, false,
                GUIStyle.none, scrollbarStyle, GUIStyle.none);

            DrawTitle("武器");
            DrawMultiplier("伤害倍率", WeaponDamageMultiplier, 0.25f);
            DrawToggle("显示准心", ShowCrosshair);
            DrawToggle("无需换弹 / 无限弹药", InfiniteAmmo);
            DrawToggle("无后坐力", NoRecoil);
            DrawToggle("无武器散布", NoSpread);
            DrawToggle("全自动武器", FullAuto);
            DrawMultiplier("射击速度倍率", FireRateMultiplier, 0.25f);

            DrawTitle("生命值 / 饱腹度");
            DrawToggle("无限生命", InfiniteHealth);
            DrawToggle("保持满饱腹度", KeepFullness);
            DrawMultiplier("防御倍率", DefenseMultiplier, 0.25f);

            DrawTitle("移动与时间");
            DrawMultiplier("步行速度倍率", WalkSpeedMultiplier, 0.25f);
            DrawMultiplier("奔跑速度倍率", SprintSpeedMultiplier, 0.25f);
            DrawMultiplier("跳跃倍率", JumpForceMultiplier, 0.25f);
            DrawMultiplier("游戏速度", GameSpeedMultiplier, 0.25f);
            DrawToggle("飞行模式（WASD / 空格 / 左 Ctrl）", FlyMode);
            DrawMultiplier("飞行速度", FlySpeed, 1f);

            DrawTitle("钓鱼与世界");
            DrawToggle("钓上来的鱼必是极品（Drip）", AlwaysDripFish);
            DrawToggle("抛竿后立即有鱼（入水即上钩）", InstantCatch);
            DrawToggle("鱼不会攻击", NoFishAttack);
            DrawToggle("鱼不会逃脱", FishNeverEscapes);
            DrawToggle("钓鱼不消耗鱼饵", NoBaitConsumption);
            DrawMultiplier("鱼重量倍率", FishWeightMultiplier, 0.25f);
            DrawMultiplier("收线速度倍率", ReelSpeedMultiplier, 0.25f);
            DrawMultiplier("鱼线长度倍率", MaxLineLengthMultiplier, 0.25f);
            DrawMultiplier("抛竿力度倍率", CastForceMultiplier, 0.25f);
            DrawMultiplier("船只速度倍率", BoatSpeedMultiplier, 0.25f);
            DrawMultiplier("怪物头部倍率", MonsterHeadScale, 0.1f);
            DrawToggle("赌场轮盘必胜", AlwaysWinRoulette);
            DrawToggle("摇奖必定极品皮肤", AlwaysBestSlotPrize);
            DrawToggle("Boss 上岸时间不限", UnlimitedBossTime);

            DrawTitle("一次性操作");
            GUILayout.BeginHorizontal();
            GUILayout.Label("增加金钱", labelStyle, GUILayout.Width(180f), GUILayout.Height(40f));
            moneyText = GUILayout.TextField(moneyText, textFieldStyle, GUILayout.Width(150f));
            GUILayout.Label("范围 0–100000000", centeredLabelStyle, GUILayout.Width(180f), GUILayout.Height(40f));
            if (GUILayout.Button("执行", buttonStyle, GUILayout.Width(110f))) RunAction(AddMoney);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("解锁武器全部皮肤", buttonStyle)) RunAction(UnlockWeaponSkins);
            if (GUILayout.Button("解锁全部快捷栏位", buttonStyle)) RunAction(UnlockQuickSlots);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("解锁船只装备", buttonStyle)) RunAction(UnlockBoatEquipment);
            if (GUILayout.Button("解锁船只外观", buttonStyle)) RunAction(UnlockBoatSkins);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("解锁全部 Steam 成就（永久，无法由本 Mod 撤销）", dangerButtonStyle)) RunAction(UnlockAchievements);

            DrawTitle("获取钥匙 / 武器 / 鱼 / 物品");
            DrawSpawnPanel();

            DrawTitle("获取鱼饵");
            DrawBaitPanel();

            DrawTitle("传送");
            GUILayout.BeginHorizontal();
            GUILayout.Label("X", centeredLabelStyle, GUILayout.Width(25f), GUILayout.Height(38f));
            teleportX = GUILayout.TextField(teleportX, textFieldStyle, GUILayout.Width(105f));
            GUILayout.Label("Y", centeredLabelStyle, GUILayout.Width(25f), GUILayout.Height(38f));
            teleportY = GUILayout.TextField(teleportY, textFieldStyle, GUILayout.Width(105f));
            GUILayout.Label("Z", centeredLabelStyle, GUILayout.Width(25f), GUILayout.Height(38f));
            teleportZ = GUILayout.TextField(teleportZ, textFieldStyle, GUILayout.Width(105f));
            if (GUILayout.Button("读取当前位置", buttonStyle, GUILayout.Width(145f))) ReadCurrentPosition();
            if (GUILayout.Button("传送", buttonStyle, GUILayout.Width(90f))) RunAction(TeleportToCoordinates);
            GUILayout.EndHorizontal();

            GUILayout.Space(12f);
            GUILayout.Label("状态：" + actionStatus, statusStyle, GUILayout.MinHeight(38f));
            if (GUILayout.Button("保存配置", buttonStyle))
            {
                Config.Save();
                actionStatus = "配置已保存。";
            }
            GUILayout.Space(12f);
            GUILayout.EndScrollView();
            GUI.skin.verticalScrollbar = oldVerticalScrollbar;
            GUI.skin.verticalScrollbarThumb = oldVerticalThumb;
            GUI.skin.verticalScrollbarUpButton = oldUpButton;
            GUI.skin.verticalScrollbarDownButton = oldDownButton;
            GUI.DragWindow(new Rect(0f, 0f, trainerWindow.width, 38f));
        }

        private void DrawTitle(string title)
        {
            GUILayout.Label(title, sectionStyle);
        }

        private void DrawToggle(string label, ConfigEntry<bool> entry)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(44f));
            GUILayout.Label(label, labelStyle, GUILayout.ExpandWidth(true), GUILayout.Height(40f));
            GUIStyle stateStyle = entry.Value ? enabledButtonStyle : disabledButtonStyle;
            if (GUILayout.Button(entry.Value ? "已开启" : "已关闭", stateStyle, GUILayout.Width(108f)))
                entry.Value = !entry.Value;
            GUILayout.EndHorizontal();
        }

        private void DrawMultiplier(string label, ConfigEntry<float> entry, float step)
        {
            string input;
            if (!numericInputs.TryGetValue(entry, out input))
            {
                input = entry.Value.ToString("0.##", CultureInfo.InvariantCulture);
                numericInputs[entry] = input;
            }

            AcceptableValueRange<float> range = entry.Description.AcceptableValues as AcceptableValueRange<float>;
            float minimum = range == null ? 0f : Mathf.Max(0f, range.MinValue);
            float maximum = range == null ? 100f : Mathf.Max(minimum, range.MaxValue);

            GUILayout.BeginHorizontal(GUILayout.Height(46f));
            GUILayout.Label(label, labelStyle, GUILayout.ExpandWidth(true), GUILayout.Height(40f));
            input = GUILayout.TextField(input, textFieldStyle, GUILayout.Width(105f));
            numericInputs[entry] = input;
            GUILayout.Label("范围 " + FormatNumber(minimum) + "–" + FormatNumber(maximum), centeredLabelStyle,
                GUILayout.Width(170f), GUILayout.Height(40f));
            if (GUILayout.Button("应用", compactButtonStyle, GUILayout.Width(72f))) ApplyNumericInput(entry, minimum, maximum);
            if (GUILayout.Button("重置", compactButtonStyle, GUILayout.Width(72f)))
            {
                entry.Value = Mathf.Clamp((float)entry.DefaultValue, minimum, maximum);
                numericInputs[entry] = FormatNumber(entry.Value);
            }
            GUILayout.EndHorizontal();
        }

        private void ApplyNumericInput(ConfigEntry<float> entry, float minimum, float maximum)
        {
            string input = numericInputs[entry];
            float value;
            if (!TryParseFloat(input, out value) || float.IsNaN(value) || float.IsInfinity(value))
            {
                actionStatus = "请输入有效数字。";
                return;
            }
            if (value < 0f)
            {
                actionStatus = "不允许输入负数。";
                return;
            }
            if (value < minimum || value > maximum)
            {
                actionStatus = "数值超出范围：" + FormatNumber(minimum) + "–" + FormatNumber(maximum);
                return;
            }
            entry.Value = value;
            numericInputs[entry] = FormatNumber(value);
            actionStatus = "数值已应用：" + FormatNumber(value);
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void RunAction(Action action)
        {
            try { action(); }
            catch (Exception exception)
            {
                actionStatus = "失败：" + exception.GetType().Name + " - " + exception.Message;
                Logger.LogError(exception);
            }
        }

        private void AddMoney()
        {
            Player player = RequirePlayer();
            int amount;
            if (!int.TryParse(moneyText, out amount)) throw new InvalidOperationException("金钱数量不是整数。");
            if (amount < 0 || amount > 100000000) throw new InvalidOperationException("金钱数量必须在 0–100000000 之间。");
            AddMoneyAmount.Value = amount;
            MoneyManager.AddMoney(amount, player);
            actionStatus = "已增加金钱：" + amount;
        }

        private void UnlockWeaponSkins()
        {
            int unlocked = 0;
            foreach (Item item in GameInfo.ItemWithSkinsforCommands)
            {
                if (item == null || item.Weapon == null || item.SkinPreset == null) continue;
                int count = item.SkinPreset.Skins.Count;
                for (int index = 0; index < count; index++)
                {
                    SaveManager.UnlockSkin(item.ID, (byte)index);
                    unlocked++;
                }
            }
            SaveManager.SaveLocal();
            actionStatus = "武器皮肤已解锁：" + unlocked;
        }

        private void UnlockQuickSlots()
        {
            Player player = RequirePlayer();
            int[] costs = (int[])AccessTools.Field(typeof(PlayerInventory), "_extraSlotCosts").GetValue(player.Inventory);
            player.Inventory.UnlockExtraPocket((byte)costs.Length);
            actionStatus = "快捷栏已解锁到最大数量。";
        }

        private void UnlockBoatEquipment()
        {
            Boat boat = BoatManager.Boat;
            if (boat == null) throw new InvalidOperationException("当前世界还没有加载船只。");
            boat.UnlockBoat();
            boat.UnlockBoatRadar();
            List<BoatMotor> motors = (List<BoatMotor>)AccessTools.Field(typeof(Boat), "_motors").GetValue(boat);
            if (motors != null && motors.Count > 0) boat.SetMotor((byte)(motors.Count - 1));
            actionStatus = "船只、雷达和最高级马达已解锁。";
        }

        private void UnlockBoatSkins()
        {
            Boat boat = BoatManager.Boat;
            if (boat == null || boat.SkinPreset == null) throw new InvalidOperationException("当前世界还没有加载船只外观。");
            int count = boat.SkinPreset.Skins.Count;
            for (int index = 0; index < count; index++) SaveManager.UnlockSkin(byte.MaxValue, (byte)index);
            SaveManager.SaveLocal();
            actionStatus = "船只外观已解锁：" + count;
        }

        private void UnlockAchievements()
        {
            AchievementManager.ToggleAllAchievements(true);
            actionStatus = "已向 Steam 请求解锁全部成就。此操作是永久的。";
        }

        private void DrawSpawnPanel()
        {
            if (spawnableEntries.Count == 0 && GUILayout.Button("读取中文物品列表", buttonStyle)) RefreshSpawnables();
            if (spawnableEntries.Count == 0) return;

            int pageCount = Mathf.Max(1, Mathf.CeilToInt(spawnableEntries.Count / 8f));
            spawnPage = Mathf.Clamp(spawnPage, 0, pageCount - 1);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("上一页", compactButtonStyle, GUILayout.Width(100f))) spawnPage--;
            GUILayout.Label("第 " + (spawnPage + 1) + " / " + pageCount + " 页，共 " + spawnableEntries.Count + " 项",
                centeredLabelStyle, GUILayout.ExpandWidth(true), GUILayout.Height(38f));
            if (GUILayout.Button("下一页", compactButtonStyle, GUILayout.Width(100f))) spawnPage++;
            if (GUILayout.Button("刷新", compactButtonStyle, GUILayout.Width(80f))) RefreshSpawnables();
            GUILayout.EndHorizontal();

            int start = spawnPage * 8;
            int end = Mathf.Min(start + 8, spawnableEntries.Count);
            for (int index = start; index < end; index++)
            {
                SpawnEntry entry = spawnableEntries[index];
                if (GUILayout.Button("获取：" + entry.DisplayName, buttonStyle))
                {
                    string capturedKey = entry.InternalKey;
                    string capturedName = entry.DisplayName;
                    RunAction(delegate { SpawnByName(capturedKey, capturedName); });
                }
            }
        }

        private void RefreshSpawnables()
        {
            spawnableEntries.Clear();
            FieldInfo field = AccessTools.Field(typeof(GameInfo), "_nameToSpawnable");
            Dictionary<string, Item> map = (Dictionary<string, Item>)field.GetValue(null);
            if (map == null) throw new InvalidOperationException("请先进入游戏世界，再读取物品列表。");

            foreach (KeyValuePair<string, Item> pair in map)
            {
                if (pair.Value == null) continue;
                string displayName;
                try { displayName = pair.Value.GetName(); }
                catch { displayName = pair.Key; }
                if (string.IsNullOrWhiteSpace(displayName)) displayName = pair.Key;
                spawnableEntries.Add(new SpawnEntry(pair.Key, displayName));
            }
            spawnableEntries.Sort(delegate(SpawnEntry left, SpawnEntry right)
            {
                return string.Compare(left.DisplayName, right.DisplayName, StringComparison.CurrentCultureIgnoreCase);
            });
            spawnPage = 0;
            actionStatus = "已读取中文物品列表：" + spawnableEntries.Count;
        }

        private void SpawnByName(string spawnName, string displayName)
        {
            RequirePlayer();
            MethodInfo method = AccessTools.Method(typeof(DazedCommands), "UseSpawnCommand");
            method.Invoke(null, new object[] { spawnName, false });
            actionStatus = "已获取：" + displayName;
        }

        private void DrawBaitPanel()
        {
            try
            {
                if (baitEntries.Count == 0) RefreshBaitEntries();
                if (baitEntries.Count == 0)
                {
                    GUILayout.Label("尚未找到鱼饵资源。请进入游戏世界后点击“重新扫描”。", labelStyle);
                    if (GUILayout.Button("重新扫描鱼饵", buttonStyle)) RefreshBaitEntries();
                    return;
                }

                int addableCount = 0;
                for (int index = 0; index < baitEntries.Count; index++)
                    if (baitEntries[index].CanAdd) addableCount++;

                int pageCount = Mathf.Max(1, Mathf.CeilToInt(baitEntries.Count / 6f));
                baitPage = Mathf.Clamp(baitPage, 0, pageCount - 1);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("上一页", compactButtonStyle, GUILayout.Width(100f))) baitPage--;
                GUILayout.Label("第 " + (baitPage + 1) + " / " + pageCount + " 页 · 全部 " + baitEntries.Count + " 种 · 可添加 " + addableCount + " 种",
                    centeredLabelStyle, GUILayout.ExpandWidth(true), GUILayout.Height(38f));
                if (GUILayout.Button("下一页", compactButtonStyle, GUILayout.Width(100f))) baitPage++;
                if (GUILayout.Button("全部 +1", compactButtonStyle, GUILayout.Width(100f)))
                {
                    List<BaitEntry> capturedBaits = new List<BaitEntry>(baitEntries);
                    RunAction(delegate { AddAllBaits(capturedBaits); });
                }
                if (GUILayout.Button("重新扫描", compactButtonStyle, GUILayout.Width(100f))) RefreshBaitEntries();
                GUILayout.EndHorizontal();

                int start = baitPage * 6;
                int end = Mathf.Min(start + 6, baitEntries.Count);
                for (int index = start; index < end; index++)
                {
                    BaitEntry entry = baitEntries[index];
                    if (!entry.CanAdd)
                    {
                        GUILayout.Label("鱼竿自带：" + entry.DisplayName + "（无需添加）", centeredLabelStyle, GUILayout.Height(42f));
                        continue;
                    }
                    if (!GUILayout.Button("添加鱼饵：" + entry.DisplayName, buttonStyle)) continue;
                    byte capturedIndex = entry.InventoryIndex;
                    string capturedName = entry.DisplayName;
                    RunAction(delegate
                    {
                        RequirePlayer().Inventory.ServerBoughtBait(capturedIndex);
                        actionStatus = "已添加鱼饵：" + capturedName;
                    });
                }
            }
            catch (Exception exception)
            {
                Logger.LogError("鱼饵扫描失败：" + exception);
                Debug.LogException(exception);
                GUILayout.Label("鱼饵扫描失败：" + exception.GetType().Name + " - " + exception.Message, statusStyle);
                if (GUILayout.Button("重试扫描鱼饵", buttonStyle))
                {
                    baitEntries.Clear();
                    RunAction(RefreshBaitEntries);
                }
            }
        }

        private void RefreshBaitEntries()
        {
            baitEntries.Clear();
            HashSet<BaitInfo> seen = new HashSet<BaitInfo>();
            IReadOnlyList<BaitInfo> inventoryBaits = GameInfo.AllBaits;

            if (inventoryBaits != null)
            {
                for (int index = 1; index < inventoryBaits.Count && index < byte.MaxValue; index++)
                    AddBaitEntry(inventoryBaits[index], (byte)index, true, seen);
            }

            BaitInfo[] resourceBaits;
            try { resourceBaits = Resources.LoadAll<BaitInfo>("Baits"); }
            catch { resourceBaits = new BaitInfo[0]; }
            for (int index = 0; index < resourceBaits.Length; index++)
            {
                BaitInfo bait = resourceBaits[index];
                byte inventoryIndex = byte.MaxValue;
                try { inventoryIndex = GameInfo.GetIndexOfBait(bait); }
                catch { }
                bool canAdd = inventoryBaits != null && inventoryIndex > 0 && inventoryIndex < inventoryBaits.Count;
                AddBaitEntry(bait, inventoryIndex, canAdd, seen);
            }

            GameInfo gameInfo = null;
            GameInfo[] gameInfos = Resources.FindObjectsOfTypeAll<GameInfo>();
            if (gameInfos.Length > 0) gameInfo = gameInfos[0];
            FieldInfo defaultBaitsField = AccessTools.Field(typeof(GameInfo), "_defaultBaits");
            BaitInfo[] defaultBaits = gameInfo == null || defaultBaitsField == null
                ? null : (BaitInfo[])defaultBaitsField.GetValue(gameInfo);
            if (defaultBaits != null)
                for (int index = 0; index < defaultBaits.Length; index++)
                    AddBaitEntry(defaultBaits[index], 0, false, seen);

            baitEntries.Sort(delegate(BaitEntry left, BaitEntry right)
            {
                if (left.CanAdd != right.CanAdd) return left.CanAdd ? -1 : 1;
                return string.Compare(left.DisplayName, right.DisplayName, StringComparison.CurrentCultureIgnoreCase);
            });
            baitPage = 0;
            actionStatus = "鱼饵扫描完成：全部 " + baitEntries.Count + " 种。";
        }

        private void AddBaitEntry(BaitInfo bait, byte inventoryIndex, bool canAdd, HashSet<BaitInfo> seen)
        {
            if (bait == null || !seen.Add(bait)) return;
            string displayName = null;
            try { displayName = bait.NameLocalized; }
            catch { }
            if (string.IsNullOrWhiteSpace(displayName))
            {
                try
                {
                    FieldInfo rawNameField = AccessTools.Field(typeof(BaitInfo), "_name");
                    if (rawNameField != null) displayName = rawNameField.GetValue(bait) as string;
                }
                catch { }
            }
            if (string.IsNullOrWhiteSpace(displayName))
            {
                try { displayName = bait.name; }
                catch { }
            }
            if (string.IsNullOrWhiteSpace(displayName)) displayName = "未命名鱼饵";
            baitEntries.Add(new BaitEntry(displayName, inventoryIndex, canAdd));
        }

        private void AddAllBaits(List<BaitEntry> entries)
        {
            PlayerInventory inventory = RequirePlayer().Inventory;
            int added = 0;
            for (int index = 0; index < entries.Count; index++)
            {
                if (!entries[index].CanAdd) continue;
                inventory.ServerBoughtBait(entries[index].InventoryIndex);
                added++;
            }
            actionStatus = "已为全部可添加鱼饵各添加 1 个，共 " + added + " 种。";
        }

        private void ReadCurrentPosition()
        {
            Player player = RequirePlayer();
            Vector3 position = player.Transform.position;
            teleportX = position.x.ToString("0.###", CultureInfo.InvariantCulture);
            teleportY = position.y.ToString("0.###", CultureInfo.InvariantCulture);
            teleportZ = position.z.ToString("0.###", CultureInfo.InvariantCulture);
            actionStatus = "已读取当前位置。";
        }

        private void TeleportToCoordinates()
        {
            Player player = RequirePlayer();
            float x, y, z;
            if (!TryParseFloat(teleportX, out x) || !TryParseFloat(teleportY, out y) || !TryParseFloat(teleportZ, out z))
                throw new InvalidOperationException("坐标格式不正确。");
            player.LocalTeleport(new Vector3(x, y, z), player.Transform.eulerAngles.y, true);
            actionStatus = "已传送到目标坐标。";
        }

        private static bool TryParseFloat(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                   float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private static Player RequirePlayer()
        {
            if (Player.LocalPlayer == null) throw new InvalidOperationException("请先进入游戏世界。主菜单中没有本地玩家。");
            return Player.LocalPlayer;
        }

        private sealed class SpawnEntry
        {
            internal readonly string InternalKey;
            internal readonly string DisplayName;

            internal SpawnEntry(string internalKey, string displayName)
            {
                InternalKey = internalKey;
                DisplayName = displayName;
            }
        }

        private sealed class BaitEntry
        {
            internal readonly string DisplayName;
            internal readonly byte InventoryIndex;
            internal readonly bool CanAdd;

            internal BaitEntry(string displayName, byte inventoryIndex, bool canAdd)
            {
                DisplayName = displayName;
                InventoryIndex = inventoryIndex;
                CanAdd = canAdd;
            }
        }
    }
}
