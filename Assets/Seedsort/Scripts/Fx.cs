using UnityEngine;

public static class Fx
{
    static ParticleSystem leaves;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, string material)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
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
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size01 = ps.sizeOverLifetime;
        size01.enabled = true;
        size01.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        ps.Play();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("FX/" + material);
        return ps;
    }

    static void Ensure()
    {
        if (leaves) return;
        leaves = Make("FX Leaves", new Color(0.55f, 0.95f, 0.45f), new Color(1f, 0.9f, 0.45f), 0.35f, 3.5f, 0.9f, 0.35f, "M_Leaf");
    }

    public static void Leaves(Vector3 at, int count)
    {
        Ensure();
        leaves.transform.position = at;
        leaves.Emit(count);
    }
}
