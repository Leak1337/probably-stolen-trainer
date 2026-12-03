using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private readonly List<Texture2D> themeTextures = new List<Texture2D>();
        private GUISkin panelSkin;
        private GUIStyle titleStyle;
        private GUIStyle itemTitleStyle;
        private GUIStyle controlStyle;
        private GUIStyle selectedControlStyle;
        private GUIStyle navStyle;
        private GUIStyle selectedNavStyle;
        private GUIStyle cardStyle;
        private GUIStyle primaryButtonStyle;
        private GUIStyle balanceStyle;
        private GUIStyle feedbackStyle;

        private void PreparePanelStyles()
        {
            if (panelSkin != null)
                return;

            var skin = Instantiate(GUI.skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            panelSkin = skin;
            Texture2D surface = RoundedTexture(ControlBackground);
            Texture2D hover = RoundedTexture(ControlHover);
            Texture2D active = RoundedTexture(SelectedBackground);
            Texture2D field = RoundedTexture(PanelBackground, PanelBorder);
            Texture2D fieldFocused = RoundedTexture(PanelBackground, Accent);
            Texture2D card = RoundedTexture(PanelHeader, PanelBorder);
            Texture2D accent = RoundedTexture(Accent);
            Texture2D accentHover = RoundedTexture(new Color32(167, 251, 221, 255));

            skin.label = new GUIStyle(skin.label) { fontSize = 16, wordWrap = true };
            skin.label.normal.textColor = new Color32(223, 231, 236, 255);
            skin.button = MakeButton(surface, hover, active, Color.white);
            skin.textField = new GUIStyle(skin.textField)
            {
                fixedHeight = 34,
                fontSize = 16,
                padding = new RectOffset(9, 9, 6, 6),
                border = new RectOffset(10, 10, 10, 10)
            };
            SetState(skin.textField.normal, field, Color.white);
            SetState(skin.textField.hover, field, Color.white);
            SetState(skin.textField.active, fieldFocused, Color.white);
            SetState(skin.textField.focused, fieldFocused, Color.white);
            skin.toggle = new GUIStyle(skin.toggle)
            {
                fontSize = 15,
                wordWrap = true,
                margin = new RectOffset(2, 2, 4, 4)
            };

            titleStyle = new GUIStyle(skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                wordWrap = false,
                fontSize = 20,
                fontStyle = FontStyle.Bold
            };
            itemTitleStyle = new GUIStyle(titleStyle) { wordWrap = true };
            balanceStyle = new GUIStyle(titleStyle) { fontSize = 24 };
            balanceStyle.normal.textColor = Accent;
            feedbackStyle = new GUIStyle(skin.label)
            {
                padding = new RectOffset(12, 12, 8, 8),
                border = new RectOffset(10, 10, 10, 10)
            };
            SetState(feedbackStyle.normal, active, Accent);

            controlStyle = MakeButton(surface, hover, active, Color.white);
            selectedControlStyle = MakeButton(active, active, active, Accent);
            navStyle = new GUIStyle(controlStyle) { alignment = TextAnchor.MiddleLeft };
            navStyle.normal.background = null;
            selectedNavStyle = new GUIStyle(selectedControlStyle) { alignment = TextAnchor.MiddleLeft };
            primaryButtonStyle = MakeButton(accent, accentHover, accent, PanelBackground);
            cardStyle = new GUIStyle
            {
                stretchWidth = true,
                padding = new RectOffset(15, 15, 13, 13),
                margin = new RectOffset(0, 2, 0, 12),
                border = new RectOffset(10, 10, 10, 10)
            };
            cardStyle.normal.background = card;
        }

        private static GUIStyle MakeButton(Texture2D normal, Texture2D hover, Texture2D active, Color text)
        {
            var style = new GUIStyle
            {
                stretchWidth = true,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                margin = new RectOffset(4, 4, 3, 3),
                padding = new RectOffset(9, 9, 7, 7),
                border = new RectOffset(10, 10, 10, 10)
            };
            SetState(style.normal, normal, text);
            SetState(style.hover, hover, text);
            SetState(style.focused, hover, text);
            SetState(style.active, active, text);
            SetState(style.onNormal, active, text);
            SetState(style.onHover, hover, text);
            SetState(style.onFocused, hover, text);
            SetState(style.onActive, active, text);
            return style;
        }

        private static void SetState(GUIStyleState state, Texture2D background, Color color)
        {
            state.background = background;
            state.textColor = color;
        }

        private Texture2D RoundedTexture(Color fill, Color? stroke = null)
        {
            const int size = 32;
            const float radius = 8;
            const float inner = size / 2f - radius;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Math.Max(0, Math.Abs(x + 0.5f - size / 2f) - inner);
                float dy = Math.Max(0, Math.Abs(y + 0.5f - size / 2f) - inner);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                Color pixel = stroke.HasValue && (distance > radius - 1 || x == 0 || y == 0 || x == size - 1 || y == size - 1)
                    ? stroke.Value : fill;
                pixel.a *= Math.Clamp(radius + 0.5f - distance, 0, 1);
                pixels[y * size + x] = pixel;
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            themeTextures.Add(texture);
            return texture;
        }

        private void OnDestroy()
        {
            if (panelSkin != null)
                Destroy(panelSkin);
            foreach (Texture2D texture in themeTextures)
                Destroy(texture);
        }
    }
}
