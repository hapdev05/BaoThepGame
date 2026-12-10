namespace BaoThep
{
    public enum WeaponKind { Normal, Spread, Machine, Laser, Rocket }

    public enum PickupKind { Spread, Machine, Laser, Rocket, Life }

    /// <summary>Thong so 1 loai sung. Mau dan ve bang PixelSprites.</summary>
    public readonly struct WeaponSpec
    {
        public readonly char letter;
        public readonly float cooldown;     // giay giua 2 lan ban (giu phim = ban lien tuc)
        public readonly float speed;        // don vi/giay
        public readonly int damage;
        public readonly int count;          // so vien moi lan ban
        public readonly float spreadDeg;    // goc giua 2 vien canh nhau
        public readonly bool pierce;        // xuyen qua quai
        public readonly float explodeRadius;
        public readonly float accel;

        public WeaponSpec(char letter, float cooldown, float speed, int damage, int count = 1, float spreadDeg = 0,
            bool pierce = false, float explodeRadius = 0, float accel = 0)
        {
            this.letter = letter; this.cooldown = cooldown; this.speed = speed; this.damage = damage; this.count = count;
            this.spreadDeg = spreadDeg; this.pierce = pierce; this.explodeRadius = explodeRadius; this.accel = accel;
        }
    }

    public static class Weapons
    {
        public static WeaponSpec Get(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Spread: return new WeaponSpec('T', 0.26f, 15f, 1, 5, 12f);
                case WeaponKind.Machine: return new WeaponSpec('H', 0.075f, 20f, 1);
                case WeaponKind.Laser: return new WeaponSpec('L', 0.3f, 30f, 3, pierce: true);
                case WeaponKind.Rocket: return new WeaponSpec('R', 0.5f, 8f, 4, explodeRadius: 1.8f, accel: 30f);
                default: return new WeaponSpec('N', 0.16f, 18f, 1);
            }
        }

        public static string Name(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Spread: return "SÚNG TỎA";
                case WeaponKind.Machine: return "LIÊN THANH";
                case WeaponKind.Laser: return "LASER";
                case WeaponKind.Rocket: return "TÊN LỬA";
                default: return "SÚNG THƯỜNG";
            }
        }

        /// <summary>Ky tu tren ban do '1'..'5' -> loai vat pham.</summary>
        public static bool TryPodKind(char c, out PickupKind kind)
        {
            kind = PickupKind.Spread;
            if (c < '1' || c > '5')
                return false;
            kind = (PickupKind)(c - '1');
            return true;
        }

        public static char BadgeLetter(PickupKind k) =>
            k == PickupKind.Life ? '+' : Get(ToWeapon(k)).letter;

        public static WeaponKind ToWeapon(PickupKind k)
        {
            switch (k)
            {
                case PickupKind.Spread: return WeaponKind.Spread;
                case PickupKind.Machine: return WeaponKind.Machine;
                case PickupKind.Laser: return WeaponKind.Laser;
                case PickupKind.Rocket: return WeaponKind.Rocket;
                default: return WeaponKind.Normal;
            }
        }
    }

    /// <summary>Mang va diem (logic thuan, de test). Cu 20.000 diem them 1 mang.</summary>
    public class ScoreKeeper
    {
        public const int StartLives = 3;
        public const int ExtendEvery = 20000;

        public int Score { get; private set; }
        public int Lives { get; private set; }
        int nextExtend;

        public ScoreKeeper(int lives = StartLives) => Reset(lives);

        public void Reset(int lives = StartLives)
        {
            Score = 0;
            Lives = lives;
            nextExtend = ExtendEvery;
        }

        /// <returns>so mang duoc thuong</returns>
        public int Add(int points)
        {
            Score += points;
            int gained = 0;
            while (Score >= nextExtend)
            {
                Lives++;
                gained++;
                nextExtend += ExtendEvery;
            }
            return gained;
        }

        public void AddLife() => Lives++;

        /// <returns>true neu con mang de choi tiep</returns>
        public bool LoseLife()
        {
            Lives = System.Math.Max(0, Lives - 1);
            return Lives > 0;
        }
    }
}
