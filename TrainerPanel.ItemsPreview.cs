using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private readonly Dictionary<string, (Texture2D Texture, Rect Pixels)> itemPreviews =
            new Dictionary<string, (Texture2D Texture, Rect Pixels)>(StringComparer.Ordinal);

        private void DrawItemPreview(string id)
        {
            if (!itemPreviews.TryGetValue(id, out var preview))
            {
                if (Event.current.type != EventType.Layout)
                    return;

                if (itemPreviews.Count >= 48)
                    itemPreviews.Clear();
                preview = ReadItemPreview(id);
                itemPreviews[id] = preview;
            }

            if (preview.Texture == null)
                return;

            Rect bounds = GUILayoutUtility.GetRect(0, 76, GUILayout.ExpandWidth(true));
            GUI.Label(bounds, Hint("", "Vorschau des Standardgegenstands. Varianten können anders aussehen.",
                "Preview of the base item. Variants can look different."));
            if (Event.current.type != EventType.Repaint)
                return;

            Rect textureBounds = preview.Pixels;
            Texture2D texture = preview.Texture;
            var uv = new Rect(textureBounds.x / texture.width, textureBounds.y / texture.height,
                textureBounds.width / texture.width, textureBounds.height / texture.height);
            DrawSurface(bounds, PanelBackground);
            GUI.DrawTextureWithTexCoords(FitPreview(bounds, textureBounds.width, textureBounds.height), texture, uv);
        }

        private static (Texture2D Texture, Rect Pixels) ReadItemPreview(string id)
        {
            UnityEngine.Random.State random = UnityEngine.Random.state;
            try
            {
                Sprite sprite = CreatePreviewSprite(id);
                if (sprite == null || sprite.texture == null)
                    return default;

                Rect pixels = sprite.textureRect;
                return pixels.width > 0 && pixels.height > 0 ? (sprite.texture, pixels) : default;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Probably Stolen Trainer: preview unavailable for '{id}'. {error.Message}");
                return default;
            }
            finally
            {
                UnityEngine.Random.state = random;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Sprite CreatePreviewSprite(string id)
        {
            // Use the factory directly so preview items never receive a shop item ID or enter stock.
            GameItem item = DirectoryMaster.Create<GameItem>(id);
            try
            {
                if (!(item is GameItemElement element) || string.IsNullOrEmpty(item.spritePath))
                    return null;

                Sprite sprite = element.ResolveSpriteByName(item.spritePath);
                if (sprite == null || sprite == RenderHandler.unknownSprite ||
                    (sprite.packed && (sprite.packingMode == SpritePackingMode.Tight ||
                        sprite.packingRotation != SpritePackingRotation.None)))
                    return null;

                return sprite;
            }
            finally
            {
                if (item != null && item.parentInventory == null)
                    item.Destroy();
            }
        }

        private static Rect FitPreview(Rect bounds, float width, float height)
        {
            float scale = Math.Min(Math.Max(0, bounds.width - 12) / width, Math.Max(0, bounds.height - 12) / height);
            float fitWidth = width * scale;
            float fitHeight = height * scale;
            return new Rect(bounds.center.x - fitWidth / 2, bounds.center.y - fitHeight / 2, fitWidth, fitHeight);
        }
    }
}
