using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace bunnystrat.src
{
    /// <summary>
    /// A berry seed sown in the ground. It first needs enough cold time (stratification), then
    /// enough mild time to germinate. A seed that germinates becomes a vanilla berry bush cutting,
    /// which grows into a full bush the normal way. Seed-grown bushes roll their own traits.
    /// </summary>
    public class BEBerrySeedBed : BlockEntity
    {
        const double StepHours = 3;
        const int MaxStepsPerTick = 400;

        /// <summary>0 to 1, how far cold stratification has come.</summary>
        public float ColdProgress;
        /// <summary>0 to 1, how far germination has come once stratified.</summary>
        public float GermProgress;
        /// <summary>Hours spent too warm while still unstratified (used for rotting).</summary>
        public double WarmIdleHours;

        double lastUpdateTotalHours;

        public string BerryType => Block?.Variant["type"];
        public bool Stratified => ColdProgress >= 1f;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);

            if (api.Side == EnumAppSide.Server)
            {
                if (lastUpdateTotalHours <= 0) lastUpdateTotalHours = api.World.Calendar.TotalHours;
                RegisterGameTickListener(OnServerTick, 3300, api.World.Rand.Next(1000));
            }
        }

        public override void OnBlockPlaced(ItemStack byItemStack = null)
        {
            base.OnBlockPlaced(byItemStack);

            lastUpdateTotalHours = Api.World.Calendar.TotalHours;
            if (byItemStack?.Collectible is ItemBerrySeeds seeds)
            {
                ColdProgress = seeds.GetStratificationProgress(Api.World, byItemStack);
            }
            MarkDirty(true);
        }

        void OnServerTick(float dt)
        {
            var world = Api.World;
            var cfg = StratificationModSystem.Config;

            double now = world.Calendar.TotalHours;
            double elapsed = now - lastUpdateTotalHours;
            if (elapsed < StepHours) return;

            // Never catch up more than a year at once (e.g. a chunk left unloaded for ages)
            double oneYear = world.Calendar.DaysPerYear * world.Calendar.HoursPerDay;
            if (elapsed > oneYear)
            {
                lastUpdateTotalHours = now - oneYear;
                elapsed = oneYear;
            }

            double hoursPerMonth = StratificationModSystem.HoursPerMonth(world);
            double coldNeeded = Math.Max(1, cfg.StratificationMonths * hoursPerMonth);
            double germNeeded = Math.Max(1, cfg.GerminationMonths * hoursPerMonth);
            double rotAfter = cfg.UnstratifiedRotMonths * hoursPerMonth;
            double hoursPerDay = world.Calendar.HoursPerDay;

            var roomKind = StratificationModSystem.GetRoomKind(Api, Pos);

            int steps = 0;
            while (elapsed >= StepHours && steps < MaxStepsPerTick)
            {
                steps++;
                elapsed -= StepHours;
                lastUpdateTotalHours += StepHours;

                float temp = StratificationModSystem.GetSeedTemperature(Api, Pos, roomKind, lastUpdateTotalHours / hoursPerDay);

                if (!Stratified)
                {
                    if (temp <= cfg.StratifyBelowTemperature)
                    {
                        ColdProgress = (float)Math.Min(1, ColdProgress + StepHours / coldNeeded);
                    }
                    else
                    {
                        WarmIdleHours += StepHours;
                        if (rotAfter > 0 && WarmIdleHours >= rotAfter)
                        {
                            Die();
                            return;
                        }
                    }
                }
                else if (temp >= cfg.GerminateAboveTemperature && temp <= cfg.GerminateBelowTemperature)
                {
                    GermProgress = (float)Math.Min(1, GermProgress + StepHours / germNeeded);
                    if (GermProgress >= 1)
                    {
                        Germinate();
                        return;
                    }
                }
            }

            MarkDirty(false);
        }

        void Germinate()
        {
            var world = Api.World;

            if (world.Rand.NextDouble() >= StratificationModSystem.Config.GerminationChance)
            {
                Die();
                return;
            }

            Block cutting = world.GetBlock(new AssetLocation("game", "fruitingbushcutting-" + BerryType + "-free"));
            if (cutting == null)
            {
                Api.Logger.Warning("[bunnystrat] No berry bush cutting block found for '{0}', the seed at {1} could not sprout.", BerryType, Pos);
                Die();
                return;
            }

            // The cutting reads its traits from the stack it is "placed" with and hands them to the grown bush
            ItemStack sprout = new ItemStack(cutting);
            sprout.Attributes.SetString("traits", RollTraits(world));

            world.BlockAccessor.SetBlock(cutting.BlockId, Pos, sprout);
        }

        /// <summary>Seeds are genetically mixed, so unlike cuttings each seedling gets its own traits.</summary>
        static string RollTraits(IWorldAccessor world)
        {
            var cfg = StratificationModSystem.Config;
            List<string> traits = new List<string>();

            foreach (string[] pair in FruitingBushState.AllTraits)
            {
                if (pair == null || pair.Length < 2) continue;
                if (world.Rand.NextDouble() >= cfg.TraitChance) continue;

                // Pairs are listed as [bad, good]
                traits.Add(world.Rand.NextDouble() < cfg.GoodTraitChance ? pair[1] : pair[0]);
            }

            return string.Join(",", traits);
        }

        void Die()
        {
            Api.World.BlockAccessor.SetBlock(0, Pos);
        }

        /// <summary>The seed you get back when digging this up, keeping its cold progress.</summary>
        public ItemStack GetSeedStack()
        {
            var world = Api.World;
            if (Stratified)
            {
                Item strat = world.GetItem(new AssetLocation("bunnystrat", "berryseeds-stratified-" + BerryType));
                return strat == null ? null : new ItemStack(strat);
            }

            Item raw = world.GetItem(new AssetLocation("bunnystrat", "berryseeds-raw-" + BerryType));
            if (raw == null) return null;

            ItemStack stack = new ItemStack(raw);
            if (ColdProgress > 0)
            {
                var state = raw.UpdateAndGetTransitionState(world, new DummySlot(stack), EnumTransitionType.Ripen);
                if (state != null)
                {
                    raw.SetTransitionState(stack, EnumTransitionType.Ripen, ColdProgress * state.FreshHours);
                }
            }
            return stack;
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);

            var cfg = StratificationModSystem.Config;
            float temp = StratificationModSystem.GetSeedTemperature(Api, Pos);

            if (!Stratified)
            {
                dsc.AppendLine(Lang.Get("bunnystrat:seedbed-stratifying", (int)Math.Round(ColdProgress * 100)));
                dsc.AppendLine(temp <= cfg.StratifyBelowTemperature
                    ? Lang.Get("bunnystrat:seedbed-cold-enough")
                    : Lang.Get("bunnystrat:seedbed-too-warm", cfg.StratifyBelowTemperature));
            }
            else
            {
                dsc.AppendLine(Lang.Get("bunnystrat:seedbed-germinating", (int)Math.Round(GermProgress * 100)));
                if (temp < cfg.GerminateAboveTemperature)
                {
                    dsc.AppendLine(Lang.Get("bunnystrat:seedbed-too-cold-to-sprout", cfg.GerminateAboveTemperature));
                }
                else if (temp > cfg.GerminateBelowTemperature)
                {
                    dsc.AppendLine(Lang.Get("bunnystrat:seedbed-too-hot-to-sprout", cfg.GerminateBelowTemperature));
                }
            }
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            tree.SetFloat("coldProgress", ColdProgress);
            tree.SetFloat("germProgress", GermProgress);
            tree.SetDouble("warmIdleHours", WarmIdleHours);
            tree.SetDouble("lastUpdateTotalHours", lastUpdateTotalHours);
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
        {
            base.FromTreeAttributes(tree, worldAccessForResolve);
            ColdProgress = tree.GetFloat("coldProgress");
            GermProgress = tree.GetFloat("germProgress");
            WarmIdleHours = tree.GetDouble("warmIdleHours");
            lastUpdateTotalHours = tree.GetDouble("lastUpdateTotalHours");
        }
    }
}
