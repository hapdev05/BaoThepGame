using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Vi tri cac khung hinh nhan vat/quai/boss trong sheet (do bang Tools/AssetPipeline, xem anh trong Assets/Art).
    /// Tat ca sheet goc deu quay mat sang PHAI; quay trai bang flipX.
    /// </summary>
    public static class SpriteDefs
    {
        // ---- Nhan vat chinh: 5 khung dung 48x48, chan o day khung ----
        public static readonly Frame[] HeroIdle = Row(Sheet.Hero, 0, 48, new[] { 0, 48, 96, 144, 192 }, 48, (w) => w * 0.5f);

        // ---- Dong tac (Tools/ArtSource/Player -> pipeline hero_strip): 6 o 64x64, tam than giua o, chan cach day 1px ----
        static readonly int[] StripX = { 0, 64, 128, 192, 256, 320 };
        public static readonly Frame[] HeroRun = Row(Sheet.HeroRun, 0, 64, StripX, 64, w => w * 0.5f);
        /// <summary>Nhay: 0 lay da, 1 bat len, 2 cuon tron, 3 lon nguoc, 4 roi, 5 tiep dat. Pivot o tam khung (de xoay).</summary>
        public static readonly Frame[] HeroJump =
        {
            Frame.Center(Sheet.HeroJump, 0, 0, 64, 64), Frame.Center(Sheet.HeroJump, 64, 0, 64, 64), Frame.Center(Sheet.HeroJump, 128, 0, 64, 64),
            Frame.Center(Sheet.HeroJump, 192, 0, 64, 64), Frame.Center(Sheet.HeroJump, 256, 0, 64, 64), Frame.Center(Sheet.HeroJump, 320, 0, 64, 64),
        };
        /// <summary>Ban (ngoi / cheo len / thang len / chi xuong): khung 1 va 4 co lua nong, 2 va 5 co khoi.</summary>
        public static readonly Frame[] HeroCrouchShoot = Row(Sheet.HeroCrouchShoot, 0, 64, StripX, 64, w => w * 0.5f);
        public static readonly Frame[] HeroAim45 = Row(Sheet.HeroAim45, 0, 64, StripX, 64, w => w * 0.5f);
        public static readonly Frame[] HeroAim90 = Row(Sheet.HeroAim90, 0, 64, StripX, 64, w => w * 0.5f);
        public static readonly Frame[] HeroAim270 = Row(Sheet.HeroAim270, 0, 64, StripX, 64, w => w * 0.5f);
        /// <summary>Dung ban ngang (TAM: pipeline ghep than tren ngoi ban + chan dung cua dai 45).</summary>
        public static readonly Frame[] HeroStandShoot = Row(Sheet.HeroStandShoot, 0, 64, StripX, 64, w => w * 0.5f);

        /// <summary>Dau nong sung trong cac khung ban (px tinh tu chan, huong mat sang phai).</summary>
        public static readonly Vector2 MuzzleCrouch = new Vector2(14f, 23f), Muzzle45 = new Vector2(10f, 42f),
            Muzzle90 = new Vector2(2f, 44f), Muzzle270 = new Vector2(8f, 17f), MuzzleStand = new Vector2(14f, 33f);

        // ---- Linh giap (Minh/asset/player.png): moi hang 8 khung, cung day ----
        static readonly int[,] ArmorIdleX = { { 134, 31 }, { 233, 28 }, { 330, 32 }, { 431, 30 }, { 532, 30 }, { 632, 32 }, { 732, 29 }, { 830, 33 } };
        static readonly int[,] ArmorRunX = { { 124, 43 }, { 221, 40 }, { 321, 42 }, { 420, 44 }, { 521, 42 }, { 625, 44 }, { 727, 37 }, { 831, 33 } };
        static readonly int[,] ArmorRollX = { { 135, 31 }, { 227, 31 }, { 324, 32 }, { 435, 22 }, { 533, 24 }, { 627, 36 }, { 732, 27 }, { 830, 32 } };
        static readonly int[,] ArmorShootX = { { 133, 49 }, { 234, 45 }, { 331, 64 }, { 433, 58 }, { 533, 60 }, { 633, 64 }, { 733, 60 }, { 832, 51 } };
        static readonly int[,] ArmorDeathX = { { 135, 33 }, { 234, 27 }, { 326, 35 }, { 422, 46 }, { 520, 54 }, { 622, 60 }, { 721, 59 }, { 821, 68 } };

        public static readonly Frame[] ArmorIdle = Band(Sheet.SoldierArmor, ArmorIdleX, 7, 34, w => w * 0.5f);
        public static readonly Frame[] ArmorRun = Band(Sheet.SoldierArmor, ArmorRunX, 48, 37, w => w - 16f);
        public static readonly Frame[] ArmorRoll = Band(Sheet.SoldierArmor, ArmorRollX, 94, 34, w => w * 0.5f);
        public static readonly Frame[] ArmorShoot = Band(Sheet.SoldierArmor, ArmorShootX, 136, 39, w => 16f);
        public static readonly Frame[] ArmorDeath = Band(Sheet.SoldierArmor, ArmorDeathX, 226, 40, w => 16f);

        // ---- Linh ao phao (Duy/Map3/Mob3.png) ----
        public static readonly Frame[] ParkaIdle =
        {
            new Frame(Sheet.SoldierParka, 12, 27, 38, 44, 19, 0),
            new Frame(Sheet.SoldierParka, 56, 27, 36, 44, 18, 0),
        };
        public static readonly Frame ParkaAim = new Frame(Sheet.SoldierParka, 97, 27, 39, 44, 16, 0);
        public static readonly Frame ParkaShoot = new Frame(Sheet.SoldierParka, 136, 27, 49, 44, 16, 0);
        public static readonly Frame ParkaDeath = new Frame(Sheet.SoldierParka, 185, 27, 40, 44, 20, 0);

        // ---- Thap sung (space_obstacles), loi phao dai (den bao dong icebase) ----
        public static readonly Frame Turret = Frame.BottomCenter(Sheet.SpaceObstacles, 224, 5, 42, 38);
        public static readonly Frame Core = Frame.Center(Sheet.IceBaseTiles, 242, 191, 19, 26);
        public static readonly Frame WallBlock = Frame.TopLeft(Sheet.JungleTiles, 410, 189, 48, 46);

        // ---- Boss xe tang bang (Duy/Map3/Boss3.png): pivot giua banh xich ----
        public static readonly Frame TankIdle = new Frame(Sheet.IceTank, 5, 13, 111, 87, 54, 0);
        public static readonly Frame TankCharge = new Frame(Sheet.IceTank, 130, 16, 98, 84, 45, 0);
        public static readonly Frame TankFire = new Frame(Sheet.IceTank, 230, 9, 126, 91, 50, 0);
        public static readonly Frame TankDamaged = new Frame(Sheet.IceTank, 351, 5, 97, 95, 47, 0);

        // ---- Boss Robot AI (Dat/Boss/Robo_AI.png): pivot giua than ----
        public static readonly Frame RoboSmug = new Frame(Sheet.RoboAI, 10, 33, 86, 99, 42.5f, 52);
        public static readonly Frame RoboSmile = new Frame(Sheet.RoboAI, 108, 29, 88, 91, 43.5f, 45);
        public static readonly Frame RoboAngry = new Frame(Sheet.RoboAI, 209, 21, 85, 111, 42, 53);
        public static readonly Frame RoboRound = new Frame(Sheet.RoboAI, 306, 29, 87, 111, 43, 63);
        public static readonly Frame RoboFlat = new Frame(Sheet.RoboAI, 407, 32, 87, 100, 43, 52);

        // ---- Nen vu tru (dai tinh van trong space_bridge) ----
        public static readonly Frame Nebula = Frame.TopLeft(Sheet.SpaceBridge, 0, 122, 371, 50);

        // ---- Boss UFO (Dat/Boss/UFO.png): 12 khung, pivot giua dia bay ----
        public static readonly Frame[] UfoIdle =
        {
            Frame.Center(Sheet.Ufo, 3, 170, 86, 64), Frame.Center(Sheet.Ufo, 94, 170, 88, 65), Frame.Center(Sheet.Ufo, 188, 170, 86, 65),
            Frame.Center(Sheet.Ufo, 280, 170, 87, 65), Frame.Center(Sheet.Ufo, 373, 170, 87, 65), Frame.Center(Sheet.Ufo, 466, 170, 85, 65),
        };
        public static readonly Frame[] UfoAttack =
        {
            Frame.Center(Sheet.Ufo, 3, 85, 85, 63), Frame.Center(Sheet.Ufo, 95, 77, 87, 71), Frame.Center(Sheet.Ufo, 188, 77, 86, 68),
            Frame.Center(Sheet.Ufo, 280, 75, 87, 68), Frame.Center(Sheet.Ufo, 373, 75, 87, 67), Frame.Center(Sheet.Ufo, 466, 76, 84, 69),
        };

        // ---- Boss Vua bang (Giang/Boss map 2.png): sheet nho (~58px) -> phong to x2 khi choi ----
        public static readonly Frame[] IceKingIdle =
        {
            new Frame(Sheet.IceKing, 14, 22, 61, 60, 30, 0), new Frame(Sheet.IceKing, 82, 25, 60, 57, 30, 0),
            new Frame(Sheet.IceKing, 148, 26, 48, 56, 24, 0), new Frame(Sheet.IceKing, 201, 23, 57, 59, 28, 0),
        };
        public static readonly Frame[] IceKingAngry =
        {
            new Frame(Sheet.IceKing, 7, 254, 49, 54, 24, 0), new Frame(Sheet.IceKing, 68, 261, 55, 50, 27, 0),
            new Frame(Sheet.IceKing, 138, 265, 49, 46, 24, 0), new Frame(Sheet.IceKing, 201, 266, 47, 45, 23, 0),
        };
        public static readonly Frame IceKingCast = new Frame(Sheet.IceKing, 360, 182, 59, 59, 25, 0);
        public static readonly Frame IceKingLance = new Frame(Sheet.IceKing, 5, 177, 118, 57, 32, 0);
        public static readonly Frame[] IceKingDeath =
        {
            new Frame(Sheet.IceKing, 271, 277, 69, 34, 34, 0), new Frame(Sheet.IceKing, 342, 286, 74, 26, 37, 0),
            new Frame(Sheet.IceKing, 427, 296, 69, 20, 34, 0), new Frame(Sheet.IceKing, 503, 297, 64, 23, 32, 0),
        };
        public static readonly Frame IcePillar = Frame.BottomCenter(Sheet.IceKing, 153, 320, 60, 66);
        public static readonly Frame IceWave = Frame.Center(Sheet.IceKing, 298, 348, 65, 34);

        // ---- Golem phe tich 3 giai doan (Duy/Map4/Boss+Mob.png) + linh da ----
        public static readonly Frame RuinsGolem1 = new Frame(Sheet.RuinsGolem, 66, 72, 224, 160, 92, 0);
        public static readonly Frame RuinsGolem2 = new Frame(Sheet.RuinsGolem, 363, 50, 207, 182, 100, 0);
        public static readonly Frame RuinsGolem3 = new Frame(Sheet.RuinsGolem, 649, 74, 192, 158, 92, 0);
        public static readonly Frame RockSoldier = new Frame(Sheet.RuinsGolem, 18, 310, 81, 75, 34, 0);

        // ---- Golem dung nham (Giang/Boss map 1.png): phong to x2 ----
        public static readonly Frame[] LavaIdle =
        {
            Frame.BottomCenter(Sheet.LavaGolem, 8, 72, 72, 70), Frame.BottomCenter(Sheet.LavaGolem, 90, 73, 76, 69),
            Frame.BottomCenter(Sheet.LavaGolem, 176, 73, 75, 69), Frame.BottomCenter(Sheet.LavaGolem, 257, 76, 77, 66),
        };
        public static readonly Frame LavaSlam = Frame.BottomCenter(Sheet.LavaGolem, 339, 87, 82, 55);
        public static readonly Frame LavaErupt = Frame.BottomCenter(Sheet.LavaGolem, 423, 54, 91, 93);
        public static readonly Frame LavaShield = Frame.BottomCenter(Sheet.LavaGolem, 363, 165, 87, 103);
        public static readonly Frame[] LavaDeath =
        {
            Frame.BottomCenter(Sheet.LavaGolem, 456, 197, 91, 74), Frame.BottomCenter(Sheet.LavaGolem, 557, 224, 121, 51),
            Frame.BottomCenter(Sheet.LavaGolem, 684, 222, 128, 54),
        };

        // ---- Nen thanh pho neon (Minh): anh nho 160x107, phong to x3 khi dung ----
        public static readonly Frame NeonFar = new Frame(Sheet.NeonBgFar, 0, 0, 160, 107, 0, 0);
        public static readonly Frame NeonMid = new Frame(Sheet.NeonBgMid, 0, 0, 160, 107, 0, 0);

        public static Frame[] AllActorFrames()
        {
            var list = new System.Collections.Generic.List<Frame>();
            list.AddRange(HeroIdle); list.AddRange(HeroRun); list.AddRange(HeroJump); list.AddRange(HeroCrouchShoot);
            list.AddRange(HeroAim45); list.AddRange(HeroAim90); list.AddRange(HeroAim270); list.AddRange(HeroStandShoot); list.AddRange(ArmorIdle); list.AddRange(ArmorRun); list.AddRange(ArmorRoll);
            list.AddRange(ArmorShoot); list.AddRange(ArmorDeath); list.AddRange(ParkaIdle);
            list.Add(ParkaAim); list.Add(ParkaShoot); list.Add(ParkaDeath); list.Add(Turret); list.Add(Core); list.Add(WallBlock);
            list.Add(TankIdle); list.Add(TankCharge); list.Add(TankFire); list.Add(TankDamaged);
            list.Add(RoboSmug); list.Add(RoboSmile); list.Add(RoboAngry); list.Add(RoboRound); list.Add(RoboFlat); list.Add(Nebula);
            list.AddRange(UfoIdle); list.AddRange(UfoAttack);
            list.AddRange(IceKingIdle); list.AddRange(IceKingAngry); list.Add(IceKingCast); list.Add(IceKingLance);
            list.AddRange(IceKingDeath); list.Add(IcePillar); list.Add(IceWave);
            list.Add(RuinsGolem1); list.Add(RuinsGolem2); list.Add(RuinsGolem3); list.Add(RockSoldier);
            list.AddRange(LavaIdle); list.Add(LavaSlam); list.Add(LavaErupt); list.Add(LavaShield); list.AddRange(LavaDeath);
            list.Add(NeonFar); list.Add(NeonMid);
            return list.ToArray();
        }

        static Frame[] Band(Sheet s, int[,] xw, int top, int h, System.Func<float, float> pivotX)
        {
            var f = new Frame[xw.GetLength(0)];
            for (int i = 0; i < f.Length; i++)
                f[i] = new Frame(s, xw[i, 0], top, xw[i, 1], h, Mathf.Round(pivotX(xw[i, 1])), 0);
            return f;
        }

        static Frame[] Row(Sheet s, int top, int size, int[] xs, int h, System.Func<float, float> pivotX)
        {
            var f = new Frame[xs.Length];
            for (int i = 0; i < xs.Length; i++)
                f[i] = new Frame(s, xs[i], top, size, h, pivotX(size), 0);
            return f;
        }
    }
}
