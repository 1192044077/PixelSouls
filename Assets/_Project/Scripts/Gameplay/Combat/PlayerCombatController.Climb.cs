using PixelSoul.Gameplay.Combat.States;
using PixelSoul.Gameplay.World;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed partial class PlayerCombatController
    {
        public float ClimbPhase => _brain.CurrentState is ClimbState climb ? climb.Phase : 0f;

        public bool TryClimb(ClimbRoute route, bool descending)
        {
            var bottom = (Vector2)route.transform.position;
            var start = _body.position;
            var hatch = route.Hatch;
            float height = route.Height;
            float alignment = 0;
            ClimbState state = null;
            void Place(float distance)
            {
                alignment = Mathf.Max(alignment, Mathf.SmoothStep(0, 1, state.TravelFromStart / .22f));
                float x = Mathf.Lerp(start.x, bottom.x + state.ForwardStep, alignment);
                if (!Physics2D.GetIgnoreCollision(bodyCollider, hatch))
                    Physics2D.IgnoreCollision(bodyCollider, hatch);
                float y = bottom.y + distance;
                _body.position = new Vector2(x, y);
            }

            void Release()
            {
                if (!hatch || !bodyCollider) return;
                Physics2D.IgnoreCollision(bodyCollider, hatch, false);
            }

            state = new ClimbState(_brain, height, descending, Place, Release, bottom.y);
            return _brain.StartClimb(state);
        }
    }
}
