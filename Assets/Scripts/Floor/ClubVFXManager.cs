using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Floor
{
    /// <summary>
    /// Studio-grade 3D Particle VFX & Fever Disco Beams for King of Cabaret.
    /// Generates soft radial bokeh particles (no square pixels) for ambient dust motes,
    /// Fever Time gold confetti bursts, and booth cash/champagne sparkles.
    /// </summary>
    public class ClubVFXManager : MonoBehaviour
    {
        public ClubGameManager gameManager;
        public Transform[] feverBeamPivots;

        private ParticleSystem ambientMotes;
        private ParticleSystem feverBurst;
        private ParticleSystem boothBurst;
        private Material particleMat;
        private bool prevFever = false;

        private void Start()
        {
            particleMat = CreateSoftParticleMaterial();
            ambientMotes = CreateAmbientMotes();
            feverBurst = CreateBurstSystem("FeverConfettiVFX", 160, 0.22f, 5.5f);
            boothBurst = CreateBurstSystem("BoothSparkleVFX", 28, 0.14f, 2.2f);
        }

        private void Update()
        {
            bool fever = gameManager != null && gameManager.isFeverActive;
            if (fever && !prevFever)
                PlayFeverBurst();
            prevFever = fever;
            if (feverBeamPivots != null)
            {
                for (int i = 0; i < feverBeamPivots.Length; i++)
                {
                    if (feverBeamPivots[i] == null) continue;
                    feverBeamPivots[i].gameObject.SetActive(fever);
                    if (fever)
                    {
                        float dir = (i % 2 == 0) ? 1f : -1f;
                        feverBeamPivots[i].localRotation = Quaternion.Euler(
                            22f + Mathf.Sin(Time.time * 2.5f + i) * 14f,
                            Time.time * 75f * dir,
                            0f);
                    }
                }
            }
        }

        public void PlayFeverBurst()
        {
            if (feverBurst == null) return;
            feverBurst.transform.position = new Vector3(3f, 6.2f, 0f);
            feverBurst.Play();
        }

        public void PlayBoothSparkle(Vector3 worldPos, Color color)
        {
            if (boothBurst == null) return;
            var main = boothBurst.main;
            main.startColor = color;
            boothBurst.transform.position = worldPos + Vector3.up * 1.1f;
            boothBurst.Play();
        }

        private Material CreateSoftParticleMaterial()
        {
            int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - sz * 0.5f) / (sz * 0.5f);
                    float dy = (y - sz * 0.5f) / (sz * 0.5f);
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(d, 2.2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader);
            m.mainTexture = tex;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            // Force Transparent Additive blending in URP so radial bokeh never renders as opaque squares
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }

        private ParticleSystem CreateAmbientMotes()
        {
            var go = new GameObject("AmbientGoldMotes");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(3f, 2.8f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.45f, 0.28f), new Color(1f, 0.72f, 0.35f, 0.18f));
            main.maxParticles = 60;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 5f, 14f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMat;
            return ps;
        }

        private ParticleSystem CreateBurstSystem(string name, int count, float size, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.gravityModifier = 0.35f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.15f, 1f), new Color(1f, 0.25f, 0.65f, 1f));

            var em = ps.emission;
            em.enabled = true;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            em.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMat;
            return ps;
        }
    }
}
