using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;    
using StardewValley.Buildings;
using StardewValley.GameData.Buildings;
using StardewValley.GameData.Crops;
using StardewValley.GameData.LocationContexts;
using StardewValley.TerrainFeatures;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Objects;
using GenericModConfigMenu;

namespace MoreClocks
{
    /// <summary>The mod entry point.</summary>
    public class ModEntry : Mod
    {
        /*********
        ** Fields
        *********/
        private Texture2D iridiumClockTexture;
        private Texture2D radioactiveClockTexture;
        private bool isIridiumClockTriggered = false;
        private bool isRadioactiveClockTriggered = false;
        private bool isPlantAnySeason = false;
        private bool isGoldClockBuilt = false;
        private int moneyAtEndOfDay = 0;
        private Random randomvalue;
        private readonly float EPSILON = 0.01f;
        private List<string> machineNames;
        private float machineTime = 100f;
        private ModConfig Config;

        /*********
        ** Accessors
        *********/
        public static Mod Instance;
        

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {
            this.Config = helper.ReadConfig<ModConfig>();

            helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
            helper.Events.World.BuildingListChanged += this.OnBuildingListChanged;
            helper.Events.GameLoop.DayStarted += this.OnDayStarted;
            helper.Events.GameLoop.DayEnding += this.OnDayEnding;
            helper.Events.GameLoop.Saving += this.OnSaving;
            helper.Events.Content.AssetRequested += this.OnAssetRequested;

            try
            {
                this.iridiumClockTexture = this.Helper.ModContent.Load<Texture2D>($"assets/{this.Config.IridiumClockCustomTexture}.png");
            }
            catch
            {
                this.iridiumClockTexture = this.Helper.ModContent.Load<Texture2D>("assets/IridiumClock.png");
            }
            try
            {
                this.radioactiveClockTexture = this.Helper.ModContent.Load<Texture2D>($"assets/{this.Config.RadioactiveClockCustomTexture}.png");
            }
            catch
            {
                this.radioactiveClockTexture = this.Helper.ModContent.Load<Texture2D>("assets/RadioactiveClock.png");
            }
            this.randomvalue = new Random();
            this.machineNames = new List<string> {
                "Bee House", "Cask", "Charcoal Kiln", "Cheese Press", "Crystalarium",
                "Furnace", "Incubator", "Keg", "Lightning Rod", "Loom", "Mayonnaise Machine", "Oil Maker",
                "Preserves Jar", "Recycling Machine", "Seed Maker", "Slime Egg-Press", "Slime Incubator",
                "Tapper", "Worm Bin"};

            this.machineTime = this.machineTime - this.Config.MachineSpeedUpSpeedValue;
        }

        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            // get Generic Mod Config Menu's API (if it's installed)
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            // register mod
            configMenu.Register(
                mod: this.ModManifest,
                reset: () => this.Config = new ModConfig(),
                save: () => this.Helper.WriteConfig(this.Config)
            );

            configMenu.SetTitleScreenOnlyForNextOptions(mod: this.ModManifest, true);

            // add General Section Title
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "General Options"
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Notifications.",
                tooltip: () => "Enable the notifications if any Clock effect occured overnight.",
                getValue: () => this.Config.clockNotificationsEnabled,
                setValue: value => this.Config.clockNotificationsEnabled = value
            );

            // add Gold Clock Section Title
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Gold Clock Options"
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Profit Margin.",
                tooltip: () => "Enable the Profit Margin effect.",
                getValue: () => this.Config.ProfitMarginEnabled,
                setValue: value => this.Config.ProfitMarginEnabled = value
            );
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Profit Margin Value.",
                tooltip: () => "Percentage of Profit Margin: 0.25 means 25% more profits, 1 means 100% more(double) profits",
                getValue: () => this.Config.ProfitMarginValue,
                setValue: value => this.Config.ProfitMarginValue = value,
                min: 0f,
                max: 1f,
                interval: 0.25f
            );

            // add Iridium Clock Section Title
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Iridium Clock Options"
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Plant Any Season.",
                tooltip: () => "Enable the Plant Any Season effect.",
                getValue: () => this.Config.PlantAnySeasonEnabled,
                setValue: value => this.Config.PlantAnySeasonEnabled = value
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Machine Speed Up.",
                tooltip: () => "Enable the Machine Speed Up effect.",
                getValue: () => this.Config.MachineSpeedUpEnabled,
                setValue: value => this.Config.MachineSpeedUpEnabled = value
            );
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Machine Speed Up chance.",
                tooltip: () => "Percentage that the Machine Speed Up will trigger overnight. From 0% to 100%.",
                getValue: () => this.Config.MachineSpeedUpChanceValue,
                setValue: value => this.Config.MachineSpeedUpChanceValue = value,
                min: 0,
                max: 100,
                interval: 1
            );
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Machine Speed Up value.",
                tooltip: () => "The value of the Machine Speed Up effect. From 0% to 100%.",
                getValue: () => this.Config.MachineSpeedUpSpeedValue,
                setValue: value => this.Config.MachineSpeedUpSpeedValue = value,
                min: 0,
                max: 100,
                interval: 1
            );

            // add Radioactive Clock Section Title
            configMenu.AddSectionTitle(
                mod: this.ModManifest,
                text: () => "Radioactive Clock Options"
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Crop Grow overnight.",
                tooltip: () => "Enable the Crop Grow effect.",
                getValue: () => this.Config.CropGrowEnabled,
                setValue: value => this.Config.CropGrowEnabled = value
            );
            configMenu.AddTextOption(
                mod: this.ModManifest,
                name: () => "Crop Grow Method.",
                tooltip: () => "Set the Crop Grow method. Completely means crop will become fully grown (ready to harvest) and Sequentially means crop will enter its next growth stage instead.",
                getValue: () => this.Config.CropGrowMethod,
                setValue: value => this.Config.CropGrowMethod = value,
                allowedValues: new string[] { "Completely", "Sequentially" }
            );
            configMenu.AddTextOption(
                mod: this.ModManifest,
                name: () => "Crop Grow Area.",
                tooltip: () => "Set the Crop Grow effect to be trigger for each crop individualy or for all the crops on the farm.",
                getValue: () => this.Config.CropGrowArea,
                setValue: value => this.Config.CropGrowArea = value,
                allowedValues: new string[] { "Individual", "Farm" }
            );
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Crop Grow overnight chance.",
                tooltip: () => "Percentage that the Crop Grow will trigger overnight. From 0% to 100%.",
                getValue: () => this.Config.CropGrowChanceValue,
                setValue: value => this.Config.CropGrowChanceValue = value,
                min: 0,
                max: 100,
                interval: 1
            );
            configMenu.AddBoolOption(
                mod: this.ModManifest,
                name: () => "Mutate to Giant Crop.",
                tooltip: () => "Enable the Crop Mutate to Giant Crop effect.",
                getValue: () => this.Config.CropMutateToGiantEnabled,
                setValue: value => this.Config.CropMutateToGiantEnabled = value
            );
            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Mutate to Giant Crop chance.",
                tooltip: () => "Percentage that the Crop Mutate to Giant Crop will trigger overnight. From 0% to 100%.",
                getValue: () => this.Config.CropMutateToGiantChanceValue,
                setValue: value => this.Config.CropMutateToGiantChanceValue = value,
                min: 0,
                max: 100,
                interval: 1
            );
        }

        /*********
        ** Private methods
        *********/

        /// <summary>Raised when an asset is requested by the game.</summary>
        private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Buildings"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, BuildingData>().Data;

                    data["Iridium Clock"] = new BuildingData
                    {
                        Name = "Iridium Clock",
                        Description = "All seeds are plantable regardless of the season. Chance to Speed Up machines overnight.",
                        BuildingType = typeof(Building).FullName,
                        Builder = "Wizard",
                        BuildCost = 10000000,
                        BuildDays = 0,
                        Size = new Point(3, 2),
                        BuildMaterials = new List<BuildingMaterial>
                        {
                            new BuildingMaterial { ItemId = "(O)337", Amount = 100 }
                        },
                        Texture = "Buildings\\Iridium Clock"
                    };

                    data["Radioactive Clock"] = new BuildingData
                    {
                        Name = "Radioactive Clock",
                        Description = "Crops have a chance to fully grow overnight. Giant Crops spawn more often.",
                        BuildingType = typeof(Building).FullName,
                        Builder = "Wizard",
                        BuildCost = 10000000,
                        BuildDays = 0,
                        Size = new Point(3, 2),
                        BuildMaterials = new List<BuildingMaterial>
                        {
                            new BuildingMaterial { ItemId = "(O)910", Amount = 100 }
                        },
                        Texture = "Buildings\\Radioactive Clock"
                    };
                });
            }

            // In SDV 1.6, IsGreenhouse is read-only. Instead, we edit the Farm's location context
            // to allow planting seeds regardless of season when the Iridium Clock is built.
            if (e.NameWithoutLocale.IsEquivalentTo("Data/LocationContexts") && this.isPlantAnySeason)
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, LocationContextData>().Data;
                    if (data.TryGetValue("Farm", out var farmContext))
                    {
                        farmContext.SeasonOverride = StardewValley.Season.Spring;
                    }
                });
            }

            // Also modify crop data to allow planting all crops in any season when Iridium Clock is active
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Crops") && this.isPlantAnySeason)
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, CropData>().Data;
                    foreach (var crop in data.Values)
                    {
                        if (crop.Seasons != null)
                        {
                            // Add all seasons to allow planting anytime
                            if (!crop.Seasons.Contains(Season.Spring))
                                crop.Seasons.Add(Season.Spring);
                            if (!crop.Seasons.Contains(Season.Summer))
                                crop.Seasons.Add(Season.Summer);
                            if (!crop.Seasons.Contains(Season.Fall))
                                crop.Seasons.Add(Season.Fall);
                            if (!crop.Seasons.Contains(Season.Winter))
                                crop.Seasons.Add(Season.Winter);
                        }
                    }
                });
            }

            if (e.NameWithoutLocale.IsEquivalentTo("Buildings/Iridium Clock"))
            {
                e.LoadFromModFile<Texture2D>("assets/IridiumClock.png", AssetLoadPriority.Medium);
            }
            if (e.NameWithoutLocale.IsEquivalentTo("Buildings/Radioactive Clock"))
            {
                e.LoadFromModFile<Texture2D>("assets/RadioactiveClock.png", AssetLoadPriority.Medium);
            }
        }

        /// <summary>The method called after a new day starts.</summary>
        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            Farm farm = Game1.RequireLocation<Farm>("Farm");
            this.isGoldClockBuilt = false;
            
            foreach (Building building in farm.buildings)
            {
                if (building.buildingType.Value == "Gold Clock")
                {
                    this.isGoldClockBuilt = true;
                }
                if (building.buildingType.Value == "Iridium Clock")
                {
                    if (this.Config.PlantAnySeasonEnabled)
                    {
                        this.isPlantAnySeason = true;
                        // Always invalidate caches on new days to handle season transitions
                        this.Helper.GameContent.InvalidateCache("Data/LocationContexts");
                        this.Helper.GameContent.InvalidateCache("Data/Crops");
                    }
                }
                if (building.buildingType.Value == "Radioactive Clock")
                {
                }
            }
            if (this.isIridiumClockTriggered)
            {
                if (this.Config.clockNotificationsEnabled)
                {
                    Game1.hudMessages.Add(new HUDMessage("Iridium Clock has speed up the machines overnight"));
                }
                this.isIridiumClockTriggered = false;
            }
            if (this.isRadioactiveClockTriggered)
            {
                if (this.Config.clockNotificationsEnabled)
                {
                    Game1.hudMessages.Add(new HUDMessage("Radioactive Clock has mutated some crops overnight"));
                }
                this.isRadioactiveClockTriggered = false;
            }
        }

        // Triggers when a building is added/removed on the farm
        private void OnBuildingListChanged(object sender, BuildingListChangedEventArgs e)
        {
            foreach (Building building in e.Added)
            {
                if (building.buildingType.Value == "Gold Clock")
                {
                    this.isGoldClockBuilt = true;
                }
                if (building.buildingType.Value == "Iridium Clock")
                {
                    if (this.Config.PlantAnySeasonEnabled)
                    {
                        this.isPlantAnySeason = true;
                        this.Helper.GameContent.InvalidateCache("Data/LocationContexts");
                        this.Helper.GameContent.InvalidateCache("Data/Crops");
                    }
                }
            }
            foreach (Building building in e.Removed)
            {
                if (building.buildingType.Value == "Gold Clock")
                {
                    this.isGoldClockBuilt = false;
                }
                if (building.buildingType.Value == "Iridium Clock")
                {
                    if (this.isPlantAnySeason)
                    {
                        this.isPlantAnySeason = false;
                        // Invalidate both caches to restore seasonal restrictions
                        this.Helper.GameContent.InvalidateCache("Data/LocationContexts");
                        this.Helper.GameContent.InvalidateCache("Data/Crops");
                    }
                }
            }
        }

        /// <summary>Raised before the game ends the current day.</summary>
        private void OnDayEnding(object sender, DayEndingEventArgs e)
        {
            // Check if Iridium Clock is built
            Farm farm = Game1.RequireLocation<Farm>("Farm");
            bool isIridiumClockBuilt = false;
            foreach (Building b in farm.buildings)
            {
                if (b.buildingType.Value == "Iridium Clock")
                {
                    isIridiumClockBuilt = true;
                    break;
                }
            }
            if (isIridiumClockBuilt)
            {
                if (this.Config.MachineSpeedUpEnabled)
                {
                    var chanceToSpeedUpMachines = this.randomvalue.Next(0, 100);
                    if (chanceToSpeedUpMachines < this.Config.MachineSpeedUpChanceValue)
                    {
                        SpeedUpAllMachines();
                        this.isIridiumClockTriggered = true;
                    }
                } 
            }
            // Check if Radioactive Clock is built
            bool isRadioactiveClockBuilt = false;
            foreach (Building b in farm.buildings)
            {
                if (b.buildingType.Value == "Radioactive Clock")
                {
                    isRadioactiveClockBuilt = true;
                    break;
                }
            }
            if (isRadioactiveClockBuilt)
            {
                GameLocation location = farm;
                if (this.Config.CropGrowEnabled)
                {
                    // Triggers for each crop individually
                    if (this.Config.CropGrowArea == "Individual")
                    {
                        foreach (var pair in location.terrainFeatures.Pairs)
                        {
                            if (pair.Value is HoeDirt dirt)
                            {
                                if (dirt.crop != null && !dirt.crop.dead.Value && (int)dirt.state.Value == HoeDirt.watered)
                                {
                                    var randomChance = this.randomvalue.Next(0, 100);
                                    if (randomChance < this.Config.CropGrowChanceValue)
                                    {
                                        if ((int)dirt.crop.currentPhase.Value != dirt.crop.phaseDays.Count - 1)
                                        {
                                            if (this.Config.CropGrowMethod == "Completely")
                                            {
                                                dirt.crop.growCompletely();
                                            }
                                            if (this.Config.CropGrowMethod == "Sequentially")
                                            {
                                                // Advance to next growth phase
                                                var phases = dirt.crop.phaseDays;
                                                if ((int)dirt.crop.currentPhase.Value < phases.Count - 1)
                                                {
                                                    dirt.crop.currentPhase.Value += 1;
                                                }
                                            }
                                            this.isRadioactiveClockTriggered = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    // Triggers for all crops on the farm
                    if (this.Config.CropGrowArea == "Farm")
                    {
                        var randomChance = this.randomvalue.Next(0, 100);
                        if (randomChance < this.Config.CropGrowChanceValue)
                        {
                            foreach (var pair in location.terrainFeatures.Pairs)
                            {
                                if (pair.Value is HoeDirt dirt)
                                {
                                    if (dirt.crop != null && !dirt.crop.dead.Value && (int)dirt.state.Value == HoeDirt.watered)
                                    {
                                        if ((int)dirt.crop.currentPhase.Value != dirt.crop.phaseDays.Count - 1)
                                        {
                                            if (this.Config.CropGrowMethod == "Completely")
                                            {
                                                dirt.crop.growCompletely();
                                            }
                                            if (this.Config.CropGrowMethod == "Sequentially")
                                            {
                                                // Advance to next growth phase
                                                var phases = dirt.crop.phaseDays;
                                                if ((int)dirt.crop.currentPhase.Value < phases.Count - 1)
                                                {
                                                    dirt.crop.currentPhase.Value += 1;
                                                }
                                            }
                                            this.isRadioactiveClockTriggered = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                if (this.Config.CropMutateToGiantEnabled)
                {
                    var chanceToTurnIntoGiantCrop = this.randomvalue.Next(0, 100);
                    if (chanceToTurnIntoGiantCrop < this.Config.CropMutateToGiantChanceValue)
                    {
                        MutateCrops(this.Config.CropMutateToGiantChanceValue, location);
                        this.isRadioactiveClockTriggered = true;
                    }
                }
            }
            
            // Capture current money before shipping calculations
            this.moneyAtEndOfDay = Game1.player.Money;
        }

        private void OnSaving(object sender, SavingEventArgs args)
        {
            // Apply profit margin bonus if Gold Clock is built
            if (this.isGoldClockBuilt && this.Config.ProfitMarginEnabled)
            {
                int currentMoney = Game1.player.Money;
                int shippedAmount = currentMoney - this.moneyAtEndOfDay;
                
                if (shippedAmount > 0)
                {
                    // Apply profit margin to the shipped amount only
                    int bonus = (int)(shippedAmount * this.Config.ProfitMarginValue);
                    Game1.player.Money += bonus;
                }
            }
        }

        // Checks if the crops are fully grown and can become a Giant Crop
        private void MutateCrops(int chance, GameLocation environment)
        {
            foreach (Tuple<Vector2, Crop> tuple in this.GetValidCrops(environment))
            {
                int xTile = (int)tuple.Item1.X;
                int yTile = (int)tuple.Item1.Y;

                Crop crop = tuple.Item2;

                double rand = new Random((int)Game1.uniqueIDForThisGame + (int)Game1.stats.DaysPlayed + xTile * 2000 +
                                      yTile).NextDouble();

                bool okCrop = true;
                if ((int)crop.currentPhase.Value == crop.phaseDays.Count - 1 &&
                    (crop.indexOfHarvest.Value == "262" || crop.indexOfHarvest.Value == "254" || crop.indexOfHarvest.Value == "268") &&
                    rand < (chance / 100.0))
                {
                    for (int index1 = xTile - 1; index1 <= xTile + 1; ++index1)
                    {
                        for (int index2 = yTile - 1; index2 <= yTile + 1; ++index2)
                        {
                            Vector2 key = new Vector2(index1, index2);
                            if (!environment.terrainFeatures.ContainsKey(key) ||
                                !(environment.terrainFeatures[key] is HoeDirt hd) ||
                                hd.crop == null ||
                                hd.crop.indexOfHarvest.Value != crop.indexOfHarvest.Value)
                            {
                                okCrop = false;
                                break;
                            }
                        }

                        if (!okCrop)
                            break;
                    }

                    if (!okCrop)
                        continue;

                    for (int index1 = xTile - 1; index1 <= xTile + 1; ++index1)
                        for (int index2 = yTile - 1; index2 <= yTile + 1; ++index2)
                        {
                            var index3 = new Vector2(index1, index2);
                            (environment.terrainFeatures[index3] as HoeDirt).crop = null;
                        }
                    (environment as Farm).resourceClumps.Add(new GiantCrop(crop.indexOfHarvest.Value,
                        new Vector2(xTile - 1, yTile - 1)));
                }
            }
        }

        // Gets the list of valid crops on the farm
        private List<Tuple<Vector2, Crop>> GetValidCrops(GameLocation environment)
        {
            List<Tuple<Vector2, Crop>> validCrops = new List<Tuple<Vector2, Crop>>();
            foreach (var pair in environment.terrainFeatures.Pairs)
            {
                if (pair.Value is HoeDirt dirt)
                {
                    var tile = pair.Key;
                    var crop = dirt.crop;
                    if (crop != null && !crop.dead.Value && (int)dirt.state.Value == HoeDirt.watered)
                    {
                        validCrops.Add(Tuple.Create(tile, dirt.crop));
                    }
                }
            }
            return validCrops;
        }

        // Sweep through all the machines in the world and speeds them up.
        private void SpeedUpAllMachines()
        {
            foreach (string name in this.machineNames)
            {
                // In SDV 1.6, Game1.locations already includes building interiors
                foreach (GameLocation loc in Game1.locations)
                {
                    Func<KeyValuePair<Vector2, StardewValley.Object>, bool> matchingName = p => p.Value.Name == name;
                    foreach (KeyValuePair<Vector2, StardewValley.Object> pair in loc.objects.Pairs)
                    {
                        if (matchingName(pair))
                        {
                            var obj = pair.Value;
                            if (obj.MinutesUntilReady is <= 0 or 999999 || obj.Name == "Stone")
                                continue;
                            SpeedUpMachine(obj);
                        }
                    }
                }
            }
        }

        // Speeds up the machine.
        private void SpeedUpMachine(StardewValley.Object obj)
        {
            if (obj is Cask c && c.heldObject != null)
            {
                float agingRate = 1f;
                // In SDV 1.6, use ItemId (string) instead of ParentSheetIndex (int)
                string itemId = c.heldObject.Value.ItemId;
                switch (itemId)
                {
                    case "426":
                        agingRate = 4f;
                        break;
                    case "424":
                        agingRate = 4f;
                        break;
                    case "459":
                        agingRate = 2f;
                        break;
                    case "303":
                        agingRate = 1.66f;
                        break;
                    case "346":
                        agingRate = 2f;
                        break;
                }
                // Configure casks
                if (Math.Abs(this.machineTime - 100f) > EPSILON && (int)Math.Round((float)c.agingRate.Value * 1000) % 10 != 1)
                {
                    c.agingRate.Value = agingRate * 100 / this.machineTime;
                    c.agingRate.Value = (float)Math.Round((float)c.agingRate.Value, 2);
                    c.agingRate.Value += 0.001f;
                }
            }
            else if (obj.MinutesUntilReady > 0)
            {
                // Configure all machines other than casks
                if (Math.Abs(this.machineTime - 100f) > EPSILON)
                {
                    int current = obj.MinutesUntilReady;
                    int updated = Math.Max((int)(current * this.machineTime / 100 / 10) * 10 - 2, 8);
                    obj.MinutesUntilReady = updated;
                }
            }
        }
    }
}