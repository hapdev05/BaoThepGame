using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>Trang thai 1 man dang choi: diem sinh quai (kich hoat khi camera toi), checkpoint, vung nguy hiem.</summary>
    public class LevelRuntime : MonoBehaviour
    {
        public class Marker
        {
            public char ch;
            public int col, row;
            public Vector2 pos;     // day giua o
            public bool done;
        }

        public StageDef Stage { get; private set; }
        public readonly List<Rect> hazards = new List<Rect>();
        public readonly List<Marker> markers = new List<Marker>();
        public readonly List<float> checkpoints = new List<float>();
        public Vector2 playerStart;
        public Vector2 bossAnchor;
        public bool hasBoss;
        public Transform Actors { get; private set; }

        public float Width => Stage.Width;
        public float Height => Stage.Height;

        public void Init(StageDef st)
        {
            Stage = st;
            var a = new GameObject("Actors");
            a.transform.SetParent(transform, false);
            Actors = a.transform;
            playerStart = new Vector2(3f, st.Height);
        }

        public void AddMarker(char ch, int c, int r)
        {
            var pos = Stage.CellBottomCenter(c, r);
            switch (ch)
            {
                case Legend.PlayerStart: playerStart = pos; return;
                case Legend.Checkpoint: checkpoints.Add(pos.x); return;
                case Legend.Boss: bossAnchor = pos; hasBoss = true; return;
            }
            if (Legend.IsSpawn(ch))
                markers.Add(new Marker { ch = ch, col = c, row = r, pos = pos });
            else
                Debug.LogWarning($"[BAO THEP] {Stage.id}: ky tu la '{ch}' o cot {c}, hang {r}");
        }

        public bool InHazard(Rect body)
        {
            foreach (var h in hazards)
                if (h.Overlaps(body))
                    return true;
            return false;
        }

        /// <summary>Bo qua quai nam ben trai camera (vd. choi lai tu checkpoint).</summary>
        public void SkipBefore(float x)
        {
            foreach (var m in markers)
                if (m.pos.x < x)
                    m.done = true;
        }

        public void Tick(CameraRig rig, bool bossFight)
        {
            if (bossFight)
                return;
            foreach (var m in markers)
            {
                if (m.done || m.pos.x > rig.Right + 1.5f)
                    continue;
                m.done = true;
                if (m.pos.x < rig.Left - 2f)
                    continue;
                Spawn(m, rig);
            }
        }

        void Spawn(Marker m, CameraRig rig)
        {
            switch (m.ch)
            {
                case Legend.Runner: SoldierRunner.Spawn(Actors, m.pos, -1); break;
                case Legend.Gunner: SoldierGunner.Spawn(Actors, m.pos); break;
                case Legend.Turret: Turret.Spawn(Actors, m.pos, Stage.turret); break;
                case Legend.Spawner: RunnerSpawner.Spawn(Actors, m.pos); break;
                default:
                    if (Weapons.TryPodKind(m.ch, out var kind))
                        WeaponPod.Spawn(Actors, kind, new Vector2(rig.Left - 1f, m.pos.y + Stage.CellH * 0.5f));
                    break;
            }
        }

        /// <summary>Tim cho dung an toan (co dat, khong phai vung nguy hiem) tu x0 sang phai.</summary>
        public Vector2 FindSafeGround(float x0, float x1)
        {
            for (float x = x0; x <= x1; x += 0.5f)
            {
                var y = Phys.GroundBelow(x, Height + 2f, Height + 6f);
                if (y.HasValue && !InHazard(new Rect(x - 0.6f, y.Value - 0.3f, 1.2f, 2.4f)))
                    return new Vector2(x, y.Value);
            }
            return new Vector2(x0, Height);
        }
    }
}
