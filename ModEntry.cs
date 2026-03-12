using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;
using Microsoft.Xna.Framework.Graphics;

namespace GrassBomb
{
    /// <summary>The mod entry point.</summary>
    public class ModEntry : Mod
    {
        static string grassBombName = "bluquill.GrassBomb.grassBomb";
        static string grassBombTexture = "Objects/bluquill.GrassBomb.grassBomb";

        internal static ModConfig Config;
        
        public override void Entry(IModHelper helper)
        {
            Config = helper.ReadConfig<ModConfig>();
            // helper.Events.World.ObjectListChanged += placedSign;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
            helper.Events.Content.AssetRequested += OnAssetRequested;
            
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
			// Resetting any stray modData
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
                });
			} 
            else if (e.Name.IsEquivalentTo(grassBombTexture))
            {
                e.LoadFromModFile<Texture2D>("Assets/grass_bomb.png", AssetLoadPriority.Medium);
            }
            else if(e.Name.IsEquivalentTo("Data/CraftingRecipes"))
            {
                e.Edit((IAssetData data) =>
                {
                    var dict = data.GetData<Dictionary<string, string>>();
                    dict["grassBomb"] = $"382 1 771 100/Home/{grassBombName}/false/Farming 5/";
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
