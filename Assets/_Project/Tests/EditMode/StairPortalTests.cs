using System.Reflection;
using NUnit.Framework;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.World;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    public sealed class StairPortalTests
    {
        [TestCase(-4f, 1.375f)]
        [TestCase(9.5f, 2.5f)]
        [TestCase(-.5f, 2.5f)]
        [TestCase(6f, 0f)]
        public void LobReachesTarget(float dx, float dy)
        {
            const float gravity = 12f;
            Vector2 v = EnemyProjectile2D.ComputeLaunchVelocity(dx, dy, 8.5f, gravity);
            Assert.That(v.magnitude, Is.InRange(.01f, 18.001f));
            Assert.That(Mathf.Sign(v.x), Is.EqualTo(Mathf.Sign(dx)));
            float time = dx / v.x;
            Assert.That(time, Is.InRange(.149f, 1.151f));
            Assert.That(v.y * time - .5f * gravity * time * time, Is.EqualTo(dy).Within(.0001f));
        }

        [Test]
        public void StairsUseDestinationOffsetAndLockBothEnds()
        {
            var lower = new GameObject("Lower");
            var upper = new GameObject("Upper");
            var actor = new GameObject("Player");
            try
            {
                var a = lower.AddComponent<StairPortalInteractable>();
                var b = upper.AddComponent<StairPortalInteractable>();
                upper.transform.position = new Vector3(-6, 5, 0);
                var player = actor.AddComponent<PlayerCombatController>();
                var ctx = new InteractionContext(player, Vector2.zero, 1);
                Assert.That(a.CanInteractAt(ctx, 1f), Is.False);
                a.Configure(b, "Up", Vector2.left);
                b.Configure(a, "Down", Vector2.right);
                Assert.That(a.CanInteractAt(default, 1f), Is.False);
                Assert.That(a.CanInteractAt(ctx, 1f), Is.True);

                int snaps = 0;
                player.OnTeleported += _ => snaps++;
                a.InteractAt(ctx, 1f);
                Assert.That(actor.GetComponent<Rigidbody2D>().position, Is.EqualTo(new Vector2(-5, 5)));
                Assert.That(a.CanInteractAt(ctx, 1.34f), Is.False);
                Assert.That(b.CanInteractAt(ctx, 1.34f), Is.False);
                b.InteractAt(ctx, 1.34f);
                Assert.That(snaps, Is.EqualTo(1));
                b.InteractAt(ctx, 1.36f);
                Assert.That(snaps, Is.EqualTo(2));
                Assert.That(actor.GetComponent<Rigidbody2D>().position, Is.EqualTo(Vector2.left));
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(lower);
                Object.DestroyImmediate(upper);
            }
        }

        [Test]
        public void DownstairsTeleportConsumesLandingBeforeNextProbe()
        {
            var actor = new GameObject("Player");
            try
            {
                var player = actor.AddComponent<PlayerCombatController>();
                // EditMode does not invoke the gameplay Awake lifecycle.
                var brain = new PlayerCombatBrain(CombatActorSpec.Default, null);
                typeof(PlayerCombatController).GetField("_brain", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(player, brain);
                brain.UpdateGroundState(false, false, 5f, 5f);
                brain.Motion.SetVerticalOverride(-10f);
                actor.GetComponent<Rigidbody2D>().velocity = Vector2.down;
                player.TeleportTo(Vector2.zero);
                Assert.That(player.IsGrounded, Is.True);
                Assert.That(brain.Motion.JustLanded, Is.False);
                Assert.That(brain.Motion.HasVerticalOverride, Is.False);
                Assert.That(brain.Motion.CurrentVelocityY, Is.Zero);
                Assert.That(actor.GetComponent<Rigidbody2D>().velocity, Is.EqualTo(Vector2.zero));
                brain.UpdateGroundState(true, false, 0f, 0f);
                Assert.That(player.CurrentStateId, Is.EqualTo(CombatStateId.Locomotion));
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }
    }
}
