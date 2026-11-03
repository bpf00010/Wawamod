using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace TheResilient
{
    public static class BubbleweedEating
    {
        //high credit goes to https://github.com/urufu765/rw-scb-TheEscort

        //https://github.com/Phacenox/SparkCat/blob/master/Chargeables.cs 

        //for inspiration for how to do this, I did not do most of this myself, I just modified it to work with my mod.


        public static float oxygen;
        //each plant adds a single charge, for 2 max.

        public static BubbleGrass target;

        private static int eatTimer;


        public static void Enable()
        {
            On.Player.GrabUpdate += GrabUpdate;
            On.Player.CanBeSwallowed += CanBeSwallowed;
        }

        private static bool IsResilient(Player player)
        {
            return player.SlugCatClass.Equals(TheResilientMain.ResilientName);
        }
        //Hopefully invoking can be swallowed will prevent them just storing in stomach in normal behavior. Then can eat.
        private static bool CanBeSwallowed(On.Player.orig_CanBeSwallowed orig, Player self, PhysicalObject item)
        {
            if (IsResilient(self) && item is BubbleGrass)
            {
                return false;
            }

            return orig(self, item);
        }

        private static void GrabUpdate(On.Player.orig_GrabUpdate orig, Player self, bool eu)
        {
            orig(self, eu);

            if (!IsResilient(self))
            {
                return;
            }


            BubbleGrass plant = null;
            int hand = -1;

            for (int i = 0; i < 2; i++)
            {
                if (self.grasps[i]?.grabbed is BubbleGrass grass)
                {
                    plant = grass;
                    hand = i;
                    break;




                }
            }

            //Hold pickup without movement, jmph throw etc.. hand switch interupts too. Just make sure you cant eat during actions essentially.
            bool canEat =
                plant != null && !plant.slatedForDeletetion &&
                self.Consious && self.input[0].pckp && !self.input[0].thrw && !self.input[0].jmp &&
                self.input[0].x == 0 && self.input[0].y == 0 &&
                self.switchHandsProcess == 0f && oxygen < 2f;

            if (!canEat || plant != target)
            {
                eatTimer = 0;
            }

            target = plant;


            if (!canEat) return;

            eatTimer++;

            //wait 30 pdates before consumption, may need to change depending.
            if (eatTimer < 30)
            {
                return;
            }

            //hopefully can just pull the eat animation from the player module without rewardding food.
            if (self.graphicsModule is PlayerGraphics graphics) graphics.BiteFly(hand);

            //Depleted plant will give a full charge (so just add 1 lol).
            oxygen = Mathf.Min(2f, oxygen + 1f);
            //here is the record for consump.

            ((AbstractConsumable)plant.abstractPhysicalObject).Consume();

            //Release the grasp then it will hopefully destroy the plant here. if not we will need to work this out elsewhere.
            while (plant.grabbedBy.Count > 0)
            {
                Creature.Grasp holder = plant.grabbedBy[0];
                holder.grabber.ReleaseGrasp(holder.graspUsed);
            }

            plant.Destroy();

            target = null;
            eatTimer = 0;




        }









    }
}



