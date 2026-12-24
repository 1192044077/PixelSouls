namespace PixelSoul.Core.StateMachine
{
    /// <summary>
    /// 显式有限状态机状态契约（由 Gameplay 代码驱动，严禁绑定至 Animator StateMachineBehaviour）。
    /// </summary>
    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void FixedTick(float fixedDeltaTime);
        void Exit();
    }
}
