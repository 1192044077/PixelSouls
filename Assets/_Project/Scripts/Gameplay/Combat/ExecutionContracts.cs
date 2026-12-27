using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat
{
    public interface IExecutableTarget
    {
        bool IsExecutable { get; }
        int FacingSign { get; }
        bool TryBeginExecution(int attackerFacingSign, float lockDurationSeconds);
        DamageResult ApplyExecutionDamage(in DamagePayload payload);
        void EndExecution(bool cancelled = false);
    }

    public readonly struct ExecutionCandidate
    {
        public readonly IExecutableTarget Target;
        public readonly int DesiredFacingSign;

        public ExecutionCandidate(IExecutableTarget target, int desiredFacingSign)
        {
            Target = target;
            DesiredFacingSign = desiredFacingSign < 0 ? -1 : 1;
        }
    }

    public interface IExecutionProvider
    {
        bool TryFindExecutionTarget(out ExecutionCandidate candidate);
        void AlignForExecution(IExecutableTarget target, int facingSign);
    }
}
