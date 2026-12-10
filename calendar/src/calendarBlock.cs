
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace calendar.src
{
    public class Ticking : ModSystem
    {
        public override void Start(ICoreAPI api)
        {
            base.Start(api);
            api.RegisterBlockEntityClass("BlockCalendar", typeof(CalendarBlockEntity));
        }
    }

    public class CalendarBlockEntity : BlockEntity
    {
        private int timer;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            // Only the server swaps the block; clients get the change through normal block sync.
            if (api.Side == EnumAppSide.Server)
            {
                RegisterGameTickListener(OnTick, 30000);
            }
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            dsc.AppendLine(Lang.Get("calendar:" + Block.FirstCodePart(1)) + " " + Block.FirstCodePart(2));
        }

        public override void OnBlockPlaced(ItemStack byItemStack = null)
        {
            base.OnBlockPlaced(byItemStack);
            UpdateCalendar();
        }

        public void OnTick(float dt)
        {
            UpdateCalendar();
        }

        private void UpdateCalendar()
        {
            if (Api == null || Api.Side != EnumAppSide.Server) return;

            IGameCalendar calendar = Api.World.Calendar;
            EnumSeason season = calendar.GetSeason(Pos); // used for the seasonal overlay
            int dayofmonth = (calendar.DayOfYear % calendar.DaysPerMonth) + 1;
            string month = calendar.MonthName.ToString();
            int.TryParse(Block.FirstCodePart(2), out int shownDay);

            if (Block.FirstCodePart(1) == month && shownDay == dayofmonth) return;

            string material = Block.FirstCodePart(3);
            string orientation = Block.FirstCodePart(5);
            if (orientation == null) // blocks from before the material/season properties existed
            {
                material = "linen";
                orientation = Block.FirstCodePart(4) ?? Block.FirstCodePart(3);
            }

            Block block = Api.World.GetBlock(new AssetLocation("calendar:calendar-" + month + "-" + dayofmonth + "-" + material + "-" + season.ToString() + "-" + orientation));
            if (block == null) return;
            Api.World.BlockAccessor.ExchangeBlock(block.BlockId, Pos);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            tree.SetInt("timer", timer);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            timer = tree.GetInt("timer");
        }
    }
}
