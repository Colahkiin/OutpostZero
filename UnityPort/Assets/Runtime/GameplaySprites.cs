using System;
using UnityEngine;

namespace OutpostZero
{
    public sealed partial class OutpostGame
    {
        [Serializable] sealed class GameplaySpriteCatalog { public GameplaySprite[] heroes; }
        [Serializable] sealed class GameplaySprite
        {
            public string sheet;
            public float hip;
            public int[] cuts;
            public int[] tops;
            public int[] bottoms;
            [NonSerialized] public Texture2D texture;
        }

        GameplaySprite[] gameplaySprites;
        Material gameplaySpriteMaterial;
        float characterAction;
        const float ActionLength = .24f;

        void LoadGameplaySprites()
        {
            var data = Resources.Load<TextAsset>("Gameplay/poses");
            if (data == null) return;
            gameplaySprites = JsonUtility.FromJson<GameplaySpriteCatalog>(data.text).heroes;
            foreach (var hero in gameplaySprites)
                hero.texture = Resources.Load<Texture2D>("Gameplay/" + hero.sheet);
            var shader = Resources.Load<Shader>("Gameplay/GameplaySprite");
            if (shader != null && shader.isSupported)
                gameplaySpriteMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        void CharacterAction() => characterAction = ActionLength;

        bool DrawGameplaySprite(int index, Vector2 position, int row, bool mirror, bool active)
        {
            if (gameplaySprites == null || index >= gameplaySprites.Length || gameplaySprites[index].texture == null) return false;
            var sprite = gameplaySprites[index];
            Texture2D sheet = sprite.texture;
            row = Mathf.Clamp(row, 0, 4);
            float sourceX = sprite.cuts[row], sourceY = sprite.tops[row];
            float width = sprite.cuts[row + 1] - sourceX, height = sprite.bottoms[row] - sourceY;
            float phase = active && moving ? animationTime * 22 : 0;
            float action = active ? Mathf.Sin(Mathf.Clamp01(characterAction / ActionLength) * Mathf.PI) : 0;
            float dash = active && dashTime > 0 ? 1 : 0;
            float idle = active && !moving ? Mathf.Sin(Time.time * 2.8f) : 0;
            float run = active && moving ? 1 : 0;
            float displayHeight = 181 * Zoom;
            float displayWidth = displayHeight * width / height;
            Vector2 feet = ScreenAt(position + Vector2.up * 85);
            float bob = Zoom * (run * (2 - Mathf.Cos(phase * 2) * 2) + dash * 4 + action * 4);
            Vector2 anchor = new(feet.x, feet.y - bob);

            float sign = mirror ? -1 : 1;
            float lean = active ? sign * (run * (3.5f + Mathf.Sin(phase) * 1.5f) + dash * 13 + action * 7) : 0;
            float drawnHeight = displayHeight * (1 + idle * .009f + action * .026f - dash * .07f);
            var crop = new Rect(sourceX / sheet.width, 1 - (sourceY + height) / sheet.height, width / sheet.width, height / sheet.height);
            var body = new Rect(anchor.x - displayWidth / 2, anchor.y - drawnHeight, displayWidth, drawnHeight);
            if (active && gameplaySpriteMaterial != null && (run > 0 || action > 0 || dash > 0))
            {
                var draw = new Rect(body.x - displayWidth * .24f, body.y - drawnHeight * .17f,
                    displayWidth * 1.48f, drawnHeight * 1.34f);
                gameplaySpriteMaterial.SetVector("_Crop", new Vector4(crop.x, crop.y, crop.width, crop.height));
                gameplaySpriteMaterial.SetVector("_Motion", new Vector4(Mathf.Sin(phase) * run, 0, sign, lean * Mathf.Deg2Rad));
                gameplaySpriteMaterial.SetVector("_Geometry", new Vector4(body.width / draw.width,
                    body.height / draw.height, body.width / body.height, sprite.hip));
                gameplaySpriteMaterial.SetColor("_Tint", GUI.color);
                Graphics.DrawTexture(draw, sheet, new Rect(0, 0, 1, 1), 0, 0, 0, 0,
                    Color.white, gameplaySpriteMaterial);
            }
            else
            {
                if (mirror) { crop.x += crop.width; crop.width = -crop.width; }
                GUI.DrawTextureWithTexCoords(body, sheet, crop, true);
            }
            return true;
        }
    }
}
