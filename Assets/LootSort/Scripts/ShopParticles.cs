using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    // Draw the simulation on the overlay canvas without a second camera.
    public sealed class ShopParticles : MaskableGraphic
    {
        const int Limit = 36;
        readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[Limit];
        readonly System.Random rng = new System.Random(37);
        ParticleSystem simulation;
        Sprite gem;
        Vector4 uv;
        int count;

        public override Texture mainTexture => gem ? gem.texture : Texture2D.whiteTexture;

        public void Configure(Sprite sprite)
        {
            raycastTarget = false;
            gem = sprite;
            uv = UnityEngine.Sprites.DataUtility.GetOuterUV(gem);
            simulation = gameObject.AddComponent<ParticleSystem>();
            simulation.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            GetComponent<ParticleSystemRenderer>().enabled = false;
            var main = simulation.main;
            main.maxParticles = Limit;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = simulation.emission;
            emission.enabled = false;
            var shape = simulation.shape;
            shape.enabled = false;
            simulation.Play();
        }

        public void Burst(Vector2 origin, bool clear)
        {
            int amount = clear ? 24 : 10;
            for (int i = 0; i < amount; i++)
            {
                float a = 2 * Mathf.PI * i / amount;
                Vector2 velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rng.Next(165, 430);
                if (clear)
                {
                    origin = new Vector2(i % 2 == 0 ? -388 : 388, rng.Next(-320, 490));
                    velocity = new Vector2((i % 2 == 0 ? 1 : -1) * rng.Next(230, 680), rng.Next(120, 520));
                }
                var p = new ParticleSystem.EmitParams
                {
                    position = origin,
                    velocity = velocity,
                    startLifetime = clear ? .88f : .44f,
                    angularVelocity = rng.Next(-440, 440),
                    startSize = rng.Next(16, 35),
                    startColor = clear ? Color.HSVToRGB(i / (float)amount, .65f, 1) :
                        new Color(1, .86f, .38f)
                };
                simulation.Emit(p, 1);
            }
        }

        void LateUpdate()
        {
            if (!simulation || (count == 0 && simulation.particleCount == 0)) return;
            count = simulation.GetParticles(buffer);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < count; i++)
            {
                var p = buffer[i];
                float age = p.startLifetime - p.remainingLifetime;
                Vector3 pos = p.position + Vector3.down * (age * age * 820);
                float radius = p.startSize * .5f * Mathf.Clamp01(p.remainingLifetime * 6);
                var angle = Quaternion.Euler(0, 0, p.rotation);
                var x = angle * Vector3.right * radius;
                var y = angle * Vector3.up * radius;
                int index = mesh.currentVertCount;
                mesh.AddVert(pos-x-y, p.startColor, new Vector2(uv.x,uv.y));
                mesh.AddVert(pos-x+y, p.startColor, new Vector2(uv.x,uv.w));
                mesh.AddVert(pos+x+y, p.startColor, new Vector2(uv.z,uv.w));
                mesh.AddVert(pos+x-y, p.startColor, new Vector2(uv.z,uv.y));
                mesh.AddTriangle(index,index+1,index+2);
                mesh.AddTriangle(index,index+2,index+3);
            }
        }
    }
}
