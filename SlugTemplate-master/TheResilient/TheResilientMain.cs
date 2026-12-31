using System.Runtime.CompilerServices;
using System.Security.Permissions;
using BepInEx;
using UnityEngine;
using System;
using MonoMod.Cil;
using Mono.Cecil.Cil;

#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace TheResilient
{

    [BepInDependency("slime-cubed.slugbase", BepInDependency.DependencyFlags.HardDependency)]
    
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    public class TheResilientMain : BaseUnityPlugin
    {
        public const string PLUGIN_GUID = "klovar.theresilient";
        public const string PLUGIN_NAME = "The Resilient";
        public const string PLUGIN_VERSION = "1.0.0";

        //Reference to the SlugcatStats.Name for the new slugcat, grabbed fron json file, so we can use it.
      
        public static readonly SlugcatStats.Name ResilientName = new SlugcatStats.Name("TheResilient", false);

        //Sprites
        private const int BubblePerSide = 4;
        private const int SpritePerSide = BubblePerSide * 4; //Two sides, each with 4 sprites
        private const int BubbleSpriteCount = SpritePerSide * 2 + 3;
        //2.25 radius is good, lets test a little higher REVERT BACK IF BAD
        private const float BubbleRadius = 2.75f;


        private const float StemWidth = 1.5f;

        //Features

        private const float SurfaceSwimSpeed = 5f;
        private const float UnderwaterSwimForce = 1.5f;

        private const float LandJumpMultiplier = 0.93f;
        private const bool HarmlessRain = true;


        //Holiday Cheer!!!!!!
        private const bool ForcedChristmas = false;

        private static bool showgiftMsg = false;

        

        private static bool IsChristmas()
        {
            if (ForcedChristmas) return true;
            DateTime now = DateTime.Now;
            return now.Month == 12 && now.Day >= 23 && now.Day <=26;
        }




        public static readonly ConditionalWeakTable<RoomCamera.SpriteLeaser, StrongBox<int>> BubbleIndices = new();

        /*private void OnEnable()
        {
            //hook the graphics setup and locational drawing to see if we can add the sprites.
            On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
            On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
            On.PlayerGraphics.AddToContainer += PlayerGraphics_AddToContainer;
            

        }

        private void OnDisable()
        {
            BubbleweedHUD.Disable();
            GlobalFlood.Disable();
            On.Room.Update -= Room_Update;
            On.GlobalRain.Update -= GlobalRain_Update;
        }
        */

        //Making a better practice based OnEnable and OnDisable below:

        private bool _isInit;
        private void OnEnable()
        {
          On.RainWorld.OnModsInit += RainWorld_OnModsInit;   
        }

        private void RainWorld_OnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
        {
            orig (self);
            if (_isInit) return;
            _isInit = true;

            try
            {
                On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
                On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
                On.PlayerGraphics.AddToContainer += PlayerGraphics_AddToContainer;
                On.Player.UpdateAnimation += Player_UpdateAnimation;
                On.Player.Jump += Player_Jump;
                IL.Player.GrabUpdate += Player_GrabUpdate_IL;
                BubbleweedEating.Enable();
                BubbleweedHUD.Enable();
                GlobalFlood.Enable();
                On.Room.Update += Room_Update;
                On.GlobalRain.Update += GlobalRain_Update;

            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }





        }

        private void OnDisable()
        {
            On.RainWorld.OnModsInit -= RainWorld_OnModsInit;
            if (!_isInit) return;
            _isInit = false;

           
            On.PlayerGraphics.InitiateSprites -= PlayerGraphics_InitiateSprites;
            On.PlayerGraphics.DrawSprites -= PlayerGraphics_DrawSprites;
            On.PlayerGraphics.AddToContainer -= PlayerGraphics_AddToContainer;
            On.Player.UpdateAnimation -= Player_UpdateAnimation;
            On.Player.Jump -= Player_Jump;
            IL.Player.GrabUpdate -= Player_GrabUpdate_IL;
            BubbleweedEating.Disable();
            BubbleweedHUD.Disable();
            GlobalFlood.Disable();
            On.Room.Update -= Room_Update;
            On.GlobalRain.Update -= GlobalRain_Update;

           
        

        }



        //try a spawn based implementation first?
        //Sprite editing borrowed mostly from SporeCat
        private void PlayerGraphics_InitiateSprites(On.PlayerGraphics.orig_InitiateSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser spriteLeaser, RoomCamera rCam)
        {
            orig(self, spriteLeaser, rCam);
            //draw in cam graph and sprite set local var.

            //Checks if player is scoog

            if (!self.player.SlugCatClass.Equals(ResilientName))
            {
                return;
            }

            //sets a starting index set equal to sprite leaser.sprites.length, which is the last index sprite array.


            int startIndex = spriteLeaser.sprites.Length;
            BubbleIndices.Remove(spriteLeaser);
            BubbleIndices.Add(spriteLeaser, new StrongBox<int>(startIndex));



            //Now sets the bubble sprite count to the start index + bubble sprite count, which is 8, so we can add 8 sprites to the array.

            System.Array.Resize(ref spriteLeaser.sprites, startIndex + BubbleSpriteCount);










            for (int bubble = 0; bubble < BubblePerSide * 2; bubble++)
            {
                int index = startIndex + bubble * 4; //Side *4
                spriteLeaser.sprites[index] = new FSprite("pixel", true); //Stalk
                spriteLeaser.sprites[index].anchorY = 0f; //Anchor at bottom

                spriteLeaser.sprites[index + 1] = new FSprite("Circle20", true); //Bubble
                spriteLeaser.sprites[index + 2] = new FSprite("Circle20", true);
                spriteLeaser.sprites[index + 3] = new FSprite("Circle20", true); //Bubble


            }


            //Santa hat inspired by Festive World (Slime_Cubed & mills888)
            int hatIndex = startIndex + SpritePerSide * 2;

            TriangleMesh.Triangle[] hatTris = new TriangleMesh.Triangle[]
            {
                new TriangleMesh.Triangle(0, 1, 2),
                new TriangleMesh.Triangle(1, 2, 3),
                new TriangleMesh.Triangle(2, 3, 4),
                new TriangleMesh.Triangle(3, 4, 5),
                new TriangleMesh.Triangle(4, 5, 6),
                new TriangleMesh.Triangle(5, 6, 7),
                new TriangleMesh.Triangle(6, 7, 8),
            };

            spriteLeaser.sprites[hatIndex] = new TriangleMesh("Futile_White", hatTris, false, false); //red hat cone
            spriteLeaser.sprites[hatIndex + 1] = new FSprite("JetFishEyeA", true); //white pom pom
            spriteLeaser.sprites[hatIndex + 2] = new FSprite("LizardScaleA6", true); //white forehead thingy majig



            self.AddToContainer(spriteLeaser, rCam, null);


            /*
            //try 2 bubble sprites??
            //remember where the index starts if you dont get it below
            //Just targeting DangleFruit0A does not work, have to build out 4 sprites, stalks + bubbles.
            spriteLeaser.sprites[startIndex] = new FSprite("pixel", true);
            spriteLeaser.sprites[startIndex + 1] = new FSprite("DangleFruit0A", true);


            spriteLeaser.sprites[startIndex + 2] = new FSprite("pixel", true);
            spriteLeaser.sprites[startIndex + 3] = new FSprite("DangleFruit0A", true);

            spriteLeaser.sprites[startIndex].scaleX = 2f; 
            spriteLeaser.sprites[startIndex].scaleY = 12f;
            spriteLeaser.sprites[startIndex + 2].scaleX = 2f; //stalks legnth + width
            spriteLeaser.sprites[startIndex + 2].scaleY = 12f;

            spriteLeaser.sprites[startIndex + 1].scale = 0.35f; //targeting bubbles here
            spriteLeaser.sprites[startIndex + 3].scale = 0.35f;
            spriteLeaser.sprites[startIndex + 3].scaleX = -0.35f;

            //trying a smaller scaling.

            self.AddToContainer(spriteLeaser, rCam, null);

            */




        }

        
        
        private void PlayerGraphics_DrawSprites(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser spriteLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            orig(self, spriteLeaser, rCam, timeStacker, camPos);

            if (!self.player.SlugCatClass.Equals(ResilientName))
            {
                return;
            }
            //
            if (!BubbleIndices.TryGetValue(spriteLeaser, out var indexBox))
            {
                return;
            }
            int startIndex = indexBox.Value;

            if (startIndex + BubbleSpriteCount > spriteLeaser.sprites.Length)
            {
                return;
            }
            FSprite head = spriteLeaser.sprites[3];


            Vector2 headPos = new Vector2(head.x, head.y);

            RoomPalette palette = rCam.currentPalette;

            //bubble color selection
            Color outerColor = Color.Lerp(Color.Lerp(palette.blackColor, new Color(0f, 1f, 0.4f), 0.4f), palette.fogColor, 0.2f);

            Color innerColor = Color.Lerp(outerColor, Color.Lerp(palette.blackColor, new Color(0f, 0f, 1f), 0.4f), 0.6f);

            Color stemColor = Color.Lerp(palette.blackColor, outerColor, 0.8f);

            for (int side = 0; side < 2; side++)
            {
                //check top for sprite per side math
                int sideIndex = startIndex + side * SpritePerSide;
                float direction = side == 0 ? -1f : 1f;

                //6, -4 should attack roughly to the cheeks will need to see how it reacts when parired with the change in the outward facing angles.
                Vector2 cheekRoot = headPos + RotateWithHead(new Vector2(direction * 6f, -4f), head.rotation);

                // Slightly higher than the previous -6f angle.
                Vector2 stalkOffset = new Vector2(direction * 16f, -3f);

                Vector2 tip = cheekRoot + RotateWithHead(stalkOffset, head.rotation);

                Vector2 branchDirection = new Vector2(direction * 3f, 16f).normalized;


               
                for (int bubble = 0; bubble < BubblePerSide; bubble++)
                {
                    int index = sideIndex + bubble * 4;

                    Vector2 root = cheekRoot;
                    Vector2 bubblePos = tip;

                    if (bubble > 0)
                    {
                        float alongStalk = bubble == 1 ? 0.35f : bubble == 2 ? 0.58f : 0.80f; float branchOffset = bubble == 2 ? -6f : 6f;

                        root = cheekRoot + RotateWithHead(stalkOffset * alongStalk, head.rotation);

                        bubblePos = root + RotateWithHead(branchDirection * branchOffset, head.rotation);
                    }


                    //

                    FSprite stem = spriteLeaser.sprites[index];
                    FSprite outer = spriteLeaser.sprites[index + 1];
                    FSprite inner = spriteLeaser.sprites[index + 2];
                    FSprite shine = spriteLeaser.sprites[index + 3];

                    Vector2 stemDirection = bubblePos - root;

                    float stemLength = Mathf.Max(0f, stemDirection.magnitude - BubbleRadius + 1f);
                    //here is the math for the stem rotation and length and the bubble position and size as well as the shine position and size.
                    stem.x = root.x;
                    stem.y = root.y;
                    stem.rotation = Mathf.Atan2(
                    stemDirection.x,
                    stemDirection.y) * Mathf.Rad2Deg;

                    stem.scaleX = bubble == 0 ? StemWidth : 1f;
                    stem.scaleY = stemLength;
                    stem.color = stemColor;
                    stem.alpha = 1f;

                    outer.x = bubblePos.x;
                    outer.y = bubblePos.y;
                    outer.scale = BubbleRadius / 10f;
                    outer.color = outerColor;
                    outer.alpha = 1f;

                    inner.x = bubblePos.x;
                    inner.y = bubblePos.y;
                    inner.scale = (BubbleRadius - 0.75f) / 10f;
                    inner.color = innerColor;
                    inner.alpha = 1f;

                    shine.x = bubblePos.x - BubbleRadius * 0.4f;
                    shine.y = bubblePos.y + BubbleRadius * 0.4f;
                    shine.scale = BubbleRadius / 20f;
                    shine.color = Color.white;
                    shine.alpha = 0.3f;


                    if (IsChristmas())
                    {
                        Color[] ornamentColoring =
                        {
                            new Color(.09f, 0.2f, 0.2f), //red
                            new Color(1f, 0.80f, 0.2f), //gold
                            new Color(0f, 0f, 1f), //green
                            new Color(0.75f, 0.9f, 1f), //bleu swag bleu exclaimation mark question mark sadface happyface dog walking emote.
                           
                        };



                        float twinkletwinklelittleScug = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f + side * 2 + bubble);
                        Color ornament = ornamentColoring[(bubble + side) % ornamentColoring.Length];
                        

                        outer.color = ornament;
                        inner.color = Color.Lerp(ornament, Color.white, 0.3f + twinkletwinklelittleScug * 0.7f);
                        shine.alpha = 0.4f + twinkletwinklelittleScug * 0.6f; //0.4 & and 0.6f look fine for shine for now changeifneed.
                    }
                    












                    for (int part = 0; part < 4; part++)
                    {
                        spriteLeaser.sprites[index + part].isVisible =
                            head.isVisible;
                    }
                }



            }



            int hatIndex = startIndex + SpritePerSide * 2;
            TriangleMesh hatCone = (TriangleMesh)spriteLeaser.sprites[hatIndex];
            FSprite pom = spriteLeaser.sprites[hatIndex + 1];
            FSprite forehead = spriteLeaser.sprites[hatIndex + 2];


            bool showHat = IsChristmas() && head.isVisible;
            hatCone.isVisible = showHat;
            pom.isVisible = showHat;
            forehead.isVisible = showHat;



            if (showHat)
            {
                float facing = head.scaleX >= 0f ? 1f : -1f;
                Vector2 basePos = headPos + RotateWithHead(new Vector2(0f, 5f), head.rotation);
                Vector2 leftBase = basePos + RotateWithHead(new Vector2(-7f, 0f), head.rotation);
                Vector2 rightBase = basePos + RotateWithHead(new Vector2(7f, 0f), head.rotation);
                Vector2 mid = basePos + RotateWithHead(new Vector2(0f, 18f), head.rotation);
                Vector2 tip = basePos + RotateWithHead(new Vector2(-10f * facing, 14f), head.rotation);


                Vector2 midleft = Vector2.Lerp(leftBase, mid, 0.5f);
                Vector2 midright = Vector2.Lerp(rightBase, mid, 0.5f);

                for (int i = 0; i < hatCone.vertices.Length; i++)
                {
                   bool isRight = i % 2 == 1;
                   float t = (float)(i /2) / 4f; //why
                   Vector2 a = Vector2.Lerp(isRight ? rightBase : leftBase, isRight ? midright : midleft, t);
                   Vector2 b = Vector2.Lerp(isRight ? midright : midleft, tip, t);
                   hatCone.MoveVertice(i, Vector2.Lerp(a, b, t));
                }


                hatCone.color = Color.red;
                pom.x = tip.x;
                pom.y = tip.y;
                pom.color = Color.white;

                forehead.x = basePos.x;
                forehead.y = basePos.y;
                forehead.rotation = head.rotation - 90f; //90 f is around sensible.
                forehead.color = Color.white;

            }



        }


            

        


        public void PlayerGraphics_AddToContainer(On.PlayerGraphics.orig_AddToContainer orig, PlayerGraphics self, RoomCamera.SpriteLeaser spriteLeaser, RoomCamera rCam, FContainer newContatiner)
        {
            orig(self, spriteLeaser, rCam, newContatiner);
            if (!self.player.SlugCatClass.Equals(ResilientName))
            {
                return;
            }
            if (!BubbleIndices.TryGetValue(spriteLeaser, out var indexBox))
            {
                return;
            }
            int startIndex = indexBox.Value;
            if (startIndex + BubbleSpriteCount > spriteLeaser.sprites.Length)
            {
                return;
            }

            FContainer container = newContatiner ?? rCam.ReturnFContainer("Midground");

            for (int i = 0; i < BubbleSpriteCount; i++)
            {
               
                FSprite sprite = spriteLeaser.sprites[startIndex + i];

                sprite.RemoveFromContainer();
                container.AddChild(sprite);




            }
















        }


        private static Vector2 RotateWithHead(Vector2 offset, float rotation)
        {
            float radians = rotation * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);

            return new Vector2(
                offset.x * cos + offset.y * sin,
                -offset.x * sin + offset.y * cos);
        }


        //Main swim force check via borrowed Rivulet code, made to work with Resilient 
        //To check original............. slugcatStats class in DNSpy /Player.UpdateAnimation() -> DeepSwim
        private void Player_UpdateAnimation(On.Player.orig_UpdateAnimation orig, Player self)
        {
            orig(self);
            if (!self.SlugCatClass.Equals(ResilientName))
            {
                return;
            }
            
            if (self.grasps[0] != null && self.grasps[0].grabbed is JetFish jetfish && jetfish.Consious)
            {
                return;
            }
            if (self.bodyMode == Player.BodyModeIndex.Swimming && self.animation == Player.AnimationIndex.DeepSwim)
            {

                if (self.airInLungs > 0.3f && (self.input[0].ZeroGGamePadIntVec.x != 0 || self.input[0].ZeroGGamePadIntVec.y != 0))
                {
                    float extraForce = Mathf.Max(0f, UnderwaterSwimForce - 1f);

                    Vector2 swimDirection = self.SwimDir(true);

                    self.bodyChunks[0].vel +=swimDirection * (0.9f * self.swimForce * self.bodyChunks[0].submersion * extraForce);
                }





                return;


            }








            if (self.bodyMode != Player.BodyModeIndex.Swimming ||self.animation != Player.AnimationIndex.SurfaceSwim)
            {
                return;
            }

            self.dynamicRunSpeed[0] = SurfaceSwimSpeed;
        }


        
        private void Player_Jump(On.Player.orig_Jump orig, Player self)
        {
            bool reduceJump =
                self.SlugCatClass.Equals(ResilientName) &&
                self.bodyMode != Player.BodyModeIndex.Swimming &&
                self.bodyMode != Player.BodyModeIndex.ZeroG &&
                self.bodyChunks[0].submersion < 0.2f &&
                self.bodyChunks[1].submersion < 0.2f;


            if (!reduceJump)
            {
                orig(self);
                return;
            }

            float previousFrontY = self.bodyChunks[0].vel.y;
            float previousRearY = self.bodyChunks[1].vel.y;

            orig(self);

            float frontIncrease = self.bodyChunks[0].vel.y - previousFrontY;
            float rearIncrease = self.bodyChunks[1].vel.y - previousRearY;

            if (frontIncrease > 0f)
            {
                self.bodyChunks[0].vel.y = previousFrontY + frontIncrease * LandJumpMultiplier;
            }
            if (rearIncrease > 0f)
            {
                self.bodyChunks[1].vel.y = previousRearY + rearIncrease * LandJumpMultiplier;
            }


            self.jumpBoost *= LandJumpMultiplier;







        }


        private void Player_GrabUpdate_IL(ILContext il)
        {

            ILCursor cursor = new ILCursor(il);


            if (!cursor.TryGotoNext(MoveType.After, x => x.MatchCallOrCallvirt<Player>("get_isRivulet")))
            {
                Logger.LogError("Underwater eat bad no eat check or something");
                return;
            }
            cursor.Emit(OpCodes.Ldarg_0);

            cursor.EmitDelegate<Func<bool, Player, bool>>((isRivulet, Player) => isRivulet || Player.SlugCatClass.Equals(ResilientName));




        }






        private void PlayerUpdateHook(On.Player.orig_Update orig, Player self, bool eu)
        {
            orig(self, eu);
            
        }

        private void Room_Update(On.Room.orig_Update orig, Room self)
        {
            orig(self);

            if (!IsChristmas() || self.game == null) return;
            

            if(!showgiftMsg && self.game.cameras.Length > 0 && self.game.cameras[0].hud?.textPrompt != null)
            {
                
                showgiftMsg = true;
                var prompt = self.game.cameras[0].hud.textPrompt;
                prompt.AddMessage("Merry Christmas!", 100, 200, false, false);
                prompt.AddMessage("Happy Holidays!", 0, 400, false, false);
                prompt.AddMessage("This is awkward this message was meant for another, so I guess.. uh...", 0, 360, false, false);
                prompt.AddMessage("Merry Christmas!", 0, 360, false, false);
                prompt.AddMessage("Merry Christmas!", 0, 360, false, false);

                self.game.manager.musicPlayer?.GameRequestsSong(new MusicEvent
                {
                    songName = "RW_80 - Frosted Festival",
                    prio = 1f,
                    volume = 0.45f,
                    fadeInTime = 2f,
                    stopAtDeath = false,
                    stopAtGate = false,
                    cyclesRest = 0
                });





            }
            
            
                if (UnityEngine.Random.value < 0.25f)
                {
                    Vector2 startPos = new Vector2(UnityEngine.Random.Range(0f, self.PixelWidth), self.PixelHeight + 10f);
                    self.AddObject(new Snowflake(startPos));
                }
            











        }


        //jus tchanges the floats to 0 to remove shake
        private void GlobalRain_Update(On.GlobalRain.orig_Update orig, GlobalRain self)
        {
            orig(self);

            if (self.game == null || !self.game.IsStorySession || !self.game.StoryCharacter.Equals(ResilientName))
            {
                return;
            }
            self.ScreenShake = 0f;
            self.MicroScreenShake = 0f;

            if(HarmlessRain)
            {
                self.deathRain = null; //stops lethal rain
                self.bulletRainDensity = 0f; //stops any deadly rain
                self.Intensity = Mathf.Min(self.Intensity, 0.3f); //gentler rain, push seems to start around 0.35 s
            }



        }








    }

    //I know its bad practice to have another class in a class
    // but genuinely just for a snowflake on a event that comes on 3 days in a year I think its ok

    //Im a noob modder anyway so

    internal class Snowflake: CosmeticSprite
    {
        public Snowflake(Vector2 startPos)
        {
            pos = startPos;
            lastPos = startPos;

        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            pos += new Vector2(Mathf.Sin(pos.y * 0.04f) * 0.4f, -1f);
            if(pos.y < -10f) Destroy();

        }
        
        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
          sLeaser.sprites = new[]
          {
              new FSprite("Circle20", true)
              {
                  scale = 0.14f,
                  alpha = 0.8f,
                  color = Color.white
              }
          };

          AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("Foreground"));


        }


        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
            Vector2 p = Vector2.Lerp(lastPos, pos, timeStacker) - camPos;
            sLeaser.sprites[0].x = p.x;
            sLeaser.sprites[0].y = p.y;

        }



    }



}
