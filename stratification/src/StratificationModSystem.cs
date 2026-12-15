using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace bunnystrat.src
{
    public class StratificationModSystem : ModSystem
    {
        public const string ConfigFileName = "bunnystratification.json";

        public static StratificationConfig Config = new StratificationConfig();

        public override void Start(ICoreAPI api)
        {
            base.Start(api);

            LoadConfig(api);

            api.RegisterItemClass("ItemBerrySeeds", typeof(ItemBerrySeeds));
            api.RegisterBlockClass("BlockBerrySeedBed", typeof(BlockBerrySeedBed));
            api.RegisterBlockEntityClass("BerrySeedBed", typeof(BEBerrySeedBed));
        }

        private void LoadConfig(ICoreAPI api)
        {
            try
            {
                StratificationConfig loaded = api.LoadModConfig<StratificationConfig>(ConfigFileName);
                if (loaded == null)
                {
                    loaded = new StratificationConfig();
                }
                Config = loaded;
                // Write it back so new settings from updates show up in the file
                api.StoreModConfig(Config, ConfigFileName);
            }
            catch (Exception e)
            {
                api.Logger.Error("[bunnystrat] Could not read {0}, using defaults: {1}", ConfigFileName, e.Message);
                Config = new StratificationConfig();
            }
        }

        /// <summary>
        /// Temperature (°C) that seeds at this position feel. Uses the climate at the given in-game day
        /// (or now, when totalDays is negative), then adjusts for rooms: an enclosed cellar is pulled
        /// towards CellarTemperature and a greenhouse gets +5°C, like vanilla crops.
        /// </summary>
        public enum RoomKind { Outside, Cellar, Greenhouse }

        /// <summary>
        /// Temperature (°C) that seeds at this position feel. Uses the climate at the given in-game day
        /// (or now, when totalDays is negative), then adjusts for rooms: an enclosed cellar is pulled
        /// towards CellarTemperature and a greenhouse gets +5°C, like vanilla crops.
        /// </summary>
        public static float GetSeedTemperature(ICoreAPI api, BlockPos pos, double totalDays = -1)
        {
            return GetSeedTemperature(api, pos, GetRoomKind(api, pos), totalDays);
        }

        public static float GetSeedTemperature(ICoreAPI api, BlockPos pos, RoomKind roomKind, double totalDays = -1)
        {
            IBlockAccessor ba = api.World.BlockAccessor;
            ClimateCondition cond = totalDays < 0
                ? ba.GetClimateAt(pos, EnumGetClimateMode.NowValues)
                : ba.GetClimateAt(pos, EnumGetClimateMode.ForSuppliedDate_TemperatureOnly, totalDays);

            if (cond == null) return 20f;

            return AdjustForRoom(roomKind, cond.Temperature);
        }

        public static RoomKind GetRoomKind(ICoreAPI api, BlockPos pos)
        {
            // Open to the sky: can't be in a room, skip the (slower) room lookup
            if (api.World.BlockAccessor.GetRainMapHeightAt(pos.X, pos.Z) <= pos.Y) return RoomKind.Outside;

            Room room = api.ModLoader.GetModSystem<RoomRegistry>()?.GetRoomForPosition(pos);
            if (room == null || room.ExitCount != 0) return RoomKind.Outside;

            return room.SkylightCount > room.NonSkylightCount ? RoomKind.Greenhouse : RoomKind.Cellar;
        }

        public static float AdjustForRoom(RoomKind kind, float temperature)
        {
            switch (kind)
            {
                case RoomKind.Greenhouse:
                    return temperature + 5f;
                case RoomKind.Cellar:
                    float insulation = GameMath.Clamp(Config.CellarInsulation, 0f, 1f);
                    return GameMath.Lerp(temperature, Config.CellarTemperature, insulation);
                default:
                    return temperature;
            }
        }

        public static double HoursPerMonth(IWorldAccessor world)
        {
            return world.Calendar.DaysPerMonth * world.Calendar.HoursPerDay;
        }
    }
}
