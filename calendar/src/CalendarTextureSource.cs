using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace calendar.src
{
    /// <summary>
    /// Points the calendar shape's day and month faces at the rendered text for a given date, and the season
    /// overlay at that season's texture (declared on the block as season-X so it is already in the block atlas).
    /// Every other texture (the backing material) comes from the block as usual.
    /// </summary>
    public class CalendarTextureSource : ITexPositionSource
    {
        // Texture codes used by shapes/block/calendar.json
        private const string ShapeDayCode = "30";
        private const string ShapeMonthCode = "calendar-january";
        private const string ShapeSeasonCode = "season-spring";

        private readonly ICoreClientAPI capi;
        private readonly ITexPositionSource blockSource;
        private readonly Block block;
        private readonly CalendarDate date;
        private readonly CalendarTextTextures text;

        public CalendarTextureSource(ICoreClientAPI capi, ITexPositionSource blockSource, Block block, CalendarDate date, CalendarTextTextures text)
        {
            this.capi = capi;
            this.text = text;
            this.blockSource = blockSource;
            this.block = block;
            this.date = date;
        }

        public Size2i AtlasSize => capi.BlockTextureAtlas.Size;

        public TextureAtlasPosition this[string textureCode]
        {
            get
            {
                switch (textureCode)
                {
                    case ShapeDayCode:
                        return text.Get(CalendarTextTextures.DayLabel(date.Day)) ?? blockSource[textureCode];
                    case ShapeMonthCode:
                        return text.Get(CalendarTextTextures.MonthLabel(date.Month)) ?? blockSource[textureCode];
                    case ShapeSeasonCode:
                        if (block.Textures.TryGetValue("season-" + date.Season, out CompositeTexture tex) && tex.Baked != null)
                        {
                            return capi.BlockTextureAtlas.Positions[tex.Baked.TextureSubId];
                        }
                        break;
                }
                return blockSource[textureCode];
            }
        }
    }
}
