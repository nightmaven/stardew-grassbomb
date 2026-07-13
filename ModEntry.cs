using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using Microsoft.Xna.Framework.Graphics;
using System.Data.Common;
using System.Runtime.CompilerServices;

namespace GrassBomb
{
    public class ModEntry : Mod
    {
        static string grassBombName = "kinivy_GrassBomb_GrassBomb";
        static string blueGrassBombName = "kinivy_GrassBomb_BlueGrassBomb";

        static string grassBombTexture = "Tilesheets/kinivy_GrassBomb_GrassBomb";
        static string blueGrassBombTexture = "Tilesheets/kinivy_GrassBomb_BlueGrassBomb";


        internal static ModConfig Config;
        
        public override void Entry(IModHelper helper)
        {
            Config = helper.ReadConfig<ModConfig>();
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += onSaveLoaded;
            helper.Events.GameLoop.DayEnding += onDayEnding;
            
            var harmony = new Harmony(this.ModManifest.UniqueID);
            CodePatches.Initialize(Monitor, Config, harmony);
        }

        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            configMenu.Register(
                mod: this.ModManifest,
                reset: () => Config = new ModConfig(),
                save: () => this.Helper.WriteConfig(Config)
            );

            configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Bomb Price",
                tooltip: () => "The price of the bomb at the dwarf's shop.",
                getValue: () => Config.BombPrice,
                setValue: value => Config.BombPrice = value
            );

			configMenu.AddNumberOption(
                mod: this.ModManifest,
                name: () => "Bomb Radius",
                tooltip: () => "Radius of bomb explosion. Effects will be disabled when radius > 10 due to performance.",
                getValue: () => Config.BombRadius,
                setValue: value => Config.BombRadius = value
            );
		}

		private void onSaveLoaded(object? sender, SaveLoadedEventArgs e) {
			foreach(GameLocation loc in Game1.locations){
				loc.modData.RemoveWhere(x => x.Key.Contains("GrassBombExploding"));
			}
		}

		private void onDayEnding(object? sender, DayEndingEventArgs e) {
			foreach(GameLocation loc in Game1.locations){
				loc.modData.RemoveWhere(x => x.Key.Contains("GrassBombExploding"));
			}
		}

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if(e.Name.IsEquivalentTo("Data/Objects"))
            {
                e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, ObjectData>>();
                    dict[grassBombName] = new()
                    {
                        Name = grassBombName,
                        DisplayName = "Grass Bomb",
                        Description = "A bomb that explodes into a field of grass!",
						CanBeGivenAsGift = true,
						CanBeTrashed = true,
                        Type = "Crafting",
                        Category = -8,
                        Price = 50,
                        Edibility = -300,
						SpriteIndex = 0,
                        Texture = grassBombTexture,
                        ContextTags = [
							"color_green",
							"bomb_item"
						]
                    };
                    dict[blueGrassBombName] = new()
                    {
                        Name = blueGrassBombName,
                        DisplayName = "Blue Grass Bomb",
                        Description = "A bomb that explodes into a field of blue grass!",
						CanBeGivenAsGift = true,
						CanBeTrashed = true,
                        Type = "Crafting",
                        Category = -8,
                        Price = 50,
                        Edibility = -300,
						SpriteIndex = 0,
                        Texture = blueGrassBombTexture,
                        ContextTags = [
							"color_blue",
							"bomb_item"
						]
                    };
                });
			} 
            else if (e.Name.IsEquivalentTo(grassBombTexture))
            {
                e.LoadFromModFile<Texture2D>("Assets/grass_bomb.png", AssetLoadPriority.Medium);
            }
            else if (e.Name.IsEquivalentTo(blueGrassBombTexture))
            {
                e.LoadFromModFile<Texture2D>("Assets/blue_grass_bomb.png", AssetLoadPriority.Medium);
            }
			else if (e.Name.IsEquivalentTo("Data/NPCGiftTastes")){
				e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, string>>();
                    dict["Universal_Dislike"] = dict["Universal_Dislike"] + (grassBombName) + (blueGrassBombName);
				});
			}
            else if(e.Name.IsEquivalentTo("Data/CraftingRecipes"))
            {
                e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, string>>();
                    dict[grassBombName] = $"771 100 382 1/Field/{grassBombName}/false/Farming 5/";
                    dict[blueGrassBombName] = $"771 200 Moss 100 MysticSyrup 10 382 1/Field/{blueGrassBombName}/false/null/";
                });
            } else if (e.Name.IsEquivalentTo("Data/Shops")) {
				e.Edit((IAssetData data) => {
                    var dict = data.GetData<Dictionary<string, ShopData>>();
					dict["Dwarf"].Items.Add( new ShopItemData() {
						Id = grassBombName,
						ItemId = grassBombName,
						Price = Config.BombPrice
					});
                    dict["QiGemShop"].Items.Add( new ShopItemData()
                    {
                       Id = blueGrassBombName,
                       ItemId = blueGrassBombName,
                       TradeItemId = "(O)858",
                       TradeItemAmount = Config.BlueBombGemPrice,
                    });	
                    dict["QiGemShop"].Items.Add( new ShopItemData()
                    {
                       Id = blueGrassBombName + "_Recipe",
                       ItemId = blueGrassBombName,
                       TradeItemId = "(O)858",
                       TradeItemAmount = Config.BlueBombRecipeGemPrice,
                       IsRecipe = true,
                       ObjectInternalName = blueGrassBombName
                    });	
				});
			}
        }
    }
}
