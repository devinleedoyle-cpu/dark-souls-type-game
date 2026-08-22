using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Static helper: spawns a small particle burst where a melee hit lands.
    /// Also triggers a tiny hit-stop so impacts feel weighty.
    /// </summary>
    public static class ImpactVfx
    {
        public static void Spawn(Vector3 point, Vector3 normal, Color color)
        {
            GameObject go = new GameObject("HitSpark");
            go.transform.position = point;
            go.transform.rotation = Quaternion.LookRotation(normal == Vector3.zero ? Vector3.up : normal);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startColor = color;
            main.startLifetime = 0.3f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = 0.09f;
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)18) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));

            Object.Destroy(go, 0.8f);

            if (HitStop.Instance != null) HitStop.Instance.Play(0.05f, 0.03f);
        }
    }
}