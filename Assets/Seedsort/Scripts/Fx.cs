using UnityEngine;

public static class Fx
{
    static ParticleSystem leaves, blots;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, string material, bool spin)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;
        if (spin)
        {
            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
        }
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Resources.Load<Material>("FX/" + material);
        renderer.sortingOrder = 20;
        ps.Play();
        return ps;
    }

    static void Ensure()
    {
        if (leaves) return;
        leaves = Make("FX Leaves", new Color(0.62f, 0.7f, 0.48f), new Color(0.85f, 0.65f, 0.26f), 0.42f, 3.2f, 1.1f, 0.5f, "M_Leaf", true);
        blots = Make("FX Ink", new Color(0.18f, 0.16f, 0.15f, 0.8f), new Color(0.3f, 0.2f, 0.12f, 0.6f), 0.26f, 1.6f, 0.6f, 0.4f, "M_Blot", false);
    }

    public static void Leaves(Vector3 at, int count)
    {
        Ensure();
        leaves.transform.position = at;
        if (!Save.Calm) leaves.Emit(count);
    }

    public static void Ink(Vector3 at, int count = 8)
    {
        Ensure();
        blots.transform.position = at;
        blots.Emit(count);
    }
}
