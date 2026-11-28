using System.Collections.Generic;
using BlockIslandRace.Core;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace BlockIslandRace
{
    internal static class MobNet
    {
        internal const byte EventCode = 176;
        internal const byte Kill = 1;
        internal const byte Explode = 2;
        internal const byte Blink = 3;

        internal static void Send(byte action, int piece, int slot, int extra = 0)
        {
            try
            {
                if (!PhotonNetwork.InRoom) return;
                PhotonNetwork.RaiseEvent(
                    EventCode,
                    new object[] { action, piece, slot, extra },
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others },
                    SendOptions.SendReliable);
            }
            catch { }
        }

        internal static void OnEvent(EventData photonEvent)
        {
            if (photonEvent == null || photonEvent.Code != EventCode) return;
            var data = photonEvent.CustomData as object[];
            if (data == null || data.Length < 3) return;
            byte action = System.Convert.ToByte(data[0]);
            int piece = System.Convert.ToInt32(data[1]);
            int slot = System.Convert.ToInt32(data[2]);
            int extra = data.Length > 3 ? System.Convert.ToInt32(data[3]) : 0;
            MobDirector.ApplyNet(action, piece, slot, extra);
        }
    }

    internal static class MobDirector
    {
        private static readonly List<MobActor> Live = new List<MobActor>();
        private static readonly MobKind[] Weighted =
        {
            MobKind.Zombie, MobKind.Zombie, MobKind.Zombie, MobKind.Zombie,
            MobKind.Creeper, MobKind.Creeper, MobKind.Creeper, MobKind.Creeper,
            MobKind.Skeleton, MobKind.Skeleton, MobKind.Skeleton, MobKind.Skeleton,
            MobKind.Skeleton, MobKind.Skeleton, MobKind.Skeleton,
            MobKind.Enderman, MobKind.Enderman, MobKind.Enderman,
            MobKind.Golem, MobKind.Golem, MobKind.Golem,
            MobKind.Villager
        };

        internal static void End()
        {
            Live.Clear();
        }

        internal static void Tick()
        {
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                if (Live[i] == null) Live.RemoveAt(i);
            }
        }

        internal static void SpawnOnPiece(Transform piece, Transform marker, Bounds lb, int index, int layer, int seed)
        {
            // 起点 + 第一段不刷：开局同帧不要造几十个网格/碰撞体。
            if (index <= 1 || piece == null || marker == null) return;
            int n = Count(index, seed);
            if (index <= 3) n = n > 2 ? 2 : n;
            for (int slot = 0; slot < n; slot++)
            {
                var kind = Weighted[(int)(Rng.Hash(index, slot, 9, seed) % (uint)Weighted.Length)];
                Vector3 hit = Vector3.zero;
                bool placed = false;
                for (int attempt = 0; attempt < 6 && !placed; attempt++)
                {
                    float x = (Rng.F(index, slot, 3 + attempt, seed) - 0.5f) * lb.size.x * 0.55f;
                    float z = (Rng.F(index, slot, 11 + attempt, seed) - 0.5f) * lb.size.z * 0.6f;
                    if (BlockWorld.GroundPoint(piece, new Vector3(x, 0f, z), lb, out hit))
                        placed = true;
                }
                if (!placed && !BlockWorld.GroundPoint(piece, Vector3.zero, lb, out hit))
                    continue;
                var go = MobFactory.Build(kind, layer);
                go.transform.SetParent(piece, false);
                go.transform.localPosition = hit;
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var actor = go.AddComponent<MobActor>();
                actor.Setup(kind, index, slot, layer, piece, lb);
                Live.Add(actor);
            }
        }

        internal static void ApplyNet(byte action, int piece, int slot, int extra)
        {
            var actor = Find(piece, slot);
            if (actor == null || actor.Dead) return;
            if (action == MobNet.Kill) actor.Kill(false);
            else if (action == MobNet.Explode) actor.Explode(false);
            else if (action == MobNet.Blink) actor.ApplyBlink(extra / 100f);
        }

        private static MobActor Find(int piece, int slot)
        {
            for (int i = 0; i < Live.Count; i++)
            {
                var a = Live[i];
                if (a != null && a.Piece == piece && a.Slot == slot) return a;
            }
            return null;
        }

        private static int Count(int index, int seed)
        {
            string d = BlockIslandPlugin.MobDensity != null ? BlockIslandPlugin.MobDensity.Value : "中";
            float roll = Rng.F(index, 2, 2, seed);
            if (d == "少") return roll < 0.4f ? 3 : 2;
            if (d == "多") return roll < 0.55f ? 7 : 5;
            if (d == "超多") return roll < 0.5f ? 10 : 8;
            return roll < 0.5f ? 5 : 4;
        }
    }
}
