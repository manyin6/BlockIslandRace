using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace BlockIslandRace
{
    internal enum MobKind : byte
    {
        Creeper, Zombie, Skeleton, Enderman, Golem, Villager
    }

    internal static class MobSfx
    {
        private static readonly Dictionary<string, List<AudioClip>> Clips = new Dictionary<string, List<AudioClip>>();
        private static readonly Dictionary<string, string[]> Files = new Dictionary<string, string[]>
        {
            { "creeper.hiss", new[] { "苦力怕_点燃_fuse.mp3" } },
            { "creeper.boom", new[] { "爆炸_explode1.mp3", "爆炸_explode2.mp3", "爆炸_explode3.mp3", "爆炸_explode4.mp3" } },
            { "creeper.hurt", new[] { "苦力怕_叫声_say1.mp3", "苦力怕_叫声_say2.mp3" } },
            { "creeper.death", new[] { "苦力怕_死亡_death.mp3" } },
            { "zombie.groan", new[] { "僵尸_叫声_say1.mp3", "僵尸_叫声_say2.mp3" } },
            { "zombie.hurt", new[] { "僵尸_受伤_hurt1.mp3" } },
            { "zombie.death", new[] { "僵尸_死亡_death.mp3" } },
            { "skeleton.rattle", new[] { "骷髅_叫声_say1.mp3", "骷髅_叫声_say2.mp3" } },
            { "skeleton.shoot", new[] { "凋灵_射击_shoot.mp3" } },
            { "skeleton.hurt", new[] { "骷髅_受伤_hurt1.mp3" } },
            { "skeleton.death", new[] { "骷髅_死亡_death.mp3" } },
            { "enderman.idle", new[] { "末影人_闲置_idle1.mp3", "末影人_闲置_idle2.mp3" } },
            { "enderman.blink", new[] { "末影人_传送_portal.mp3" } },
            { "enderman.scare", new[] { "末影人_尖叫_scream1.mp3", "末影人_尖叫_scream2.mp3", "末影人_凝视_stare.mp3" } },
            { "enderman.hurt", new[] { "末影人_受伤_hit1.mp3" } },
            { "enderman.death", new[] { "末影人_死亡_death.mp3" } },
            { "golem.hit", new[] { "监守者_攻击_attack_impact_1.mp3" } },
            { "golem.hurt", new[] { "劫掠兽_受伤_hurt1.mp3" } },
            { "golem.death", new[] { "劫掠兽_死亡_death1.mp3" } },
            { "villager.hrm", new[] { "女巫_闲置_ambient1.mp3" } },
            { "villager.hurt", new[] { "女巫_受伤_hurt1.mp3" } },
            { "villager.death", new[] { "女巫_死亡_death1.mp3" } },
            { "mob.hurt", new[] { "僵尸_受伤_hurt1.mp3" } },
        };

        internal static void Attach(GameObject go, AudioSource src)
        {
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 2f;
            src.maxDistance = 22f;
            src.playOnAwake = false;
            src.dopplerLevel = 0f;
        }

        internal static void Play(AudioSource src, string key)
        {
            if (src == null || BlockIslandPlugin.MobSfxOn == null || !BlockIslandPlugin.MobSfxOn.Value) return;
            var clip = Pick(key);
            if (clip != null) src.PlayOneShot(clip, 0.9f);
        }

        internal static void PlayAt(Vector3 pos, string key)
        {
            if (BlockIslandPlugin.MobSfxOn == null || !BlockIslandPlugin.MobSfxOn.Value) return;
            var clip = Pick(key);
            if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, 0.95f);
        }

        internal static string HurtKey(MobKind kind)
        {
            switch (kind)
            {
                case MobKind.Creeper: return "creeper.hurt";
                case MobKind.Zombie: return "zombie.hurt";
                case MobKind.Skeleton: return "skeleton.hurt";
                case MobKind.Enderman: return "enderman.hurt";
                case MobKind.Golem: return "golem.hurt";
                default: return "villager.hurt";
            }
        }

        internal static string DeathKey(MobKind kind)
        {
            switch (kind)
            {
                case MobKind.Creeper: return "creeper.death";
                case MobKind.Zombie: return "zombie.death";
                case MobKind.Skeleton: return "skeleton.death";
                case MobKind.Enderman: return "enderman.death";
                case MobKind.Golem: return "golem.death";
                default: return "villager.death";
            }
        }

        private static AudioClip Pick(string key)
        {
            if (!Clips.TryGetValue(key, out var list) || list == null || list.Count == 0) return null;
            if (list.Count == 1) return list[0];
            return list[UnityEngine.Random.Range(0, list.Count)];
        }

        internal static IEnumerator Preload()
        {
            var nameToPath = IndexFiles();
            int ok = 0, miss = 0;
            foreach (var kv in Files)
            {
                foreach (var name in kv.Value)
                {
                    if (!nameToPath.TryGetValue(name, out var path))
                    {
                        miss++;
                        BlockIslandPlugin.Warn("[BlockIsland] sfx missing: " + name);
                        continue;
                    }
                    var clip = default(AudioClip);
                    yield return LoadMp3(path, clipHolder => clip = clipHolder);
                    if (clip == null)
                    {
                        miss++;
                        BlockIslandPlugin.Warn("[BlockIsland] sfx load failed: " + name);
                        continue;
                    }
                    clip.name = "BlockIsland_" + Path.GetFileNameWithoutExtension(name);
                    UnityEngine.Object.DontDestroyOnLoad(clip);
                    if (!Clips.TryGetValue(kv.Key, out var list))
                    {
                        list = new List<AudioClip>();
                        Clips[kv.Key] = list;
                    }
                    list.Add(clip);
                    ok++;
                }
            }
            BlockIslandPlugin.Log("[BlockIsland] sfx loaded " + ok + " (miss " + miss + ")");
        }

        private static IEnumerator LoadMp3(string path, Action<AudioClip> done)
        {
            string uri = new Uri(path).AbsoluteUri;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                var dh = req.downloadHandler as DownloadHandlerAudioClip;
                if (dh != null) dh.streamAudio = false;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    done(null);
                    yield break;
                }
                done(DownloadHandlerAudioClip.GetContent(req));
            }
        }

        private static Dictionary<string, string> IndexFiles()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var roots = new List<string>();
            try
            {
                string plugin = Path.GetDirectoryName(typeof(BlockIslandPlugin).Assembly.Location);
                if (!string.IsNullOrEmpty(plugin))
                    roots.Add(Path.Combine(plugin, "sfx"));
            }
            catch { }
            roots.Add(@"D:\音效\MC怪物音效");
            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                string[] files;
                try { files = Directory.GetFiles(root, "*.mp3", SearchOption.AllDirectories); }
                catch { continue; }
                foreach (var f in files)
                {
                    string name = Path.GetFileName(f);
                    if (!map.ContainsKey(name)) map[name] = f;
                }
            }
            return map;
        }
    }
}
