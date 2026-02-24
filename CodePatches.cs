using System;
using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using xTile.Format;

namespace GrassBomb
{
    internal static class CodePatches
    {
        static IMonitor Monitor { get; set; }
        static ModConfig Config { get; set; }

        static string grassBombName = "bluquill.GrassBomb.grassBomb";
        static string grassBombTexture = "Objects/bluquill.GrassBomb.grassBomb";


		static int sg_count = 0;
		static int tp_count = 0;
		static int adj_count = 0;
		

        public static void Initialize(IMonitor monitor, ModConfig config, Harmony harmony)
        {
            Monitor = monitor;
            Config = config;
			harmony.Patch(
                original: AccessTools.Method(typeof(StardewValley.Object), nameof(StardewValley.Object.placementAction)),
                prefix: new HarmonyMethod(typeof(CodePatches), nameof(PlacementAction_prefix))
            );
			harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.explode)),
                prefix: new HarmonyMethod(typeof(CodePatches), nameof(Explode_Prefix))
            );
        }
		

		static bool hasAdjacentGrass(GameLocation location, Microsoft.Xna.Framework.Vector2 tileLocation){
			adj_count++;
			// Microsoft.Xna.Framework.Vector2 toCheck = new Microsoft.Xna.Framework.Vector2(tileLocation.X-1, tileLocation.Y-1);
			// for(int i = 0; i < 3; i++){
			// 	for(int j = 0; j < 3; j++) {
			// 		if(location.terrainFeatures.TryGetValue(toCheck, out var feature) && feature is Grass){
			// 			return true;
			// 		};
			// 		toCheck.Y++;
			// 	}
			// 	toCheck.Y = tileLocation.Y-1;
			// 	toCheck.X++;
			// }
			// return false;
			return (location.terrainFeatures.TryGetValue(new Microsoft.Xna.Framework.Vector2(tileLocation.X + 1, tileLocation.Y), out var featureX) && featureX is Grass) ||
				   (location.terrainFeatures.TryGetValue(new Microsoft.Xna.Framework.Vector2(tileLocation.X - 1, tileLocation.Y), out var featureX2) && featureX2 is Grass) ||
				   (location.terrainFeatures.TryGetValue(new Microsoft.Xna.Framework.Vector2(tileLocation.X, tileLocation.Y - 1), out var featureY) && featureY is Grass) ||
				   (location.terrainFeatures.TryGetValue(new Microsoft.Xna.Framework.Vector2(tileLocation.X, tileLocation.Y + 1), out var featureY2) && featureY2 is Grass);
		}


		static bool tryPlaceBombGrass(GameLocation location, Microsoft.Xna.Framework.Vector2 tileLocation, bool ignoreAdjacency=false){
			tp_count++;
			if (!location.objects.ContainsKey(tileLocation) && 
					!location.terrainFeatures.ContainsKey(tileLocation) && 
					location.isTileOnMap(tileLocation) && 
					//location.isTileLocationOpen(tileLocation) && 
					location.CanItemBePlacedHere(tileLocation) && 
					//location.isTilePlaceable(tileLocation) &&
				   	((!ignoreAdjacency && hasAdjacentGrass(location, tileLocation)) || ignoreAdjacency)
				) 
					{
		    	location.terrainFeatures.Add(tileLocation, new Grass(1, 4));
				return true;
			}
			return false;
		}

		static void startGrassPlace(GameLocation location, int radius, Microsoft.Xna.Framework.Vector2 point, Microsoft.Xna.Framework.Vector2 origin, string fromDirection){
			sg_count++;
			if(Math.Abs(point.X - origin.X) >= radius || Math.Abs(point.Y - origin.Y) >= radius){
				return;
			}
			List<(Microsoft.Xna.Framework.Vector2, String)> tilesToCheck = new List<(Microsoft.Xna.Framework.Vector2, String)>();
			tilesToCheck.Add((point, fromDirection));
			switch(fromDirection)
			{
				case "north":
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X-1,point.Y), "east")); 
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y+1), "north"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X+1,point.Y), "west"));
					break;
				case "east":
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y+1), "north"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y-1), "south"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X-1,point.Y), "east"));
					break;
				case "west":
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y-1), "south"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y+1), "north"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X+1,point.Y), "west"));
					break;
				case "south":
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X-1,point.Y), "east"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X,point.Y-1), "south"));
					tilesToCheck.Add((new Microsoft.Xna.Framework.Vector2(point.X+1,point.Y), "west"));
					break;
			}
			foreach((Microsoft.Xna.Framework.Vector2, String) pair in tilesToCheck) {
				(Microsoft.Xna.Framework.Vector2 v, string dir) = pair;
				Microsoft.Xna.Framework.Vector2.Distance(ref v, ref origin, out var distance);
				if (Math.Round(distance) > radius) {
					continue;
				}
				bool placedGrass = tryPlaceBombGrass(location, v);
				if(placedGrass){
					startGrassPlace(location, radius, v, origin, dir);
				}
			}
			// for(int j = 1 * -1; j <= 1; j++){
			// 	for(int k = 1 * -1; k <= 1; k++){
			// 		Microsoft.Xna.Framework.Vector2 toCheck = new Microsoft.Xna.Framework.Vector2(point.X+j, point.Y+k);
			// 		Microsoft.Xna.Framework.Vector2.Distance(ref origin, ref toCheck, out var distance);
			// 		if (Math.Round(distance) > radius){
			// 			continue;
			// 		}
			// 		bool place = tryPlaceBombGrass(location, toCheck);
			// 		if(place) {	
			// 			startGrassPlace(location, radius, toCheck, origin);
			// 		}
			// 	}
			// }
		}

		// When you place a grass bomb, I indicate it within the location's modData.
		// Once explode is called, I check if there is a grass bomb placed in that location.
		// If not, I pass through to the original method. Otherwise, I use my customized version.
		static bool Explode_Prefix(GameLocation __instance, Microsoft.Xna.Framework.Vector2 tileLocation, int radius, Farmer who, bool damageFarmers = true, int damage_amount = -1, bool destroyObjects = true){
			String key = string.Format("GrassBombExploding: {0} {1}", tileLocation.X, tileLocation.Y);
			if(!__instance.modData.ContainsKey(key)){
				return true;
			} else {
				int num = 0;
				__instance.updateMap();
				Microsoft.Xna.Framework.Vector2 vector = new Microsoft.Xna.Framework.Vector2(Math.Min(__instance.map.Layers[0].LayerWidth - 1, Math.Max(0f, tileLocation.X - (float)radius)), Math.Min(__instance.map.Layers[0].LayerHeight - 1, Math.Max(0f, tileLocation.Y - (float)radius)));
				bool[,] circleOutlineGrid = Game1.getCircleOutlineGrid(radius);
				Microsoft.Xna.Framework.Rectangle rectangle = new Microsoft.Xna.Framework.Rectangle((int)(tileLocation.X - (float)radius) * 64, (int)(tileLocation.Y - (float)radius) * 64, (radius * 2 + 1) * 64, (radius * 2 + 1) * 64);
				TemporaryAnimatedSpriteList temporaryAnimatedSpriteList = new TemporaryAnimatedSpriteList
				{
					new TemporaryAnimatedSprite(23, 9999f, 6, 1, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), flicker: false, Game1.random.NextDouble() >= 0.5)
					{
						lightId = $"{__instance.NameOrUniqueName}_{"explode"}_{tileLocation.X}_{tileLocation.Y}_{Game1.random.Next()}",
						lightRadius = radius,
						lightcolor = Color.Black,
						alphaFade = 0.03f - (float)radius * 0.003f,
						Parent = __instance
					}
				};
				//Spawn First Grass
				sg_count = 0;
				tp_count = 0;
				adj_count = 0;
				tryPlaceBombGrass(__instance, tileLocation, true);
				startGrassPlace(__instance, radius, new Microsoft.Xna.Framework.Vector2(tileLocation.X, tileLocation.Y-1), tileLocation, "south");
				startGrassPlace(__instance, radius, new Microsoft.Xna.Framework.Vector2(tileLocation.X, tileLocation.Y+1), tileLocation, "north");
				startGrassPlace(__instance, radius, new Microsoft.Xna.Framework.Vector2(tileLocation.X-1, tileLocation.Y), tileLocation, "east");
				startGrassPlace(__instance, radius, new Microsoft.Xna.Framework.Vector2(tileLocation.X+1, tileLocation.Y), tileLocation, "west");

				Monitor.Log(string.Format("startGrass calls: {0}, tryPlaceGrass calls: {1}, hasAdjacentGrass calls: {2}", sg_count, tp_count, adj_count), LogLevel.Alert);
				if( radius < 10 ) {
					for (int i = 0; i < radius * 2 + 1; i++)
					{
						for (int j = 0; j < radius * 2 + 1; j++)
						{
							if (i == 0 || j == 0 || i == radius * 2 || j == radius * 2)
							{
								num = (circleOutlineGrid[i, j] ? 1 : 0);
							}
							else if (circleOutlineGrid[i, j])
							{
								num += ((j <= radius) ? 1 : (-1));
								if (num <= 0)
								{
									if (Game1.random.NextDouble() < 0.45)
									{
										if (Game1.random.NextDouble() >= 0.5)
										{
											temporaryAnimatedSpriteList.Add(new TemporaryAnimatedSprite(362, Game1.random.Next(30, 90), 6, 1, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), flicker: false, Game1.random.NextDouble() >= 0.5)
											{
												delayBeforeAnimationStart = Game1.random.Next(700)
											});
										}
										else
										{
											temporaryAnimatedSpriteList.Add(new TemporaryAnimatedSprite(5, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), Color.ForestGreen, 8, flipped: false, 50f)
											{
												delayBeforeAnimationStart = Game1.random.Next(200),
												scale = (float)Game1.random.Next(5, 15) / 10f
											});
										}
									}
								}
							}
							if (num >= 1)
							{
								if (Game1.random.NextDouble() < 0.45)
								{
									if (Game1.random.NextDouble() >= 0.5)
									{
										temporaryAnimatedSpriteList.Add(new TemporaryAnimatedSprite(362, Game1.random.Next(30, 90), 6, 1, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), flicker: false, Game1.random.NextDouble() >= 0.5)
										{
											delayBeforeAnimationStart = Game1.random.Next(700)
										});
									}
									else
									{
										temporaryAnimatedSpriteList.Add(new TemporaryAnimatedSprite(5, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), Color.YellowGreen, 8, flipped: false, 50f)
										{
											delayBeforeAnimationStart = Game1.random.Next(200),
											scale = (float)Game1.random.Next(5, 15) / 10f
										});
									}
								}
								temporaryAnimatedSpriteList.Add(new TemporaryAnimatedSprite(6, new Microsoft.Xna.Framework.Vector2(vector.X * 64f, vector.Y * 64f), Color.ForestGreen, 8, Game1.random.NextDouble() >= 0.5, Microsoft.Xna.Framework.Vector2.Distance(vector, tileLocation) * 20f));
							}
							vector.Y += 1f;
							vector.Y = Math.Min(__instance.map.Layers[0].LayerHeight - 1, Math.Max(0f, vector.Y));
						}
						vector.X += 1f;
						vector.Y = Math.Min(__instance.map.Layers[0].LayerWidth - 1, Math.Max(0f, vector.X));
						vector.Y = tileLocation.Y - (float)radius;
						vector.Y = Math.Min(__instance.map.Layers[0].LayerHeight - 1, Math.Max(0f, vector.Y));
					}
				}
				Game1.Multiplayer.broadcastSprites(__instance, temporaryAnimatedSpriteList);
				__instance.modData.Remove(key);
				return false;
			}	
		}
		
		static bool PlacementAction_prefix(StardewValley.Object __instance, ref bool __result, GameLocation location, int x, int y, Farmer who = null){
			if(__instance.itemId.Contains("bluquill.GrassBomb.grassBomb")){
				Microsoft.Xna.Framework.Vector2 vector = new Microsoft.Xna.Framework.Vector2(x / 64, y / 64);
				__instance.setHealth(10);
				__instance.Location = location;
				__instance.TileLocation = vector;
				__instance.owner.Value = who?.UniqueMultiplayerID ?? Game1.player.UniqueMultiplayerID;
				foreach (TemporaryAnimatedSprite temporarySprite in location.temporarySprites)
                	{ 
                        if (temporarySprite.position.Equals(vector * 64f))
                        {
							__result = false;
                            return false;
                        }
                    }
				int num = Game1.random.Next();
				location.playSound("thudStep");
				Texture2D texture = Game1.content.Load<Texture2D>(grassBombTexture);
				// Draw Bomb TAS
				Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(0, 100f, 1, 24, vector * 64f, flicker: false, flipped: false, location, who)
				{
					shakeIntensity = 0.5f,
					shakeIntensityChange = 0.002f,
					extraInfoForEndBehavior = num,
					bombRadius = 30,
					textureName = grassBombTexture,
					texture = texture,
					endFunction = location.removeTemporarySpritesWithID,
					sourceRect = new Microsoft.Xna.Framework.Rectangle(0,0,16,16),
					scale = 4 
				});
				//Draw Fuse TAS
				Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite("LooseSprites\\Cursors", new Microsoft.Xna.Framework.Rectangle(598, 1279, 3, 4), 53f, 5, 9, vector * 64f, flicker: true, flipped: false, (float)(y + 7) / 10000f, 0f, Color.Yellow, 4f, 0f, 0f, 0f)
				{
					id = num
				});
				Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite("LooseSprites\\Cursors", new Microsoft.Xna.Framework.Rectangle(598, 1279, 3, 4), 53f, 5, 9, vector * 64f, flicker: true, flipped: false, (float)(y + 7) / 10000f, 0f, Color.Orange, 4f, 0f, 0f, 0f)
				{
					delayBeforeAnimationStart = 100,
					id = num
				});
				Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite("LooseSprites\\Cursors", new Microsoft.Xna.Framework.Rectangle(598, 1279, 3, 4), 53f, 5, 9, vector * 64f, flicker: true, flipped: false, (float)(y + 7) / 10000f, 0f, Color.White, 3f, 0f, 0f, 0f)
				{
					delayBeforeAnimationStart = 200,
					id = num
				});
				location.netAudio.StartPlaying("fuse");

				String key = string.Format("GrassBombExploding: {0} {1}", vector.X, vector.Y);
				location.modData[key] = "true";
				__result = true;
				return false;

			}			
			return true;
		}
    }
}
