using System;
using System.Linq;
using UnityEngine;

namespace OutpostZero
{
    public sealed partial class OutpostGame
    {
        bool smokeMode;

        void Smoke()
        {
            try
            {
                void Check(bool result, string message)
                {
                    if (!result) throw new InvalidOperationException(message);
                }

                Check(game.position == new Vector2(0, 160), "Starting position");
                Check(game.party.SequenceEqual(new[] { 0, 1 }), "Starting party");
                Check(game.buildings.Count == 51 && game.buildings.All(b => b.hp == 400), "Starting walls");
                Check(game.characters.Select(c => c.hp).SequenceEqual(new[] { 160f, 110f, 200f, 180f }), "Starting health");
                Check(catalog.regions.Length == 6 && catalog.recipes.Length == 32, "Original regional and recipe counts");

                game.seed = 12345;
                UpdateChunks();
                var sample = chunks[new Vector2Int(1, 0)];
                var expected = new[] { new Vector2(1501.8039f, 155.3588f), new Vector2(979.3782f, 479.3307f),
                    new Vector2(930.2409f, 788.4722f), new Vector2(964.2502f, 299.1423f) };
                Check(sample.Count == expected.Length, "Original fixed-seed chunk size");
                for (int i = 0; i < sample.Count; i++)
                    Check(sample[i].node.id == "tree" && Vector2.Distance(sample[i].pos, expected[i]) < .001f, "Original fixed-seed node");

                var target = sample[0];
                Hit(target, target.hp + 1);
                Check(game.depleted.Any(d => d.id == target.id) && drops.Any(d => d.id == "wood"), "Harvest and depletion");
                game.bag.Add("cloth", 2, Capacity);
                Craft(catalog.recipes.First(r => r.outItems?.Any(o => o.id == "bandage") == true));
                Check(game.bandages == 1 && game.bag.Count("cloth") == 0, "Bandage crafting");
                Active.hp = 40;
                Bandage();
                Check(Mathf.Abs(Active.hp - 104) < .001f && game.bandages == 0, "Original bandage healing");
                game.storage.Add("wood", 100);
                var saved = JsonUtility.ToJson(game);
                Check(Restore(saved) && game.storage.Count("wood") == 100 && game.seed == 12345, "Save round trip");
                Check(!Restore("{}") && game.seed == 12345, "Invalid save leaves state intact");

                Check(art["player0"].height == 700 && art["player1"].width == 1040 && art["buildings"].width >= 3100, "Unscaled sprite atlas dimensions");
                Check(new[] { "crossbow_h", "turret_h", "turret2_h", "rubble1", "rubble2" }
                    .All(id => structures.TryGetValue(id, out var part) && part.rect.Length == 4), "Original structure sprite parts");
                Check(art["portraits"].width == 960 && catalog.icons.Any(icon => icon.id == "w0_0"), "Portrait and equipment assets");
                Skill(0);
                Check(visuals.Exists(effect => effect.kind == VisualKind.Ring), "Katana skill creates its attack ring");
                UpdateVisuals(1);
                Check(visuals.Count == 0, "Attack visuals expire");
                Debug.Log("OutpostZero smoke passed: original baseline, harvesting, crafting, healing, save round trip and sprite dimensions.");
                Application.Quit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
            }
        }
    }
}
