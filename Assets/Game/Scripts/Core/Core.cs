using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    public enum Team { Player, Enemy }

    /// <summary>Moi thu trung dan duoc: nguoi choi, quai, bo phan cua boss.</summary>
    public interface IDamageable
    {
        Team Team { get; }
        bool Alive { get; }
        /// <returns>true neu vien dan bi chan lai (trung muc tieu); false = dan bay xuyen qua.</returns>
        bool TakeHit(int damage, Vector2 from);
    }

    /// <summary>
    /// Dung 2 layer co san cua Unity de khoi phai sua Tag Manager:
    /// Default = dia hinh, "Ignore Raycast" = nhan vat/quai/vat pham (raycast tim mat dat khong trung chung).
    /// </summary>
    public static class Layers
    {
        public const int Terrain = 0;
        public const int Actor = 2;
        public const int TerrainMask = 1 << Terrain;
        public const int ActorMask = 1 << Actor;
    }

    public static class Order
    {
        public const int Sky = -100, Far = -60, Mid = -50, Fill = -20, Decor = -10, Terrain = 0,
            Pickup = 5, Boss = 8, Enemy = 10, Player = 20, Bullet = 30, Fx = 40;
    }

    public static class Phys
    {
        static readonly List<Collider2D> buffer = new List<Collider2D>(32);

        /// <summary>Cac collider (ke ca trigger) trong vong tron. Danh sach dung chung: doc xong moi goi tiep.</summary>
        public static List<Collider2D> Circle(Vector2 pos, float radius, int mask)
        {
            var f = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = true };
            buffer.Clear();
            Physics2D.OverlapCircle(pos, radius, f, buffer);
            return buffer;
        }

        public static List<Collider2D> Box(Vector2 center, Vector2 size, int mask)
        {
            var f = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = true };
            buffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, f, buffer);
            return buffer;
        }

        /// <summary>Mat dat cao nhat ngay duoi diem (x, fromY). null neu la vuc.</summary>
        public static float? GroundBelow(float x, float fromY, float maxDist = 40f)
        {
            var hit = Physics2D.Raycast(new Vector2(x, fromY), Vector2.down, maxDist, Layers.TerrainMask);
            return hit.collider ? hit.point.y : (float?)null;
        }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
