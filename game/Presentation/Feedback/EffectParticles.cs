using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>A tiny particle list for code-drawn effects: motes and streaks that move, fall, slow down and fade.</summary>
public sealed class EffectParticles
{
    private readonly List<Particle> _particles = [];

    /// <summary>Live particles.</summary>
    public int Count => _particles.Count;

    /// <summary>Adds a particle; <paramref name="streak"/> draws it as a line along its velocity.</summary>
    public void Add(
        Vector2 position, Vector2 velocity, float life, float size, Color color, float gravity = 0f, float drag = 0f,
        bool streak = false) =>
        _particles.Add(new Particle(position, velocity, life, life, size, color, gravity, drag, streak));

    /// <summary>Moves every particle by <paramref name="delta"/> seconds and drops the dead ones.</summary>
    public void Step(float delta)
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            var velocity = (p.Velocity + new Vector2(0, p.Gravity * delta)) * Mathf.Max(0f, 1f - (p.Drag * delta));
            p = p with { Position = p.Position + (velocity * delta), Velocity = velocity, Life = p.Life - delta };
            if (p.Life <= 0)
            {
                _particles.RemoveAt(i);
            }
            else
            {
                _particles[i] = p;
            }
        }
    }

    /// <summary>Draws the particles on <paramref name="canvas"/>, fading with their remaining life.</summary>
    public void Draw(CanvasItem canvas)
    {
        foreach (var p in _particles)
        {
            var fade = Mathf.Clamp(p.Life / p.MaxLife * 1.5f, 0f, 1f);
            var color = p.Color with { A = p.Color.A * fade };
            if (p.Streak && p.Velocity.LengthSquared() > 1f)
            {
                var tail = p.Position - (p.Velocity.Normalized() * p.Size * 3f);
                canvas.DrawLine(tail, p.Position, color, Mathf.Max(1f, p.Size * 0.6f), antialiased: true);
            }
            else
            {
                canvas.DrawCircle(p.Position, p.Size * (0.5f + (0.5f * fade)), color);
            }
        }
    }

    private readonly record struct Particle(
        Vector2 Position, Vector2 Velocity, float Life, float MaxLife, float Size, Color Color, float Gravity, float Drag,
        bool Streak);
}
