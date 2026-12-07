namespace EchoRun.Gameplay
{
    /// <summary>Something a pressure plate (or later a lever / network event) can switch on and off.</summary>
    public interface IActivatable
    {
        /// <summary>Called when the activating source changes state.</summary>
        void SetActivated(bool activated);
        bool IsActivated { get; }
    }
}
