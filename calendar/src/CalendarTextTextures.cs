using System;
using System.Collections.Concurrent;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace calendar.src
{
    /// <summary>
    /// Renders the calendar's month and day text with the game's font and places it in the block texture atlas,
    /// so the calendar mesh can be part of the normal chunk mesh. Each label ("January", "17", ...) is rendered once
    /// per session and shared by every calendar: at most 12 month labels and DaysPerMonth day labels.
    /// Textures can only be made on the main thread; the tesselation thread only reads finished positions.
    /// </summary>
    public class CalendarTextTextures
    {
        // Same 2:1 aspect as the text areas of shapes/block/calendar.json (14 x 7 voxels).
        public const int Width = 128;
        public const int Height = 64;

        private const double MonthFontPx = 40;
        private const double DayFontPx = 56;
        private const int SidePadding = 6;

        private static readonly double[] InkColor = { 0.0, 0.0, 0.0, 1.0 };

        private readonly ICoreClientAPI capi;
        private readonly ConcurrentDictionary<string, TextureAtlasPosition> positions = new ConcurrentDictionary<string, TextureAtlasPosition>();

        public CalendarTextTextures(ICoreClientAPI capi)
        {
            this.capi = capi;
        }

        public static string MonthLabel(string month) => Lang.Get("calendar:" + month);

        public static string DayLabel(int day) => day.ToString();

        /// <summary>Returns the atlas position of a rendered label, or null if it has not been rendered yet.</summary>
        public TextureAtlasPosition Get(string label)
        {
            return positions.TryGetValue(label, out TextureAtlasPosition pos) ? pos : null;
        }

        public bool HasDate(CalendarDate date)
        {
            return positions.ContainsKey(MonthLabel(date.Month)) && positions.ContainsKey(DayLabel(date.Day));
        }

        /// <summary>Renders the labels for a date if needed. Main thread only.</summary>
        public void EnsureDate(CalendarDate date)
        {
            Ensure(MonthLabel(date.Month), MonthFontPx);
            Ensure(DayLabel(date.Day), DayFontPx);
        }

        /// <summary>Forgets all labels, for when the block atlas is rebuilt.</summary>
        public void Clear()
        {
            positions.Clear();
        }

        private void Ensure(string label, double fontPx)
        {
            if (positions.ContainsKey(label)) return;
            try
            {
                Render(label, fontPx);
            }
            catch (Exception e)
            {
                capi.Logger.Error("[calendar] Could not render calendar text '{0}': {1}", label, e);
            }
        }

        private void Render(string label, double fontPx)
        {
            CairoFont font = new CairoFont(fontPx / RuntimeEnv.GUIScale, GuiStyle.StandardFontName, InkColor);
            font.WithWeight(Cairo.FontWeight.Bold);

            // Shrink long labels (e.g. "September", or translations) to fit the width.
            double textWidth = font.GetTextExtents(label).Width;
            double maxWidth = Width - 2 * SidePadding;
            if (textWidth > maxWidth)
            {
                font.UnscaledFontsize *= maxWidth / textWidth;
            }

            double textHeight = capi.Gui.Text.GetMultilineTextHeight(font, label, Width);
            var background = new TextBackground
            {
                FillColor = new double[] { 0, 0, 0, 0 },
                VerPadding = Math.Max(0, (int)((Height - textHeight) / 2))
            };

            LoadedTexture text = capi.Gui.TextTexture.GenTextTexture(label, font, Width, Height, background, EnumTextOrientation.Center);
            try
            {
                var location = new AssetLocationAndSource(new AssetLocation("calendar", "generated/text-" + label.ToLowerInvariant()));
                capi.BlockTextureAtlas.AllocateTextureSpace(Width, Height, out _, out TextureAtlasPosition texPos, location);

                LoadedTexture atlas = capi.BlockTextureAtlas.AtlasTextures[texPos.atlasNumber];
                capi.Render.RenderTextureIntoTexture(text, 0, 0, Width, Height, atlas,
                    texPos.x1 * atlas.Width, texPos.y1 * atlas.Height, -1f);
                capi.BlockTextureAtlas.RegenMipMaps(texPos.atlasNumber);

                positions[label] = texPos;
            }
            finally
            {
                text.Dispose();
            }
        }
    }
}
