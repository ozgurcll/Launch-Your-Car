using LaunchYourCar.Data;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.World
{
    public interface IWorldInteractable
    {
        string ObjectId { get; }
        void Configure(WorldObjectDefinition definition);
        void ResetInteractable();
        void TriggerInteraction(ICarInteractableReceiver receiver);
    }
}
