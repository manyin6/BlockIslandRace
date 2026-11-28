using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BlockIslandRace
{
    internal sealed class MobActor : MonoBehaviour
    {
        internal MobKind Kind;
        internal int Piece;
        internal int Slot;
        internal bool Dead;

        private int _hp;
        private float _hiss;
        private float _nextShot;
        private float _engageAt = -1f;
        private float _nextPunch;
        private float _invuln;
        private int _blinks;
        private float _walkSign = 1f;
        private float _idleSfx;
        private float _nextPuff;
        private BoxCollider _col;
        private AudioSource _audio;
        private Transform _piece;
        private Bounds _lb;
        private bool _exploding;
        private MeshRenderer[] _rends;
        private Material[] _ownedMats;
        private Transform _legL, _legR, _armL, _armR;
        private Transform _legFL, _legFR, _legBL, _legBR;
        private static readonly Dictionary<int, float> VillagerHurtAt = new Dictionary<int, float>();

        internal void Setup(MobKind kind, int piece, int slot, int layer, Transform pieceTf, Bounds lb)
        {
            Kind = kind;
            Piece = piece;
            Slot = slot;
            _piece = pieceTf;
            _lb = lb;
            _hp = MaxHp(kind);
            Vector3 size = MobFactory.ColliderSize(kind);
            _col = gameObject.AddComponent<BoxCollider>();
            float fat = kind == MobKind.Golem ? 1.35f : 1.15f;
            _col.size = size * fat;
            _col.center = new Vector3(0f, size.y * 0.5f, 0f);
            // 铁傀儡是实心墙，其它仍是 trigger 以免把车卡死。
            _col.isTrigger = kind != MobKind.Golem;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.detectCollisions = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _audio = gameObject.AddComponent<AudioSource>();
            MobSfx.Attach(gameObject, _audio);
            _rends = GetComponentsInChildren<MeshRenderer>(true);
            _legL = transform.Find("legL");
            _legR = transform.Find("legR");
            _armL = transform.Find("armL");
            _armR = transform.Find("armR");
            _legFL = transform.Find("legFL");
            _legFR = transform.Find("legFR");
            _legBL = transform.Find("legBL");
            _legBR = transform.Find("legBR");
            _nextShot = Time.time + 0.4f + slot * 0.15f;
            _nextPunch = Time.time + 0.35f;
            _idleSfx = Time.time + 1.2f + slot;
            _walkSign = -1f;
        }

        private static int MaxHp(MobKind kind)
        {
            switch (kind)
            {
                case MobKind.Golem: return 14;
                case MobKind.Enderman: return 8;
                case MobKind.Skeleton: return 6;
                case MobKind.Zombie: return 6;
                case MobKind.Creeper: return 4;
                default: return 2;
            }
        }

        private void Update()
        {
            if (Dead || _exploding) return;
            if (_invuln > 0f) _invuln -= Time.deltaTime;

            RaceCars.Nearest(transform.position, out var vehicle, out var vrb, out var avatar, out float dist);
            bool live = RaceCars.RaceLive();

            switch (Kind)
            {
                case MobKind.Creeper:
                    if (_hiss > 0f)
                    {
                        _hiss -= Time.deltaTime;
                        float t = 1f - Mathf.Clamp01(_hiss / 0.8f);
                        float swell = 1f + t * 0.5f;
                        transform.localScale = new Vector3(swell, swell, swell);
                        bool white = Mathf.PingPong(_hiss * 16f, 1f) > 0.5f;
                        Flash(white ? Color.white : new Color(0.45f, 0.9f, 0.35f));
                        if (_hiss <= 0f) Explode();
                    }
                    else if (live && Noticing(vehicle, dist, 12f))
                    {
                        Chase(2.2f, vehicle);
                        AnimateWalk(10f, 26f);
                        if (Armed() && dist < 3.8f)
                        {
                            _hiss = 0.8f;
                            MobSfx.Play(_audio, "creeper.hiss");
                        }
                    }
                    else
                    {
                        WalkAlong(0.6f);
                        AnimateWalk(10f, 26f);
                    }
                    break;
                case MobKind.Zombie:
                    if (Time.time >= _idleSfx) { MobSfx.Play(_audio, "zombie.groan"); _idleSfx = Time.time + 2.4f; }
                    if (live && Noticing(vehicle, dist, 16f))
                    {
                        Chase(5.4f, vehicle);
                        AnimateWalk(12f, 36f);
                        if (Armed() && dist < 2.9f && Time.time >= _nextPunch)
                        {
                            _nextPunch = Time.time + 0.4f;
                            Smash(vrb, avatar, 7f, 12);
                            MobSfx.Play(_audio, "zombie.groan");
                        }
                    }
                    else
                    {
                        WalkAlong(0.9f);
                        AnimateWalk(9f, 32f);
                    }
                    break;
                case MobKind.Skeleton:
                    if (Time.time >= _idleSfx) { MobSfx.Play(_audio, "skeleton.rattle"); _idleSfx = Time.time + 2.2f; }
                    if (live && Noticing(vehicle, dist, 18f))
                    {
                        FaceTarget(vehicle.transform.position);
                        if (dist < 5f) Flee(1.6f, vehicle);
                        else Strafe(1.4f);
                        if (Armed() && Time.time >= _nextShot)
                        {
                            _nextShot = Time.time + 0.5f;
                            ShootVolley(vehicle, vrb);
                        }
                    }
                    else WalkAlong(0.7f);
                    break;
                case MobKind.Enderman:
                    if (Time.time >= _idleSfx) { MobSfx.Play(_audio, "enderman.idle"); _idleSfx = Time.time + 2.1f; }
                    if (Time.time >= _nextPuff)
                    {
                        _nextPuff = Time.time + 0.2f;
                        Vector3 off = transform.right * Random.Range(-0.45f, 0.45f)
                            + Vector3.up * Random.Range(0.5f, 2.8f)
                            + transform.forward * Random.Range(-0.25f, 0.25f);
                        MobPuff.Burst(transform.position + off, new Color(0.78f, 0.22f, 0.88f), 1, 1.1f, 0.06f);
                    }
                    if (live && vehicle != null && OnThisPiece(vehicle) && dist < 16f)
                    {
                        if (_blinks < 5 && _invuln <= 0f)
                            BlinkInFace(vehicle, vrb);
                        FaceTarget(vehicle.transform.position);
                        if (dist < 2.6f && Time.time >= _nextPunch)
                        {
                            _nextPunch = Time.time + 0.8f;
                            Smash(vrb, avatar, 7f, 14);
                        }
                    }
                    else WalkAlong(0.8f);
                    break;
                case MobKind.Golem:
                    if (live && Noticing(vehicle, dist, 12f))
                    {
                        Chase(2.0f, vehicle);
                        AnimateWalk(7f, 20f);
                        if (Armed() && dist < 3.0f && Time.time >= _nextPunch)
                        {
                            _nextPunch = Time.time + 1.1f;
                            Smash(vrb, avatar, 10f, 16);
                            MobSfx.Play(_audio, "golem.hit");
                            MobPuff.Burst(transform.position + Vector3.up * 1.2f, new Color(0.75f, 0.75f, 0.72f), 10, 5f, 0.14f);
                        }
                    }
                    else
                    {
                        if (VillagerHurtAt.TryGetValue(Piece, out float hurtT) && Time.time - hurtT < 10f)
                            WalkAlong(1.2f);
                        else WalkAlong(0.7f);
                        AnimateWalk(7f, 20f);
                    }
                    break;
                case MobKind.Villager:
                    if (live && vehicle != null && OnThisPiece(vehicle) && dist < 8f)
                        Flee(1.6f, vehicle);
                    else WalkAlong(0.7f);
                    AnimateWalk(7f, 18f);
                    if (Time.time >= _idleSfx) { MobSfx.Play(_audio, "villager.hrm"); _idleSfx = Time.time + 3.2f; }
                    break;
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision == null) return;
            TouchVehicle(collision.collider);
        }

        private void OnTriggerStay(Collider other)
        {
            TouchVehicle(other);
        }

        private void TouchVehicle(Collider other)
        {
            if (Dead || _exploding || other == null) return;
            if (other.GetComponentInParent<MobActor>() != null) return;
            var vehicle = other.GetComponentInParent<ItemVehicle>();
            if (vehicle == null) return;
            var rb = other.attachedRigidbody;
            if (rb == null) rb = vehicle.GetComponent<Rigidbody>();
            if (rb == null) rb = vehicle.GetComponentInChildren<Rigidbody>();
            float speed = rb != null ? rb.linearVelocity.magnitude : 0f;
            RaceCars.Find(vehicle, out _, out var avatar);

            if (Kind == MobKind.Villager)
            {
                VillagerHurtAt[Piece] = Time.time;
                if (Time.time >= _idleSfx)
                {
                    MobSfx.Play(_audio, "villager.hrm");
                    _idleSfx = Time.time + 0.8f;
                }
            }

            if (speed > 8f && _invuln <= 0f)
            {
                int dmg = speed > 16f ? 4 : 2;
                Hit(dmg);
                return;
            }

            if (!RaceCars.RaceLive()) return;
            if (Kind == MobKind.Creeper && _hiss <= 0f && OnThisPiece(vehicle))
            {
                _hiss = 0.85f;
                MobSfx.Play(_audio, "creeper.hiss");
            }
        }

        internal void Hit(int dmg)
        {
            if (Dead || _exploding || _invuln > 0f) return;
            _invuln = 0.3f;
            if (Kind == MobKind.Creeper)
            {
                if (_hiss <= 0f) { _hiss = 0.7f; MobSfx.Play(_audio, "creeper.hiss"); }
                return;
            }
            _hp -= dmg;
            MobSfx.Play(_audio, MobSfx.HurtKey(Kind));
            if (_hp <= 0) Kill(true);
        }

        internal void Kill(bool send)
        {
            if (Dead) return;
            Dead = true;
            if (_col != null) _col.enabled = false;
            MobSfx.PlayAt(transform.position, MobSfx.DeathKey(Kind));
            MobPuff.Burst(transform.position + Vector3.up * 0.9f, DeathColor(), 14, 5f, 0.14f);
            if (send) MobNet.Send(MobNet.Kill, Piece, Slot);
            Destroy(gameObject, 0.05f);
        }

        internal void Explode(bool send = true)
        {
            if (Dead || _exploding) return;
            _exploding = true;
            Dead = true;
            if (_col != null) _col.enabled = false;
            MobSfx.PlayAt(transform.position, "creeper.boom");
            Vector3 p = transform.position + Vector3.up * 0.8f;
            MobPuff.Burst(p, new Color(1f, 0.55f, 0.12f), 22, 9f, 0.22f);
            MobPuff.Burst(p, new Color(0.18f, 0.16f, 0.14f), 16, 6f, 0.28f);
            RaceCars.ForEach((vehicle, rb, avatar, pos) =>
            {
                float d = Vector3.Distance(pos, transform.position);
                if (d > 18f || rb == null) return;
                Vector3 dir = (pos - transform.position);
                dir.y = 0.28f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                rb.AddForce(dir.normalized * (22f / (1f + d * 0.32f)), ForceMode.VelocityChange);
                int dmg = Mathf.Max(6, Mathf.RoundToInt(32f / (1f + d * 0.32f)));
                HurtLocal(avatar, dmg);
            });
            if (send) MobNet.Send(MobNet.Explode, Piece, Slot);
            Destroy(gameObject, 0.2f);
        }

        internal void ApplyBlink(float localZ)
        {
            if (Dead || _piece == null) return;
            Vector3 old = transform.position;
            var lp = _piece.InverseTransformPoint(transform.position);
            lp.z = localZ;
            Snap(lp);
            _invuln = 0.45f;
            _blinks++;
            MobSfx.Play(_audio, "enderman.blink");
            Purple(old);
            Purple(transform.position);
        }

        private void BlinkInFace(ItemVehicle vehicle, Rigidbody vrb)
        {
            if (_piece == null || vehicle == null) return;
            Vector3 old = transform.position;
            Vector3 vel = vrb != null ? vrb.linearVelocity : Vector3.zero;
            vel.y = 0f;
            if (vel.sqrMagnitude < 1f) vel = vehicle.transform.forward;
            Vector3 face = vehicle.transform.position
                + vehicle.transform.right * ((Slot & 1) == 0 ? 2.6f : -2.6f)
                + vel.normalized * 0.45f;
            var lp = _piece.InverseTransformPoint(face);
            ClampLocal(ref lp);
            Snap(lp);
            if (_blinks == 0)
            {
                RaceCars.Find(vehicle, out _, out var av);
                MobJumpscare.TryShow(av);
            }
            _invuln = 1.15f;
            _blinks++;
            _nextPunch = Time.time + 0.35f;
            MobSfx.Play(_audio, "enderman.blink");
            Purple(old);
            Purple(transform.position);
            FaceTarget(vehicle.transform.position);
            lp = _piece.InverseTransformPoint(transform.position);
            MobNet.Send(MobNet.Blink, Piece, Slot, Mathf.RoundToInt(lp.z * 100f));
        }

        private void WalkAlong(float speed)
        {
            if (_piece == null) return;
            var lp = _piece.InverseTransformPoint(transform.position);
            lp.z += _walkSign * speed * Time.deltaTime;
            float lim = Mathf.Max(2f, _lb.extents.z * 0.8f);
            if (lp.z > lim) { lp.z = lim; _walkSign = -1f; }
            else if (lp.z < -lim) { lp.z = -lim; _walkSign = 1f; }
            FaceWalk();
            Snap(lp);
        }

        private void Chase(float speed, ItemVehicle vehicle)
        {
            if (_piece == null) return;
            var lp = _piece.InverseTransformPoint(transform.position);
            if (vehicle != null)
            {
                var tp = _piece.InverseTransformPoint(vehicle.transform.position);
                Vector3 d = tp - lp;
                d.y = 0f;
                if (d.sqrMagnitude > 0.05f)
                {
                    lp += d.normalized * speed * Time.deltaTime;
                    transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                }
            }
            else
            {
                WalkAlong(speed * 0.45f);
                return;
            }
            ClampLocal(ref lp);
            Snap(lp);
        }

        private void Flee(float speed, ItemVehicle vehicle)
        {
            if (_piece == null) return;
            var lp = _piece.InverseTransformPoint(transform.position);
            if (vehicle != null)
            {
                var tp = _piece.InverseTransformPoint(vehicle.transform.position);
                Vector3 d = lp - tp;
                d.y = 0f;
                if (d.sqrMagnitude < 0.04f) d = Vector3.forward * _walkSign;
                lp += d.normalized * speed * Time.deltaTime;
                transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
            }
            else WalkAlong(speed * 0.5f);
            ClampLocal(ref lp);
            Snap(lp);
        }

        private void ClampLocal(ref Vector3 lp)
        {
            float limX = Mathf.Max(1.1f, _lb.extents.x * 0.72f);
            float limZ = Mathf.Max(2f, _lb.extents.z * 0.82f);
            lp.x = Mathf.Clamp(lp.x, -limX, limX);
            lp.z = Mathf.Clamp(lp.z, -limZ, limZ);
        }

        private void FaceTarget(Vector3 world)
        {
            if (_piece == null) return;
            var lp = _piece.InverseTransformPoint(transform.position);
            var tp = _piece.InverseTransformPoint(world);
            Vector3 d = tp - lp;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f)
                transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        }

        private void Snap(Vector3 local)
        {
            if (_piece != null && BlockWorld.GroundPoint(_piece, local, _lb, out var hit))
                transform.localPosition = hit;
            else if (_piece != null)
            {
                local.y = Mathf.Max(local.y, _lb.min.y);
                transform.localPosition = local;
            }
        }

        private void FaceWalk()
        {
            transform.localRotation = Quaternion.Euler(0f, _walkSign > 0f ? 0f : 180f, 0f);
        }

        private void AnimateWalk(float rate, float deg)
        {
            if (rate <= 0.01f) return;
            float a = Mathf.Sin(Time.time * rate) * deg;
            SetX(_legL, a);
            SetX(_legR, -a);
            SetX(_legFL, a);
            SetX(_legBR, a);
            SetX(_legFR, -a);
            SetX(_legBL, -a);
            if (Kind != MobKind.Zombie && Kind != MobKind.Skeleton)
            {
                SetX(_armL, -a);
                SetX(_armR, a);
            }
        }

        private static void SetX(Transform t, float x)
        {
            if (t == null) return;
            var e = t.localEulerAngles;
            t.localEulerAngles = new Vector3(x, e.y, e.z);
        }

        private void Purple(Vector3 pos)
        {
            MobPuff.Burst(pos + Vector3.up * 1.4f, new Color(0.72f, 0.18f, 0.82f), 16, 4.5f, 0.1f);
        }

        private Color DeathColor()
        {
            switch (Kind)
            {
                case MobKind.Creeper: return new Color(0.3f, 0.65f, 0.22f);
                case MobKind.Zombie: return new Color(0.32f, 0.48f, 0.24f);
                case MobKind.Skeleton: return new Color(0.85f, 0.85f, 0.8f);
                case MobKind.Enderman: return new Color(0.55f, 0.12f, 0.6f);
                case MobKind.Golem: return new Color(0.65f, 0.65f, 0.62f);
                default: return new Color(0.45f, 0.3f, 0.2f);
            }
        }

        private bool OnThisPiece(ItemVehicle vehicle)
        {
            if (_piece == null || vehicle == null) return false;
            var lp = _piece.InverseTransformPoint(vehicle.transform.position);
            return Mathf.Abs(lp.x) <= _lb.extents.x + 1.2f
                && Mathf.Abs(lp.z) <= _lb.extents.z + 0.8f;
        }

        private bool Noticing(ItemVehicle vehicle, float dist, float range)
        {
            if (vehicle == null || !OnThisPiece(vehicle) || dist > range)
            {
                _engageAt = -1f;
                return false;
            }
            if (_engageAt < 0f)
            {
                _engageAt = Time.time + 0.22f;
                if (Kind == MobKind.Skeleton) MobSfx.Play(_audio, "skeleton.rattle");
                else if (Kind == MobKind.Zombie) MobSfx.Play(_audio, "zombie.groan");
            }
            return true;
        }

        private bool Armed()
        {
            return _engageAt >= 0f && Time.time >= _engageAt;
        }

        private void Strafe(float speed)
        {
            if (_piece == null) return;
            var lp = _piece.InverseTransformPoint(transform.position);
            lp.x += _walkSign * speed * Time.deltaTime;
            float limX = Mathf.Max(1.1f, _lb.extents.x * 0.65f);
            if (lp.x > limX) { lp.x = limX; _walkSign = -1f; }
            else if (lp.x < -limX) { lp.x = -limX; _walkSign = 1f; }
            Snap(lp);
        }

        private void ShootVolley(ItemVehicle vehicle, Rigidbody vrb)
        {
            const float speed = 28f;
            Vector3 target = vehicle.transform.position;
            Vector3 vel = vrb != null ? vrb.linearVelocity : Vector3.zero;
            float dist = Vector3.Distance(transform.position, target);
            Vector3 lead = target + vel * Mathf.Clamp(dist / speed, 0f, 0.15f);
            MobSfx.Play(_audio, "skeleton.shoot");
            float[] yaw = { -10f, -4f, 4f, 10f };
            for (int i = 0; i < yaw.Length; i++)
                ShootArrow(lead, speed, yaw[i]);
        }

        private void ShootArrow(Vector3 target, float speed, float yawOffset)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BlockIsland_BoneArrow";
            go.layer = gameObject.layer;
            go.transform.position = transform.position + Vector3.up * 1.4f;
            Vector3 dir = (target + Vector3.up * 0.4f - go.transform.position);
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();
            if (Mathf.Abs(yawOffset) > 0.01f)
                dir = Quaternion.Euler(0f, yawOffset, 0f) * dir;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.transform.localScale = new Vector3(0.08f, 0.08f, 0.85f);
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.material.color = new Color(0.86f, 0.84f, 0.74f);
            var col = go.GetComponent<BoxCollider>();
            col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = dir * speed;
            go.AddComponent<MobArrow>();
            Object.Destroy(go, 1.6f);
        }

        private void Smash(Rigidbody rb, PlayerAvatar avatar, float knock, int dmg)
        {
            Knock(rb, transform.position, knock);
            HurtLocal(avatar, dmg);
        }

        private void Flash(Color color)
        {
            if (_rends == null) return;
            if (_ownedMats == null || _ownedMats.Length != _rends.Length)
            {
                _ownedMats = new Material[_rends.Length];
                for (int i = 0; i < _rends.Length; i++)
                {
                    if (_rends[i] == null) continue;
                    _ownedMats[i] = _rends[i].material;
                }
            }
            for (int i = 0; i < _ownedMats.Length; i++)
            {
                if (_ownedMats[i] != null) _ownedMats[i].color = color;
            }
        }

        internal static void HurtLocal(PlayerAvatar avatar, int dmg)
        {
            if (dmg <= 0 || avatar == null || avatar.playerHealth == null) return;
            if (BlockIslandPlugin.HurtPlayers != null && !BlockIslandPlugin.HurtPlayers.Value) return;
            var local = SemiFunc.PlayerGetLocal();
            if (local == null || avatar != local) return;
            avatar.playerHealth.Hurt(dmg, false, -1, false);
        }

        internal static void Knock(Rigidbody rb, Vector3 from, float mag)
        {
            if (rb == null) return;
            Vector3 dir = rb.worldCenterOfMass - from;
            dir.y = 0.22f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            rb.AddForce(dir.normalized * mag, ForceMode.VelocityChange);
        }
    }

    internal sealed class MobArrow : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            if (other.GetComponentInParent<MobActor>() != null) return;
            if (other.GetComponentInParent<MobArrow>() != null) return;
            var vehicle = other.GetComponentInParent<ItemVehicle>();
            var rb = other.attachedRigidbody;
            if (vehicle == null && rb == null) return;
            if (rb == null && vehicle != null)
            {
                rb = vehicle.GetComponent<Rigidbody>();
                if (rb == null) rb = vehicle.GetComponentInChildren<Rigidbody>();
            }
            MobActor.Knock(rb, transform.position, 6.5f);
            if (vehicle != null)
            {
                RaceCars.Find(vehicle, out _, out var avatar);
                MobActor.HurtLocal(avatar, 14);
            }
            Destroy(gameObject);
        }
    }

    internal static class RaceCars
    {
        private static readonly FieldInfo Map = AccessTools.Field(typeof(ArenaRace), "playerVehicleMap");
        private static readonly FieldInfo State = AccessTools.Field(typeof(ArenaRace), "currentState");
        private static readonly List<Car> Cache = new List<Car>(8);
        private static int _frame = -1;

        internal struct Car
        {
            public ItemVehicle Vehicle;
            public Rigidbody Rb;
            public PlayerAvatar Avatar;
            public Vector3 Pos;
        }

        internal static bool RaceLive()
        {
            var race = ArenaRace.instance;
            if (race == null || State == null) return true;
            object s = State.GetValue(race);
            return s != null && (int)s == 4;
        }

        internal static void Refresh()
        {
            int f = Time.frameCount;
            if (f == _frame) return;
            _frame = f;
            Cache.Clear();
            var race = ArenaRace.instance;
            if (race == null || Map == null) return;
            var dict = Map.GetValue(race) as Dictionary<PlayerAvatar, ItemVehicle>;
            if (dict == null) return;
            foreach (var kv in dict)
            {
                if (kv.Value == null) continue;
                var rb = kv.Value.GetComponent<Rigidbody>();
                if (rb == null) rb = kv.Value.GetComponentInChildren<Rigidbody>();
                Cache.Add(new Car
                {
                    Vehicle = kv.Value,
                    Rb = rb,
                    Avatar = kv.Key,
                    Pos = kv.Value.transform.position
                });
            }
        }

        internal static void ForEach(System.Action<ItemVehicle, Rigidbody, PlayerAvatar, Vector3> fn)
        {
            Refresh();
            for (int i = 0; i < Cache.Count; i++)
            {
                var c = Cache[i];
                fn(c.Vehicle, c.Rb, c.Avatar, c.Pos);
            }
        }

        internal static void Find(ItemVehicle vehicle, out Rigidbody rb, out PlayerAvatar avatar)
        {
            Refresh();
            rb = null;
            avatar = null;
            for (int i = 0; i < Cache.Count; i++)
            {
                if (Cache[i].Vehicle != vehicle) continue;
                rb = Cache[i].Rb;
                avatar = Cache[i].Avatar;
                return;
            }
        }

        internal static void Nearest(Vector3 pos, out ItemVehicle vehicle, out Rigidbody rb, out PlayerAvatar avatar, out float dist)
        {
            Refresh();
            vehicle = null;
            rb = null;
            avatar = null;
            dist = float.MaxValue;
            for (int i = 0; i < Cache.Count; i++)
            {
                float d = Vector3.Distance(pos, Cache[i].Pos);
                if (d >= dist) continue;
                dist = d;
                vehicle = Cache[i].Vehicle;
                rb = Cache[i].Rb;
                avatar = Cache[i].Avatar;
            }
        }
    }
}
