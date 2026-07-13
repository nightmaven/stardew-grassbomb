using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using Microsoft.Xna.Framework.Graphics;

namespace GrassBomb
{
    public class ModEntry : Mod
    {
        static string grassBombName = "kinivy_GrassBomb_GrassBomb";
        static string grassBombTexture = "Tilesheets/kinivy_GrassBomb_GrassBomb";

        internal static ModConfig Config;
        
        public override void Entry(IModHelper helper)
        {
            Config = helper.ReadConfig<ModConfig>();
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += onSaveLoaded;
            helper.Events.GameLoop.DayEnding += onDayEnding;
            helper.Events.Player.Warped += onWarped;
            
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

		private void onWarped(object? sender, WarpedEventArgs e) {
			foreach(GameLocation loc in Game1.locations){
				loc.modData.RemoveWhere(x => x.Key.Contains("GrassBombExploding") && loc.farmers.Count == 0);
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
                });
			} 
            else if (e.Name.IsEquivalentTo(grassBombTexture))
            {
                e.LoadFromModFile<Texture2D>("Assets/grass_bomb.png", AssetLoadPriority.Medium);
            }
			else if (e.Name.IsEquivalentTo("Data/NPCGiftTastes")){
				e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, string>>();
                    dict["Universal_Dislike"] = dict["Universal_Dislike"] + (grassBombName);
				});
			}
            else if(e.Name.IsEquivalentTo("Data/CraftingRecipes"))
            {
                e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, string>>();
                    dict["grassBomb"] = $"771 210 382 1/Home/{grassBombName}/false/Farming 5/";
                });
            } else if (e.Name.IsEquivalentTo("Data/Shops")) {
				e.Edit((IAssetData data) => {
                    var dict = data.GetData<Dictionary<string, ShopData>>();
					dict["Dwarf"].Items.Add( new ShopItemData() {
						Id = grassBombName,
						ItemId = grassBombName,
						Price = Config.BombPrice
					});	
				});
			}
        }
    }
}
