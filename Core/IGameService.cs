namespace Sheru.Core
{
    /// <summary>Marker interface for services registered with the ServiceLocator.</summary>
    public interface IGameService
    {
        /// <summary>Called once by GameBootstrap after registration.</summary>
        void Initialize();
    }
}
