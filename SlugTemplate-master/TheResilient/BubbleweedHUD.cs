using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.AccessControl;
using System.Text;
using System.Threading.Tasks;
using HUD;
using JetBrains.Annotations;
using UnityEngine;

namespace TheResilient
{

    /// <summary>
    ///Registers the HUD display for the Resilient slugcat.
    ///display reads oxygen stored in BubbleweedEating
    /// HUD for the Resilient slugcat.</remarks>






    public static class BubbleweedHUD
    {

        public static void Enable()
        {
            On.HUD.HUD.InitSinglePlayerHud += InitSinglePlayerHud;


        }


        public static void Disable()
        {
            On.HUD.HUD.InitSinglePlayerHud -= InitSinglePlayerHud;
        }

        //Adds bubbleweed meter checking to ensure its after the normal game HUD (never want to have it invoked before).

        private static void InitSinglePlayerHud(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera cam)
        {
            orig(self, cam);

            if (self.owner is Player player && player.SlugCatClass.Equals(TheResilientMain.ResilientName) && self.foodMeter != null)
            {
                self.AddPart(new BubbleweedMeter(self, self.foodMeter, player));
            }


        }


        //Actual displaying of the two bubblweed icons above food meter,
        //Inherits the games HudPart Class.


        private sealed class BubbleweedMeter : HudPart
        {
            //horiz distance between icons 22f seems ok
            private const float IconSpacing = 22f;

            //Vert offset from meeter draw pos change back to 32 if bad
            private const float HeightAboveFood = 30f;

            //Number of hud update to keep after charge change
            private const int RevealDuration = 160;

            //Food meter supplued during init, avoid searching for it every fram in theory, also helps with pup bugs.
            private readonly FoodMeter _foodMeter;

            //Create sprites reuse per frame
            private readonly FSprite[] icons;

            //color (obviously lmao)
            private readonly Color iconColor;

            private readonly WeakReference<Player> _playerRef;


            //Count of previous charges, detect changes
            private float lastOxygen;

            //Remaining updates before temp reveal
            private int revealCounter;

            //0 is hidden 1 is fully vis
            private float fade;

            //previous fade pdate, (can use this to make the transition more "smooth")
            private float lastFade;



            //Convers oxygen into a charge count from 0 - 2 while reading existing static oxygen value.
           /* private static int Charges
            {
                get
                {
                    //FloorToInt discards fractionals, for example 1.8 will be one full charge Just because numbers are tricky when casting to UI
                    return Mathf.Clamp(Mathf.FloorToInt(BubbleweedEating.oxygen), 0, 2);
                }
            */

            //replacing bad static with instance properties.

            private float CurrentOxygen => _playerRef.TryGetTarget(out Player player) ? player.GetBubbleweedData().oxygen : 0f;
            private int Charges => Mathf.Clamp(Mathf.FloorToInt(CurrentOxygen), 0, 2);


            //has food meter and icon sprite creation
            //Runs once HUD part is constructred

            public BubbleweedMeter(HUD.HUD hud, FoodMeter foodMeter, Player player) : base(hud)
            {
                


                
                this._foodMeter = foodMeter;

                this._playerRef = new WeakReference<Player>(player);
                //record start amount so init does not grant charge

                lastOxygen = CurrentOxygen;

                var itemType = AbstractPhysicalObject.AbstractObjectType.BubbleGrass;

                string spriteName = ItemSymbol.SpriteNameForItem(itemType, 0);

                iconColor = ItemSymbol.ColorForItem(itemType, 0);
                //cool way to steal sprites! ^
                //2 possible charges,
                icons = new FSprite[2];

                for (int i = 0; i < icons.Length; i++)
                {
                    //starts hidden (draw) sets
                    icons[i] = new FSprite(spriteName)
                    {
                        alpha = 0f,
                    };
                    //add to container
                    hud.fContainers[1].AddChild(icons[i]);
                }








            }
            //Checks changes then updates display visibility for the most part.
            public override void Update()
            {
                base.Update();

                //save vis before changing to draw
                //think: previous vs current?
                lastFade = fade;
                //this is preferable to charges so that you can see the gradual drain of oxygen not only be notified when a charge is lost.
                //since we literally setup a visual tracking of the drain might as well make it actually accessible too.
                float oxygen = CurrentOxygen;
                if (!Mathf.Approximately(oxygen, lastOxygen))
                {
                    lastOxygen = oxygen;
                    revealCounter = RevealDuration;
                }
                //whether active check
                bool revealing = revealCounter > 0;

                if (revealing)
                {
                    revealCounter--;
                }
                //follow food meter visibility but remain visible with temp revleal.
                float targetFade = Mathf.Max(_foodMeter.fade, revealing ? 1f : 0f);

                //gradual fade works pretty good at fade, targetFade, 0.1f
                fade = Mathf.Lerp(fade, targetFade, 0.1f);

                //follow game hud hide (helps with bugs)
                if (hud.HideGeneralHud)
                {
                    fade = 0f;
                }














            }
            //pos and color for existing sprites for frame.
            //timestacker is importnat for inbetween game updates.

            public override void Draw(float timeStacker)
            {
                base.Draw(timeStacker);

                //follow food meter screen pos, first icon shares x coordinate.
                Vector2 position = _foodMeter.DrawPos(timeStacker);
                //row above food
                position.y += HeightAboveFood;

                //should keep updates smooth.
                float alpha = hud.HideGeneralHud ? 0f : Mathf.Lerp(lastFade, fade, timeStacker);

                for (int i = 0; i < icons.Length; i++)
                {

                    //Each icon is one unit of stored oxygen, the second drains first.
                    float remaining = Mathf.Clamp01(CurrentOxygen - i);

                    icons[i].x = position.x + i * IconSpacing;
                    icons[i].y = position.y;

                    //gradual dimming as oxygen drains very cool implementation keep 0.7f here
                    icons[i].color = Color.Lerp(Color.Lerp(iconColor, Color.black, 0.7f), iconColor, remaining);

                    icons[i].alpha = alpha * Mathf.Lerp(0.3f, 1f, remaining);




                }
            }

            //used to clear sprites created by hud.
            public override void ClearSprites()
            {
                base.ClearSprites();

                for (int i = 0; i < icons.Length; i++)
                {
                    icons[i].RemoveFromContainer();
                }
            }





        }
    }
}
