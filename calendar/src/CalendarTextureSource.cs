using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace calendar.src
{
    /// <summary>
    /// Points the calendar shape's day, month and season faces at the textures for a given date.
    /// Every other texture (the backing material) comes from the block as usual.
    /// The date textures are declared on the block (day-N, month-X, season-X) so they are already in the block atlas.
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

        public CalendarTextureSource(ICoreClientAPI capi, ITexPositionSource blockSource, Block block, CalendarDate date)
        {
            this.capi = capi;
            this.blockSource = blockSource;
            this.block = block;
            this.date = date;
        }

        public Size2i AtlasSize => capi.BlockTextureAtlas.Size;

        public TextureAtlasPosition this[string textureCode]
        {
            get
            {
                string mapped = textureCode switch
                {
                    ShapeDayCode => "day-" + date.Day,
                    ShapeMonthCode => "month-" + date.Month,
                    ShapeSeasonCode => "season-" + date.Season,
                    _ => null
                };

                if (mapped != null && block.Textures.TryGetValue(mapped, out CompositeTexture tex) && tex.Baked != null)
                {
                    return capi.BlockTextureAtlas.Positions[tex.Baked.TextureSubId];
                }
                return blockSource[textureCode];
            }
        }
    }
}
