# Bunny's Stratification

Grow Vintage Story's berry bushes (1.22+) from seed. Like real temperate berries, the seeds won't sprout until they've been through a cold spell. That's cold stratification.

## How it works

1. **Get seeds.** In the crafting grid, a knife plus 4 berries of one kind gives 2 seeds of that kind. This works for all ten bushes: beautyberry, blackberry, blueberry, cloudberry, cranberry, black/red/white currant, raspberry and strawberry.
2. **Stratify them.** Fresh seeds need about **1.5 months at 5°C or colder**. You can get there three ways:
   - **Sow them before winter.** Right-click the top of any soil block. The seed sits in the ground, counts cold time over winter, and sprouts in spring.
   - **Keep them in a cellar.** In an enclosed, roofed room, the temperature is pulled most of the way toward 4°C. With the defaults, a cellar is cold enough whenever it's below about 10°C outside, so seeds there stratify through spring, autumn and winter, not just in deep cold.
   - **Carry them, or store them somewhere cold.** Seeds in your inventory, in a container, or dropped on the ground stratify whenever it's cold where they are.
   
   The seed tooltip shows progress and says whether it's cold enough where the seeds are right now. Finished seeds turn into *Stratified ... seeds*.
3. **Germination.** Sown, stratified seeds need about half a month at 4 to 30°C to germinate. 75% of them sprout. The rest fail and disappear.
4. **Growing.** A sprouted seed becomes a vanilla berry bush cutting and grows into a full bush the normal way. Bushes from cuttings are clones, but **each seed-grown bush gets its own random traits**: per trait pair there's a 30% chance it gets one, split evenly between good and bad. That gives you a reason to breed from seed and keep the good ones.

Looking at sown seeds shows their stratification and germination progress. Breaking them gives the seed back with its progress kept. Sown seeds that never get cold enough rot after 12 months.

## Config

`ModConfig/bunnystratification.json` is created on first run. Durations are in in-game months:

| Setting | Default | What it does |
|---|---|---|
| StratifyBelowTemperature | 5 | Seeds stratify at or below this °C |
| StratificationMonths | 1.5 | Cold time needed |
| CellarTemperature | 4 | °C that an enclosed cellar pulls toward |
| CellarInsulation | 0.85 | 0 = a cellar is the same as outside, 1 = it always sits at CellarTemperature |
| GerminateAboveTemperature / GerminateBelowTemperature | 4 / 30 | Temperature window for sprouting |
| GerminationMonths | 0.5 | Warm time needed to sprout after stratification |
| GerminationChance | 0.75 | Share of stratified seeds that sprout |
| UnstratifiedRotMonths | 12 | Sown seeds that never get cold rot after this long (0 = never) |
| TraitChance / GoodTraitChance | 0.3 / 0.5 | Trait rolls for seed-grown bushes |

Greenhouses add +5°C, like they do for vanilla crops.

## Notes

- This is a source mod like the others in this repo: zip `modinfo.json`, `modicon.png`, `src/` and `assets/` and the game compiles the `.cs` files on load.
- Sprouts become `game:fruitingbushcutting-{type}-free`, so the mod depends on 1.22's berry bush overhaul.
