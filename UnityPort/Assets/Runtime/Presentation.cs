using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OutpostZero
{
    public sealed partial class OutpostGame
    {
        readonly Dictionary<string, Texture2D> art = new();
        GUIStyle text, title, button, field, box;
        readonly Dictionary<string, Art> structures = new(), effectArt = new();
        Color cream = new(.91f, .93f, .88f), dark = new(.07f, .10f, .09f, .96f);
        bool confirmReset, showCode;
        Vector2? joystick;
        int joystickId = -1;
        string craftCategory = "건축";
        bool TouchMode => Application.isMobilePlatform || Input.touchCount > 0 || joystickId >= 0;
        float WorldScale => Screen.height / (TouchMode ? 760f : 1080f);
        float UiScale => Mathf.Clamp(Screen.height / 760f, .62f, 1.25f);
        Vector2 ScreenCenter => new(Screen.width / 2f, Screen.height / 2f);
        Vector2 CameraPosition => placement != null ? NearestHub() : Position;
        float Zoom => placement != null ? Mathf.Min(WorldScale, Mathf.Min(Screen.width, Screen.height) / 1360f) : WorldScale;

        Vector2 MouseWorld() => CameraPosition + (new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) - ScreenCenter) / Zoom;
        Vector2 ScreenAt(Vector2 p) => ScreenCenter + (p - CameraPosition) * Zoom;

        void LoadArt()
        {
            foreach (var texture in Resources.LoadAll<Texture2D>("Original")) art.Add(texture.name, texture);
            foreach (var part in catalog.structureArt) structures.Add(part.id, part);
            foreach (var effect in catalog.effects) effectArt.Add(effect.id, effect);
        }

        void Styles()
        {
            if (text != null) return;
            var font = Resources.Load<Font>("Fonts/NotoSansKR");
            text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, wordWrap = true };
            text.normal.textColor = cream;
            title = new GUIStyle(text) { fontSize = 23, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 15, wordWrap = true, padding = new RectOffset(9, 9, 5, 5) };
            field = new GUIStyle(GUI.skin.textArea) { font = font, fontSize = 14, wordWrap = true };
            box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14) };
        }

        void Fill(Rect rectangle, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rectangle, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void Sprite(string sheet, Rect dest, int[] crop, bool mirror = false)
        {
            if (!art.TryGetValue(sheet, out var texture) || crop == null || crop.Length < 4) return;
            var uv = new Rect(crop[0] / (float)texture.width, 1 - (crop[1] + crop[3]) / (float)texture.height,
                crop[2] / (float)texture.width, crop[3] / (float)texture.height);
            if (mirror) { uv.x += uv.width; uv.width = -uv.width; }
            GUI.DrawTextureWithTexCoords(dest, texture, uv, true);
        }

        void WorldSprite(string sheet, Vector2 position, int[] crop, float width, float height, float foot, bool mirror = false)
        {
            var p = ScreenAt(position);
            if (p.x + width * Zoom < 0 || p.x - width * Zoom > Screen.width ||
                p.y + height * Zoom < 0 || p.y - height * Zoom > Screen.height) return;
            Sprite(sheet, new Rect(p.x - width * Zoom / 2, p.y + (foot - height) * Zoom, width * Zoom, height * Zoom), crop, mirror);
        }

        void DrawWorld()
        {
            int tier = TierAt(CameraPosition);
            var ground = art["ground" + (tier - 1)];
            float size = 512 * Zoom;
            Vector2 start = ScreenAt(Vector2.zero);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), ground,
                new Rect(-start.x / size, (start.y - Screen.height) / size, Screen.width / size, Screen.height / size), false);

            DrawHubRadius(Vector2.zero);
            foreach (var waypoint in game.waypoints) DrawHubRadius(waypoint);
            if (game.portalUses > 0) { PortalArt(game.portal); PortalArt(new Vector2(0, 160)); }
            var drawables = new List<(float depth, Action paint)>();
            foreach (var target in Targets)
            {
                if ((target.pos - CameraPosition).sqrMagnitude > 2400 * 2400) continue;
                drawables.Add((target.pos.y, () =>
                {
                    if (target.node != null)
                    {
                        var crop = target.node.art[target.variant].rect;
                        float width = target.radius * 2.8f;
                        float height = width * crop[3] / crop[2];
                        WorldSprite("objects", target.pos, crop, width, height, height * .4f);
                    }
                    else
                    {
                        var crop = target.enemy.art;
                        float height = crop[4];
                        WorldSprite("zombies", target.pos, crop, height * crop[2] / crop[3], height, target.radius,
                            target.pos.x > Position.x);
                    }
                    if (target.hp < target.maxHp)
                        WorldBar(target.pos, target.node == null ? -100 : -target.radius, target.hp / target.maxHp, new Color(.81f,.28f,.25f));
                }));
            }
            foreach (var building in game.buildings)
            {
                if ((building.position - CameraPosition).sqrMagnitude > 2000 * 2000) continue;
                drawables.Add((building.position.y, () =>
                {
                    var definition = BuildingOf(building);
                    float angle = definition.wall && Mathf.Abs(building.position.magnitude - 520) < .01f
                        ? Vector2.SignedAngle(Vector2.right, building.position) : 0;
                    float scale = definition.width / structures[building.id].originalWidth;
                    if (building.hp <= 0)
                    {
                        string debris = building.id is "wall_iron" or "refinery" or "turret" or "turret2" ? "rubble2" : "rubble1";
                        DrawStructurePart(debris, building.position, definition.width / structures[debris].originalWidth, angle);
                    }
                    else
                    {
                        DrawStructurePart(building.id, building.position, scale, angle);
                        if (definition.range > 0) DrawStructurePart(building.id + "_h", building.position, scale, building.heading);
                        if (building.hp < BuildingHp(building))
                            WorldBar(building.position, -definition.width * .58f, building.hp / BuildingHp(building), new Color(.92f, .68f, .26f));
                    }
                }));
            }
            drawables.Add((0, () => DrawHub(Vector2.zero)));
            foreach (var waypoint in game.waypoints) drawables.Add((waypoint.y, () => DrawHub(waypoint)));
            foreach (var candidate in game.companions)
            {
                if (candidate.joined || (candidate.position - CameraPosition).sqrMagnitude > 2200 * 2200) continue;
                drawables.Add((candidate.position.y, () =>
                {
                    DrawCharacter(candidate.hero, candidate.position, 0, 0, false);
                    Vector2 p = ScreenAt(candidate.position + new Vector2(-45, -120));
                    GUI.Label(new Rect(p.x, p.y, 160, 24), candidate.met ? catalog.characters[candidate.hero].n : "???", text);
                }));
            }
            drawables.Add((Position.y, DrawHero));
            foreach (var entry in drawables.OrderBy(entry => entry.depth)) entry.paint();

            foreach (var drop in drops)
            {
                var crop = catalog.icons.FirstOrDefault(icon => icon.id == drop.id)?.rect;
                if (crop != null) WorldSprite("icons", drop.pos, crop, 43, 43, 22);
                else
                {
                    var p = ScreenAt(drop.pos);
                    Fill(new Rect(p.x - 5, p.y - 5, 10, 10), new Color(.93f,.69f,.22f));
                }
            }
            foreach (var shot in shots)
            {
                var point = ScreenAt(shot.pos);
                float r = Mathf.Max(3, shot.radius * Zoom);
                var color = shot.hostile ? Flame : shot.radius > 12 ? Steel : new Color(1, .86f, .46f);
                if (shot.arrow)
                    DrawEffectFrame(shot.drag ? "arrow_big" : "arrow", shot.pos, shot.drag ? 180 : 90, Time.time * 12 % 4,
                        Vector2.SignedAngle(Vector2.right, shot.direction));
                else Line(point - shot.direction * r * 3.5f, point + shot.direction * r, r * 1.3f, color);
            }
            foreach (var cloud in smokes)
                DrawEffectFrame("smoke", cloud.point, cloud.radius * 2.2f, (4 - cloud.duration) * 12 % 8,
                    opacity: Mathf.Min(1, cloud.duration));
            foreach (var zombie in zombies)
                if (zombie.hp > 0 && zombie.bound > 0)
                    DrawEffectFrame("bind", zombie.pos + Vector2.up * zombie.radius, zombie.radius * 5, Time.time * 12 % 8,
                        opacity: Mathf.Min(1, zombie.bound * 3), heightScale: .45f);
            DrawVisuals();
            if (cutinTime > 0 && art.TryGetValue("cutin" + cutinHero, out var cutin))
            {
                var previous = GUI.color;
                GUI.color = new Color(1, 1, 1, .7f * Mathf.Clamp01(cutinTime / .8f));
                float height = 800 * Zoom;
                float width = height * cutin.width / cutin.height;
                GUI.DrawTexture(new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height), cutin);
                GUI.color = previous;
            }
            if (placement != null || selectedBuild != null)
            {
                Vector2 target = Snap(MouseWorld()), point = ScreenAt(target);
                float sizePreview = 64 * Zoom;
                bool allowed = CanPlace(target);
                if (placement != null)
                {
                    var previous = GUI.color;
                    var part = structures[placement.build];
                    var def = catalog.buildings.First(b => b.id == placement.build);
                    GUI.color = allowed ? new Color(.65f, 1, .7f, .65f) : new Color(1, .43f, .4f, .56f);
                    DrawStructurePart(def.id, target, def.width / part.originalWidth, 0);
                    if (def.range > 0) DrawStructurePart(def.id + "_h", target, def.width / part.originalWidth, 0);
                    GUI.color = previous;
                }
                else Fill(new Rect(point.x - sizePreview / 2, point.y - sizePreview / 2, sizePreview, sizePreview),
                    allowed ? new Color(.4f,1,.52f,.48f) : new Color(1,.33f,.28f,.52f));
            }
        }

        void DrawStructurePart(string id, Vector2 position, float scale, float rotation)
        {
            if (!structures.TryGetValue(id, out var part)) return;
            var point = ScreenAt(position);
            float size = scale * Zoom;
            var matrix = GUI.matrix;
            if (rotation != 0) GUIUtility.RotateAroundPivot(rotation, point);
            Sprite("buildings", new Rect(point.x - part.pivot[0] * size, point.y - part.pivot[1] * size,
                part.originalWidth * size, part.originalHeight * size), part.rect);
            GUI.matrix = matrix;
        }

        void DrawHubRadius(Vector2 position)
        {
            if ((position - CameraPosition).magnitude > ScreenCenter.magnitude / Zoom + HubRadius) return;
            Curve(position, HubRadius, 0, 360, 4, new Color(.5f, .75f, 1, .38f));
        }

        void DrawHub(Vector2 position)
        {
            if (position == Vector2.zero)
            {
                int[] crop = catalog.coreArt;
                WorldSprite("buildings", position, crop, 150, 150 * crop[3] / crop[2], 62);
                return;
            }
            var color = new Color(.48f, .81f, 1);
            var a = ScreenAt(position + new Vector2(0, -40));
            var b = ScreenAt(position + new Vector2(24, 0));
            var c = ScreenAt(position + new Vector2(0, 40));
            var d = ScreenAt(position + new Vector2(-24, 0));
            float width = 4 * Zoom;
            Line(a, b, width, color);
            Line(b, c, width, color);
            Line(c, d, width, color);
            Line(d, a, width, color);
        }

        void DrawHero()
        {
            int i = game.active;
            int height = Hero.frameHeight;
            int frame = moving ? Mathf.FloorToInt(animationTime * Hero.fps) % Hero.frames : 0;
            var previous = GUI.color;
            if (invulnerable > 0 && Mathf.FloorToInt(Time.time * 12) % 2 == 0) GUI.color = new Color(1,1,1,.55f);
            float lift = aerial > 0 ? Mathf.Min(1, (3 - aerial) / .30f) * 300 : 0;
            if (aerial > 0)
            {
                Curve(Position, 248 * RangeFactor, 0, 360, 4, new Color(1, .83f, .46f, .7f), .9f);
                var airborne = art["cutin2"];
                WorldSprite("cutin2", Position + Vector2.down * lift, new[] { 0, 0, airborne.width, airborne.height },
                    height * 1.3f * airborne.width / airborne.height, height * 1.3f, 86, flip);
            }
            else DrawCharacter(i, Position, frame, direction, flip);
            GUI.color = previous;
            if (blessing > 0 || buffTime > 0 && i == 0)
                Curve(Position + new Vector2(0, 65), 64, 0, 360, 4,
                    blessing > 0 ? new Color(.47f,1,.68f,.8f) : new Color(1,.31f,.26f,.72f), .36f);
            if (i == 2 && invulnerable > .35f)
                Curve(Position + new Vector2(0, -10), 70 * RangeFactor, 0, 360, 5, new Color(.61f,.86f,1,.82f), 1.43f);
            WorldBar(Position, -112 - lift, Active.hp / MaxHp(i), new Color(.36f,.82f,.44f));
        }

        void DrawCharacter(int index, Vector2 position, int frame, int row, bool mirror)
        {
            var hero = catalog.characters[index];
            int width = hero.frameWidth, height = hero.frameHeight;
            WorldSprite("player" + index, position, new[] { frame * width, row * height, width, height },
                width * 1.3f, height * 1.3f, 86, mirror);
        }

        void WorldBar(Vector2 at, float height, float fraction, Color color)
        {
            var p = ScreenAt(at + new Vector2(0, height));
            var r = new Rect(p.x - 37 * Zoom, p.y, 74 * Zoom, 8 * Zoom);
            Fill(r, new Color(0,0,0,.7f));
            r.width *= Mathf.Clamp01(fraction);
            Fill(r, color);
        }

        void OnGUI()
        {
            if (game == null || art.Count == 0) return;
            Styles();
            if (Event.current.type == EventType.Repaint) DrawWorld();
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(UiScale, UiScale, 1));
            float w = Screen.width / UiScale, h = Screen.height / UiScale;
            if (panel == null) DrawHud(w, h);
            else if (panel == DialoguePanel) DrawCompanionDialogue(w, h);
            else DrawPanel(w, h);
            if (Time.unscaledTime < noticeTime)
            {
                float width = Mathf.Min(480, w - 24);
                Fill(new Rect((w - width) / 2, h - 112, width, 36), dark);
                GUI.Label(new Rect((w - width) / 2 + 12, h - 108, width - 24, 32), notice, text);
            }
            GUI.matrix = matrix;
        }

        void DrawHud(float w, float h)
        {
            Fill(new Rect(12, 12, 236, 111), dark);
            for (int i = 0; i < game.party.Length; i++)
            {
                int index = game.party[i];
                var ch = game.characters[index];
                float top = 18 + i * 36;
                if (GUI.Button(new Rect(18, top, 221, 34),
                    $"       {i + 1}  {catalog.characters[index].n}   Lv.{ch.level}   {Mathf.Max(0, Mathf.CeilToInt(ch.hp))}/{(int)MaxHp(index)}", button))
                    Switch(index);
                if (Event.current.type == EventType.Repaint)
                    Sprite("portraits", new Rect(21, top + 2, 29, 30), new[] { index * 240 + 30, 0, 180, 196 });
            }
            GUI.Label(new Rect(20, 91, 221, 27), $"{catalog.regions[TierAt(Position) - 1].n}  ·  {RegionAt(Position)}지역", text);
            DrawRecruitTracker();
            float y = h - 57;
            string[] keys = { "Q", "E", "Shift", "R" };
            float skillWidth = Mathf.Min(114, (w - 14) / 4);
            for (int i = 0; i < 4; i++)
            {
                string status = i == 3 ? $"{Mathf.FloorToInt(Active.ult)}%" :
                    Active.cooldown[i] > 0 ? $"{Active.cooldown[i]:0.0}s" : keys[i];
                if (GUI.Button(new Rect(w - (4 - i) * skillWidth - 6, y, skillWidth - 3, 45),
                    $"{Hero.skills[i]}\n{status}", button)) Skill(i);
            }
            if (GUI.Button(new Rect(w - 82, 12, 68, 36), "메뉴", button)) Open("메뉴");
            if (GUI.Button(new Rect(w - 156, 12, 68, 36), "가방", button)) Open("가방");
            if (w > 450 && GUI.Button(new Rect(w - 230, 12, 68, 36), "제작", button)) Open("제작");
            if (TouchMode)
            {
                if (GUI.Button(new Rect(w - 220, y - 41, 68, 34), "상호작용", button)) Interact();
                if (GUI.Button(new Rect(w - 149, y - 41, 68, 34), $"붕대 {game.bandages}", button)) Bandage();
                if (GUI.Button(new Rect(w - 78, y - 41, 68, 34), $"포탈 {game.scrolls}", button)) Portal();
            }
            ReadJoystick(w, h);
        }

        void ReadJoystick(float w, float h)
        {
            if (!TouchMode) return;
            foreach (var touch in Input.touches)
            {
                var p = new Vector2(touch.position.x / UiScale, h - touch.position.y / UiScale);
                if (touch.phase == TouchPhase.Began && joystickId < 0 && p.x < w * .5f && p.y > 131 && p.y < h - 57 &&
                    placement == null && selectedBuild == null)
                {
                    joystickId = touch.fingerId;
                    joystick = p;
                }
                if (touch.fingerId != joystickId) continue;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                { joystickId = -1; joystick = null; touchDirection = Vector2.zero; }
                else if (joystick.HasValue) touchDirection = Vector2.ClampMagnitude((p - joystick.Value) / 45, 1);
            }
            if (!joystick.HasValue) return;
            Vector2 center = joystick.Value;
            Fill(new Rect(center.x - 30, center.y - 30, 60, 60), new Color(.07f,.1f,.09f,.38f));
            Vector2 thumb = center + touchDirection * 29;
            Fill(new Rect(thumb.x - 12, thumb.y - 12, 24, 24), new Color(.75f,.86f,.72f,.65f));
        }

        void Open(string next)
        {
            panel = next;
            scroll = Vector2.zero;
            joystick = null;
            joystickId = -1;
            touchDirection = Vector2.zero;
            confirmReset = showCode = false;
        }

        void Toggle(string next)
        {
            if (panel != "강화 선택" && panel != DialoguePanel) Open(panel == next ? null : next);
        }

        bool Button(string label, bool enabled = true, params GUILayoutOption[] options)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool pressed = GUILayout.Button(label, button, options);
            GUI.enabled = previous;
            return pressed;
        }

        void Row(string label) => GUILayout.Label(label, text);

        void ItemIcon(string id)
        {
            var crop = catalog.icons.FirstOrDefault(icon => icon.id == id)?.rect;
            if (crop == null) return;
            Rect bounds = GUILayoutUtility.GetRect(26, 26, GUILayout.Width(26), GUILayout.Height(26));
            if (Event.current.type == EventType.Repaint) Sprite("icons", bounds, crop);
        }
        string CostLabel(Amount[] cost) => string.Join(" · ", cost.Select(c => $"{catalog.NameOf(c.id)} {Have(c.id)}/{c.count}"));

        void DrawPanel(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, .66f));
            float width = Mathf.Min(810, w - 24), height = Mathf.Min(620, h - 24);
            var area = new Rect((w - width) / 2, (h - height) / 2, width, height);
            Fill(area, dark);
            GUILayout.BeginArea(area, box);
            string current = panel;
            GUILayout.BeginHorizontal();
            GUILayout.Label(current, title);
            GUILayout.FlexibleSpace();
            if (current != "강화 선택" && Button("닫기", true, GUILayout.Width(72))) Open(null);
            GUILayout.EndHorizontal();
            if (current != "강화 선택")
            {
                GUILayout.BeginHorizontal();
                foreach (var tab in new[] { "가방", "제작", "캐릭터", "강화", "메뉴" })
                    if (Button(tab, current != tab)) Open(tab);
                GUILayout.EndHorizontal();
            }
            scroll = GUILayout.BeginScrollView(scroll);
            switch (current)
            {
                case "메뉴": DrawMenu(); break;
                case "가방": DrawInventory(); break;
                case "제작": DrawCraft(); break;
                case "캐릭터": DrawParty(); break;
                case "강화": DrawPassives(); break;
                case "강화 선택": DrawLevel(); break;
                case "이동": DrawTravel(); break;
                case "구조물": DrawStructure(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawMenu()
        {
            Row("WASD / 방향키 이동 · Q/E/Shift/R 스킬 · 1/2 캐릭터 교체 · F 상호작용");
            Row("C 제작 · I 가방 · P 강화 · B 포탈 · ` 붕대 · Esc 메뉴");
            Row("사망 시 가방 아이템 손실");
            GUILayout.BeginHorizontal();
            foreach (var option in new[] { ("none","없음"), ("half","절반"), ("all","전부") })
                if (Button(option.Item2, game.difficulty != option.Item1)) game.difficulty = option.Item1;
            GUILayout.EndHorizontal();
            if (Button("저장")) Save(true);
            if (Button("저장 코드 내보내기"))
            {
                Save(false);
                saveCode = PlayerPrefs.GetString(SaveKey);
                showCode = true;
            }
            if (Button("저장 코드 붙여넣기")) { saveCode = ""; showCode = true; }
            if (showCode)
            {
                saveCode = GUILayout.TextArea(saveCode, field, GUILayout.MinHeight(113));
                if (Button("저장 불러오기", !string.IsNullOrWhiteSpace(saveCode)))
                {
                    if (Restore(saveCode)) { Save(false); Open(null); Notice("저장을 불러왔어요"); }
                    else Notice("Unity 저장 코드를 읽지 못했어요");
                }
            }
            if (Button(confirmReset ? "현재 진행을 지우고 다시 시작" : "새 게임"))
            {
                if (!confirmReset) confirmReset = true;
                else { game = Progress.New(catalog); ResetWorld(); Save(false); Open(null); }
            }
        }

        void DrawInventory()
        {
            Row($"가방  {game.bag.slots.Count}/{Capacity}   ·   붕대 {game.bandages}   ·   포탈 {game.scrolls}");
            foreach (var slot in game.bag.slots.ToArray())
            {
                GUILayout.BeginHorizontal();
                ItemIcon(slot.id);
                Row($"{catalog.NameOf(slot.id)} ×{slot.count}");
                if (slot.id.StartsWith("wp", StringComparison.Ordinal) && Button("설치"))
                { selectedBuild = slot.id; Open(null); }
                if (InHub && Button("창고에 넣기"))
                { game.storage.Add(slot.id, slot.count); game.bag.Take(slot.id, slot.count); }
                GUILayout.EndHorizontal();
            }
            if (InHub)
            {
                if (Button("재료 모두 넣기", game.bag.slots.Count > 0))
                {
                    foreach (var slot in game.bag.slots) game.storage.Add(slot.id, slot.count);
                    game.bag.slots.Clear();
                }
                Row("공유 창고");
                foreach (var item in game.storage.slots.GroupBy(slot => slot.id).Select(group => (id: group.Key, count: group.Sum(s => s.count))).ToArray())
                {
                    GUILayout.BeginHorizontal();
                    ItemIcon(item.id);
                    Row($"{catalog.NameOf(item.id)} ×{item.count}");
                    if (Button("받기", game.bag.CanFit(item.id, 1, Capacity)))
                    {
                        int left = game.bag.Add(item.id, item.count, Capacity);
                        game.storage.Take(item.id, item.count - left);
                    }
                    GUILayout.EndHorizontal();
                }
                if (game.bagExpansion < catalog.bagCosts.Length)
                {
                    var cost = catalog.bagCosts[game.bagExpansion].cost;
                    if (Button($"가방 확장  +6   {CostLabel(cost)}", CanPay(cost))) { Pay(cost); game.bagExpansion++; }
                }
            }
        }

        void DrawCraft()
        {
            GUILayout.BeginHorizontal();
            foreach (var category in new[] { "건축", "제련", "소모품", "결정체", "장비" })
                if (Button(category, craftCategory != category)) craftCategory = category;
            GUILayout.EndHorizontal();
            if (craftCategory == "장비")
            {
                var character = game.characters[inspected];
                Row(catalog.characters[inspected].n);
                if (Button("캐릭터 선택")) Open("캐릭터");
                foreach (var material in catalog.materials)
                {
                    GUILayout.BeginHorizontal();
                    Row($"{material.n} {material.g}");
                    if (Button($"무기   {CostLabel(material.cost)}", InHub && character.joined && CanPay(material.cost)))
                    { Pay(material.cost); character.weapon = Array.IndexOf(catalog.materials, material); }
                    if (Button($"방어구   {CostLabel(material.acost)}", InHub && character.joined && CanPay(material.acost)))
                    { Pay(material.acost); character.armor = Array.IndexOf(catalog.materials, material); }
                    GUILayout.EndHorizontal();
                }
                return;
            }

            foreach (var recipe in catalog.recipes.Where(r => r.cat == craftCategory))
            {
                GUILayout.BeginHorizontal();
                Row($"{recipe.n}   {CostLabel(recipe.cost)}\n{recipe.note}");
                if (Button(string.IsNullOrEmpty(recipe.build) ? "제작" : "설치", CanCraft(recipe), GUILayout.Width(80)))
                    Craft(recipe);
                GUILayout.EndHorizontal();
            }
        }

        void DrawParty()
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < game.characters.Length; i++)
                if (Button(catalog.characters[i].n, i != inspected)) inspected = i;
            GUILayout.EndHorizontal();
            var ch = game.characters[inspected];
            var weapon = catalog.materials[ch.weapon];
            Row($"Lv.{ch.level}   경험치 {ch.experience}/{ExperienceNeeded(ch)}");
            GUILayout.BeginHorizontal();
            ItemIcon($"w{inspected}_{ch.weapon / 3}");
            Row($"무기  {weapon.n} {weapon.g}");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (ch.armor >= 0) ItemIcon($"a{ch.armor / 3}");
            Row(ch.armor >= 0 ? $"방어구  {catalog.materials[ch.armor].an} {catalog.materials[ch.armor].g}" : "방어구 없음");
            GUILayout.EndHorizontal();
            if (!ch.joined) { Row("아직 영입하지 않은 동료예요"); return; }
            if (Button("장비 제작", InHub)) { craftCategory = "장비"; Open("제작"); }
            if (game.party.Length == 1 && Button("출전 2에 배치", InHub && game.party[0] != inspected))
                game.party = new[] { game.party[0], inspected };
            for (int slot = 0; slot < game.party.Length; slot++)
            {
                int other = game.party.Length > 1 ? game.party[1 - slot] : -1;
                if (Button($"출전 {slot + 1}  ·  {catalog.characters[game.party[slot]].n}", InHub && inspected != other && inspected != game.party[slot]))
                {
                    if (game.active == game.party[slot]) game.active = inspected;
                    game.party[slot] = inspected;
                    ch.hp = MaxHp(inspected);
                }
            }
        }

        void DrawPassives()
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < game.characters.Length; i++)
                if (Button(catalog.characters[i].n, i != inspected)) inspected = i;
            GUILayout.EndHorizontal();
            foreach (var passive in game.characters[inspected].passives)
                Row($"{catalog.upgrades.First(u => u.k == passive.id).n} ×{passive.count}");
        }

        void DrawLevel()
        {
            if (choices == null) return;
            foreach (var upgrade in choices)
            {
                if (!Button($"{upgrade.n}\n{upgrade.d}")) continue;
                float hp = MaxHp(game.active);
                Active.Improve(upgrade.k);
                Active.hp += MaxHp(game.active) - hp;
                choices = null;
                Open(null);
                break;
            }
        }

        void DrawTravel()
        {
            var hubs = new[] { Vector2.zero }.Concat(game.waypoints).ToArray();
            for (int i = 0; i < hubs.Length; i++)
            {
                var hub = hubs[i];
                if (!Button(i == 0 ? "거점" : $"웨이포인트 {i}", hub != NearestHub())) continue;
                game.position = hub + new Vector2(0, i == 0 ? 160 : 90);
                ResetWorld();
                Open(null);
                Save(false);
            }
        }

        void DrawStructure()
        {
            var structure = inspectedStructure;
            if (structure == null) return;
            var definition = BuildingOf(structure);
            float max = BuildingHp(structure);
            Row($"{definition.n}   Lv.{structure.level}   {Mathf.CeilToInt(structure.hp)}/{max}");
            var recipe = catalog.recipes.First(r => r.build == structure.id);
            if (structure.hp < max && Button($"수리 / 재건   {CostLabel(recipe.cost)}", CanPay(recipe.cost)))
            { Pay(recipe.cost); structure.hp = max; }
            if (structure.level > definition.upgrades.Length || structure.hp < max) return;
            var cost = definition.upgrades[structure.level - 1].cost;
            if (Button($"업그레이드   {CostLabel(cost)}", CanPay(cost)))
            { Pay(cost); structure.level++; structure.hp = BuildingHp(structure); }
        }
    }
}
