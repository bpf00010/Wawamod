using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using UnityEngine;

namespace TheResilient
{
    public static class GlobalFlood


    {
        //rooms stay baseline for 20% then flood to 85 by 95% of cycle for now.
        //may need to incase flood start to see.
        private const float FloodStartCycle = 0.00f;
        private const float FloodEndCycle = 0.65f;
        private const float MinFloodHeight = 0.20f;
        private const float MaxFloodHeight = 0.85f;

        //40 ticks 
        private const float DrainDelayTicks = 800f;
        private const float DrainDurationTicks = 14400f; //6min 



        private const bool FloodInsideRooms = false;



        private static Hook floodLevelHook;
        private delegate float orig_FloodLevel(RoomRain self);

        public static void Enable()
        {
            On.Room.Loaded += Room_Loaded;
            On.RoomRain.Update += RoomRain_Update;



            MethodInfo floodLevelMethod = typeof(RoomRain).GetProperty("FloodLevel", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            
            //create hook if method exist/hook not created then function to override the flood level.
            if (floodLevelMethod != null && floodLevelHook == null)
            {
                floodLevelHook = new Hook(floodLevelMethod, (Func<orig_FloodLevel, RoomRain, float>)RoomRain_FloodLevel);

            }
            
         

        }

        public static void Disable()
        {
            On.Room.Loaded -= Room_Loaded;
            On.RoomRain.Update -= RoomRain_Update;

            floodLevelHook?.Dispose();
            floodLevelHook = null;
        }

        //same usual campaign checks
        private static bool IsResilientCampaign(RainWorldGame game)
        {
            return game != null && game.IsStorySession && game.StoryCharacter != null && game.StoryCharacter.Equals(TheResilientMain.ResilientName);

        }
        private static bool ShouldFloodRoom(Room room)
        {
            if (room == null || !IsResilientCampaign(room.game))
            {
                return false;
            }
            if ((room.abstractRoom.shelter && !room.world.brokenShelters[room.abstractRoom.shelterIndex]) || room.IsGateRoom())
            {
                return false;
            }

            if(!FloodInsideRooms && room.roomSettings.DangerType == RoomRain.DangerType.None)

            {
                return false;
            } 


            return true;


        }



        private static void Room_Loaded(On.Room.orig_Loaded orig, Room self)
        {
            if (ShouldFloodRoom(self))
            {
                self.water = true;


                if (self.roomSettings.DangerType == RoomRain.DangerType.Rain)
                {
                    self.roomSettings.DangerType = RoomRain.DangerType.FloodAndRain;


                }
                else if (self.roomSettings.DangerType == RoomRain.DangerType.None)
                {
                    self.roomSettings.DangerType = RoomRain.DangerType.Flood;
                }
            }

            orig(self);
        }


        private static float RoomRain_FloodLevel(orig_FloodLevel orig, RoomRain self)
        {
            float baseTarget = orig(self);


            if (self.room == null || self.room.waterObject == null || !ShouldFloodRoom(self.room))
            {
                return baseTarget;
            }



            /*float cycleT = Mathf.InverseLerp(FloodStartCycle, FloodEndCycle, self.room.world.rainCycle.CycleProgression);
            float heightFrac = Mathf.Lerp(MinFloodHeight, MaxFloodHeight, cycleT);

            float minLevel = self.room.waterObject.originalWaterLevel;
            float maxLevel = self.room.PixelHeight + 40f;

            float customLev = Mathf.Lerp(minLevel, maxLevel, heightFrac);


            //see if this will allow vanilla flooding for deathrain to be even more extreme.
            return Mathf.Max(baseTarget, customLev);

            */ 
            //old flood only code above saving just in case ^

            RainCycle rc = self.room.world.rainCycle;

            
            float riseT = Mathf.InverseLerp(FloodStartCycle, FloodEndCycle, rc.CycleProgression);
            
            float drainStart = rc.cycleLength + DrainDelayTicks;
            float drainT = Mathf.InverseLerp(drainStart, drainStart + DrainDurationTicks, rc.timer);
            
            float targetFrac = Mathf.Lerp(MinFloodHeight, MaxFloodHeight, riseT);
            float heightFrac = Mathf.Lerp(targetFrac, 0f, drainT);

            float minLevel = self.room.waterObject.originalWaterLevel;
            float maxLevel = self.room.PixelHeight + 40f;

            float customLev = Mathf.Lerp(minLevel, maxLevel, heightFrac);

            float combined = Mathf.Max(baseTarget, customLev);
            return drainT > 0f ? Mathf.Lerp(combined, customLev, drainT) : combined;

            
        }

        private static void RoomRain_Update(On.RoomRain.orig_Update orig, RoomRain self, bool eu)
        {
            orig (self, eu);

            if (self.room == null || self.room.waterObject == null || !ShouldFloodRoom(self.room)) return;

            //RoomRain.Update doesnt lerp during TimeUntilRain > 0 when default level < 0 accounts for dry rooms, handles lerp.
            if (self.room.defaultWaterLevel < 0 && self.room.world.rainCycle.TimeUntilRain > 0 && self.room.game.globalRain.drainWorldFlood == 0f)
            {
               self.room.waterObject.fWaterLevel = Mathf.Lerp(self.room.waterObject.fWaterLevel, self.FloodLevel, 0.2f);

            }

           

        }



    }
}