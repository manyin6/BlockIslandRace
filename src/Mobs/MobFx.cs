using UnityEngine;

namespace BlockIslandRace
{
    internal sealed class MobPuff : MonoBehaviour
    {
        internal Vector3 Vel;
        internal float Life = 0.7f;
        internal float Gravity = 14f;

        private void Update()
        {
            float dt = Time.deltaTime;
            Life -= dt;
            Vel.y -= Gravity * dt;
            transform.position += Vel * dt;
            transform.localScale *= 1f - 1.6f * dt;
            if (Life <= 0f || transform.localScale.x < 0.02f) Destroy(gameObject);
        }

        internal static void Burst(Vector3 pos, Color color, int n, float speed, float size)
        {
            for (int i = 0; i < n; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "BlockIsland_Fx";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.position = pos + Random.insideUnitSphere * 0.15f;
                go.transform.localScale = Vector3.one * size * Random.Range(0.6f, 1.2f);
                go.transform.rotation = Random.rotation;
                var r = go.GetComponent<MeshRenderer>();
                if (r != null)
                {
                    var sh = Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    if (sh != null)
                    {
                        var m = new Material(sh) { color = color };
                        r.material = m;
                    }
                    else r.material.color = color;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var puff = go.AddComponent<MobPuff>();
                puff.Vel = Random.insideUnitSphere * speed;
                puff.Vel.y = Mathf.Abs(puff.Vel.y) + speed * 0.25f;
                puff.Life = Random.Range(0.35f, 0.85f);
            }
        }

        internal static void FlashRenderers(MeshRenderer[] rends, Color color)
        {
            if (rends == null) return;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                var m = rends[i].material;
                m.color = color;
            }
        }
    }
}
