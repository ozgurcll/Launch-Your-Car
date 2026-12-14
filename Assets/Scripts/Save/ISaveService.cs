namespace LaunchYourCar.Save
{
    public interface ISaveService
    {
        SaveData Load();
        void Save(SaveData data);
        void Delete();
    }
}
