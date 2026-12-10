using System.Collections.Concurrent;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace calendar.src
{
    /// <summary>
    /// Registers the calendar block entity, keeps placed calendars showing today's date on the client,
    /// and migrates calendars and calendar item stacks from the old one-variant-per-day format.
    /// </summary>
    public class CalendarModSystem : ModSystem
    {
        // Client side state
        private ICoreClientAPI capi;
        private CalendarTextTextures textTextures;
        private readonly HashSet<BlockEntityCalendar> loadedCalendars = new HashSet<BlockEntityCalendar>();
        private readonly ConcurrentDictionary<string, MeshData> meshCache = new ConcurrentDictionary<string, MeshData>();
        private readonly ConcurrentDictionary<string, Shape> shapeCache = new ConcurrentDictionary<string, Shape>();
        private long shownDateStamp = -1;

        public override void Start(ICoreAPI api)
        {
            base.Start(api);
            // "BlockCalendar" is the class name stored in existing worlds, so it has to stay the same.
            api.RegisterBlockEntityClass("BlockCalendar", typeof(BlockEntityCalendar));
        }

        public override void StartClientSide(ICoreClientAPI api)
        {
            capi = api;
            textTextures = new CalendarTextTextures(api);
            // One cheap listener for all calendars: when the in-game day changes, redraw them.
            api.Event.RegisterGameTickListener(OnClientTick, 2000);
            // A rebuilt block atlas loses the rendered text, so render it again and redraw.
            api.Event.ReloadTextures += () =>
            {
                textTextures.Clear();
                meshCache.Clear();
                shownDateStamp = -1;
            };
        }

        public override void StartServerSide(ICoreServerAPI api)
        {
            api.Event.PlayerJoin += player => LegacyCalendar.MigratePlayerInventory(api, player);
        }

        internal void Track(BlockEntityCalendar be) => loadedCalendars.Add(be);

        internal void Untrack(BlockEntityCalendar be) => loadedCalendars.Remove(be);

        private void OnClientTick(float dt)
        {
            IGameCalendar calendar = capi.World.Calendar;
            if (calendar == null) return;

            long stamp = (long)calendar.Year * 10000 + calendar.DayOfYear;
            if (stamp == shownDateStamp) return;
            shownDateStamp = stamp;

            // Month and day text is the same everywhere; only the season overlay depends on position.
            textTextures.EnsureDate(CalendarDate.Now(capi.World, capi.World.Player?.Entity?.Pos.AsBlockPos ?? new BlockPos(0, 0, 0)));

            foreach (BlockEntityCalendar be in loadedCalendars)
            {
                be.MarkDirty(true);
            }
        }

        /// <summary>
        /// Builds (or reuses) the calendar mesh for the given date. Runs on the tesselation thread.
        /// </summary>
        /// <summary>Renders the text for a date if needed. Main thread only.</summary>
        internal void EnsureText(CalendarDate date) => textTextures.EnsureDate(date);

        /// <summary>Whether the text for a date has been rendered, so a mesh can be built for it.</summary>
        internal bool HasText(CalendarDate date) => textTextures.HasDate(date);

        internal MeshData GetOrCreateMesh(ITesselatorAPI tesselator, Block block, CalendarDate date)
        {
            string key = block.Code.ToShortString() + "|" + date.Key;
            return meshCache.GetOrAdd(key, _ =>
            {
                Shape shape = GetShape(block);
                if (shape == null) return null;

                var texSource = new CalendarTextureSource(capi, tesselator.GetTextureSource(block), block, date, textTextures);
                CompositeShape cshape = block.Shape;
                tesselator.TesselateShape("calendar", shape, out MeshData mesh, texSource,
                    new Vec3f(cshape.rotateX, cshape.rotateY, cshape.rotateZ));
                return mesh;
            });
        }

        private Shape GetShape(Block block)
        {
            AssetLocation loc = block.Shape.Base.Clone().WithPathPrefixOnce("shapes/").WithPathAppendixOnce(".json");
            return shapeCache.GetOrAdd(loc.ToShortString(), _ =>
            {
                Shape shape = Shape.TryGet(capi, loc);
                if (shape == null) return null;
                // The rendered text textures are sized to the text areas, so map each text face to the whole texture.
                foreach (string name in new[] { "top_text", "bottom_text" })
                {
                    ShapeElementFace face = shape.GetElementByName(name)?.FacesResolved?[BlockFacing.SOUTH.Index];
                    if (face != null) face.Uv = new float[] { 0, 0, 16, 16 };
                }
                return shape;
            });
        }

        public override void Dispose()
        {
            loadedCalendars.Clear();
            meshCache.Clear();
            shapeCache.Clear();
        }
    }
}
